using BoxChatter.Application.Helpers;
using BoxChatter.Application.Interfaces;
using BoxChatter.Application.Models.Requests;
using BoxChatter.Application.Models.Settings;
using BoxChatter.Application.Services;
using BoxChatter.Domain.Entities;
using BoxChatter.Domain.Enums;
using BoxChatter.Domain.Exceptions;
using BoxChatter.Infrastructure.Data;
using BoxChatter.Infrastructure.Repositories;
using FluentAssertions;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Moq;

namespace BoxChatter.Tests.Services
{
    /// <summary>
    /// Unit and repository-backed tests for <see cref="MessageService"/>.
    /// </summary>
    public class MessageServiceTests
    {
        private readonly Mock<IFileStorageService> _fileStorageMock = new();
        private readonly Mock<IChatNotifier> _chatNotifierMock = new();
        private readonly Mock<IWebPushService> _webPushMock = new();
        private readonly Mock<ILogger<MessageService>> _loggerMock = new();

        private static AppDbContext CreateInMemoryContext()
        {
            var options = new DbContextOptionsBuilder<AppDbContext>()
                .UseInMemoryDatabase($"BoxChatter_MsgSvc_{Guid.NewGuid():N}")
                .Options;

            return new AppDbContext(options);
        }

        private MessageService CreateService(AppDbContext db, AiSettings? aiSettings = null)
        {
            return new MessageService(
                new MessageRepository(db),
                new ConversationRepository(db),
                new FriendshipRepository(db),
                _fileStorageMock.Object,
                _chatNotifierMock.Object,
                new UnitOfWork(db),
                _loggerMock.Object,
                aiSettings: aiSettings is null ? null : Options.Create(aiSettings),
                webPushService: _webPushMock.Object);
        }

        [Fact]
        public async Task GetMessagesAsync_CompositeCursorPagination_DoesNotDuplicateWhenNewMessagesArrive()
        {
            // Arrange
            await using var db = CreateInMemoryContext();
            var userA = new User { Id = Guid.NewGuid(), Username = "usera", Email = "a@test.com", FullName = "User A", PasswordHash = "x" };
            var userB = new User { Id = Guid.NewGuid(), Username = "userb", Email = "b@test.com", FullName = "User B", PasswordHash = "x" };
            db.Users.AddRange(userA, userB);

            var convId = UuidGenerator.NewUuidV7();
            var now = DateTime.UtcNow;
            db.Conversations.Add(new Conversation
            {
                Id = convId,
                Type = ConversationType.Direct,
                CreatedAt = now,
                UpdatedAt = now,
                Participants =
                {
                    new ConversationParticipant { ConversationId = convId, UserId = userA.Id, Role = ParticipantRole.Member, JoinedAt = now },
                    new ConversationParticipant { ConversationId = convId, UserId = userB.Id, Role = ParticipantRole.Member, JoinedAt = now }
                }
            });

            // Insert 8 historical messages in the past sharing identical CreatedAt on pairs to test composite tie-breaker
            for (var i = 0; i < 8; i++)
            {
                db.Messages.Add(new Message
                {
                    Id = UuidGenerator.NewUuidV7(),
                    ConversationId = convId,
                    SenderId = i % 2 == 0 ? userA.Id : userB.Id,
                    Content = $"Message {i}",
                    MessageType = MessageType.Text,
                    CreatedAt = now.AddSeconds(-10 + (i / 2))
                });
            }

            await db.SaveChangesAsync();
            var sut = CreateService(db);

            // Act: fetch first page of 5
            var page1 = await sut.GetMessagesAsync(userA.Id, convId, null, 5);

            // Insert a newer message between page fetches
            await sut.SendMessageAsync(userB.Id, convId, new SendMessageRequest
            {
                Content = "Newest incoming message",
                MessageType = MessageType.Text
            });

            // Fetch second page using page1.NextCursor
            var page2 = await sut.GetMessagesAsync(userA.Id, convId, page1.NextCursor, 5);

            // Assert
            page1.Items.Should().HaveCount(5);
            page1.HasMore.Should().BeTrue();
            page2.Items.Should().HaveCount(3);
            page2.HasMore.Should().BeFalse();

            var combinedIds = page1.Items.Select(m => m.Id).Concat(page2.Items.Select(m => m.Id)).ToList();
            combinedIds.Should().OnlyHaveUniqueItems();
            combinedIds.Should().HaveCount(8);
        }

        [Fact]
        public async Task SendMessageAsync_DirectChatBlocked_ThrowsForbidden403()
        {
            // Arrange
            await using var db = CreateInMemoryContext();
            var userA = new User { Id = Guid.NewGuid(), Username = "usera", Email = "a@test.com", FullName = "User A", PasswordHash = "x" };
            var userB = new User { Id = Guid.NewGuid(), Username = "userb", Email = "b@test.com", FullName = "User B", PasswordHash = "x" };
            db.Users.AddRange(userA, userB);

            var convId = UuidGenerator.NewUuidV7();
            var now = DateTime.UtcNow;
            db.Conversations.Add(new Conversation
            {
                Id = convId,
                Type = ConversationType.Direct,
                CreatedAt = now,
                UpdatedAt = now,
                Participants =
                {
                    new ConversationParticipant { ConversationId = convId, UserId = userA.Id, Role = ParticipantRole.Member, JoinedAt = now },
                    new ConversationParticipant { ConversationId = convId, UserId = userB.Id, Role = ParticipantRole.Member, JoinedAt = now }
                }
            });
            db.Friendships.Add(new Friendship
            {
                Id = Guid.NewGuid(),
                RequesterId = userA.Id,
                AddresseeId = userB.Id,
                Status = FriendshipStatus.Blocked
            });
            await db.SaveChangesAsync();

            var sut = CreateService(db);

            // Act
            var act = () => sut.SendMessageAsync(userA.Id, convId, new SendMessageRequest
            {
                Content = "Hello?",
                MessageType = MessageType.Text
            });

            // Assert
            await act.Should().ThrowAsync<AppException>().Where(ex => ex.StatusCode == 403);
        }

        [Fact]
        public async Task DeleteMessageAsync_ByOtherUser_ThrowsForbidden403_AndBySender_DeletesAssetAndMarksRecalled()
        {
            // Arrange
            await using var db = CreateInMemoryContext();
            var sender = new User { Id = Guid.NewGuid(), Username = "sender", Email = "s@test.com", FullName = "Sender", PasswordHash = "x" };
            var other = new User { Id = Guid.NewGuid(), Username = "other", Email = "o@test.com", FullName = "Other", PasswordHash = "x" };
            db.Users.AddRange(sender, other);

            var convId = UuidGenerator.NewUuidV7();
            var msgId = UuidGenerator.NewUuidV7();
            var publicId = $"local:chat/{sender.Id:N}/sample.pdf";
            var now = DateTime.UtcNow;

            db.Conversations.Add(new Conversation
            {
                Id = convId,
                Type = ConversationType.Direct,
                CreatedAt = now,
                UpdatedAt = now,
                LastMessageId = msgId,
                Participants =
                {
                    new ConversationParticipant { ConversationId = convId, UserId = sender.Id, Role = ParticipantRole.Member, JoinedAt = now },
                    new ConversationParticipant { ConversationId = convId, UserId = other.Id, Role = ParticipantRole.Member, JoinedAt = now }
                }
            });
            db.Messages.Add(new Message
            {
                Id = msgId,
                ConversationId = convId,
                SenderId = sender.Id,
                Content = "sample.pdf",
                MediaUrl = $"http://localhost:5000/uploads/chat/{sender.Id:N}/sample.pdf",
                MediaPublicId = publicId,
                MessageType = MessageType.File,
                CreatedAt = now
            });
            await db.SaveChangesAsync();

            var sut = CreateService(db);

            // Act & Assert: other user cannot recall
            var recallByOther = () => sut.DeleteMessageAsync(other.Id, msgId);
            await recallByOther.Should().ThrowAsync<AppException>().Where(ex => ex.StatusCode == 403);

            // Act: sender recalls
            await sut.DeleteMessageAsync(sender.Id, msgId);

            // Assert
            var recalled = await db.Messages.FirstAsync(m => m.Id == msgId);
            recalled.IsDeleted.Should().BeTrue();
            recalled.Content.Should().BeNull();
            recalled.MediaUrl.Should().BeNull();

            _fileStorageMock.Verify(f => f.DeleteAsync(publicId, It.IsAny<CancellationToken>()), Times.Once);
            _chatNotifierMock.Verify(n => n.NotifyMessageDeletedAsync(
                It.Is<IEnumerable<Guid>>(ids => ids.Contains(sender.Id) && ids.Contains(other.Id)),
                convId,
                msgId,
                It.IsAny<CancellationToken>()), Times.Once);
        }

        [Fact]
        public async Task SendMessageAsync_EnqueuesWebPushForNonBotRecipientsExcludingSender()
        {
            // Arrange
            await using var db = CreateInMemoryContext();
            var sender = new User { Id = Guid.NewGuid(), Username = "sender", Email = "s@test.com", FullName = "Sender User", PasswordHash = "x" };
            var recipient = new User { Id = Guid.NewGuid(), Username = "recv", Email = "r@test.com", FullName = "Recipient User", PasswordHash = "x" };
            var bot = new User { Id = Guid.NewGuid(), Username = "aibot", Email = "bot@test.com", FullName = "BoxChatter AI", PasswordHash = "x", IsBot = true };
            db.Users.AddRange(sender, recipient, bot);

            var convId = UuidGenerator.NewUuidV7();
            var now = DateTime.UtcNow;
            db.Conversations.Add(new Conversation
            {
                Id = convId,
                Type = ConversationType.Group,
                Name = "Nhóm Dev",
                CreatedAt = now,
                UpdatedAt = now,
                Participants =
                {
                    new ConversationParticipant { ConversationId = convId, UserId = sender.Id, Role = ParticipantRole.Admin, JoinedAt = now },
                    new ConversationParticipant { ConversationId = convId, UserId = recipient.Id, Role = ParticipantRole.Member, JoinedAt = now },
                    new ConversationParticipant { ConversationId = convId, UserId = bot.Id, Role = ParticipantRole.Member, JoinedAt = now }
                }
            });
            await db.SaveChangesAsync();

            var sut = CreateService(db, new AiSettings { BotUserId = bot.Id });

            // Act
            await sut.SendMessageAsync(sender.Id, convId, new SendMessageRequest
            {
                Content = "Chào cả nhóm!",
                MessageType = MessageType.Text
            });

            // Assert
            _webPushMock.Verify(w => w.EnqueueMessagePush(
                It.Is<PushDispatchWorkItem>(item =>
                    item.ConversationId == convId &&
                    item.Title == "Sender User trong Nhóm Dev" &&
                    item.Body == "Chào cả nhóm!" &&
                    item.RecipientUserIds.Count == 1 &&
                    item.RecipientUserIds[0] == recipient.Id)),
                Times.Once);
        }
    }
}
