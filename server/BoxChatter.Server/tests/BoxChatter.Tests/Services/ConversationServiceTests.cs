using BoxChatter.Application.Interfaces;
using BoxChatter.Application.Models.Requests;
using BoxChatter.Application.Models.Responses;
using BoxChatter.Application.Services;
using BoxChatter.Domain.Entities;
using BoxChatter.Domain.Enums;
using BoxChatter.Domain.Exceptions;
using BoxChatter.Infrastructure.Data;
using BoxChatter.Infrastructure.Repositories;
using FluentAssertions;
using Microsoft.EntityFrameworkCore;
using Moq;

namespace BoxChatter.Tests.Services
{
    /// <summary>
    /// Unit and repository-backed tests for <see cref="ConversationService"/>.
    /// </summary>
    public class ConversationServiceTests
    {
        private readonly Mock<IPresenceTracker> _presenceTrackerMock = new();
        private readonly Mock<IChatNotifier> _chatNotifierMock = new();

        public ConversationServiceTests()
        {
            _presenceTrackerMock
                .Setup(p => p.GetOnlineUsers(It.IsAny<IEnumerable<Guid>>()))
                .Returns(Array.Empty<Guid>());
        }

        private static AppDbContext CreateInMemoryContext()
        {
            var options = new DbContextOptionsBuilder<AppDbContext>()
                .UseInMemoryDatabase($"BoxChatter_ConvSvc_{Guid.NewGuid():N}")
                .Options;

            return new AppDbContext(options);
        }

        private ConversationService CreateService(AppDbContext db)
        {
            return new ConversationService(
                new ConversationRepository(db),
                new MessageRepository(db),
                new UserRepository(db),
                new FriendshipRepository(db),
                _presenceTrackerMock.Object,
                _chatNotifierMock.Object,
                new UnitOfWork(db));
        }

        [Fact]
        public async Task GetOrCreateDirectConversationAsync_CalledTwiceBetweenSameUsers_DoesNotCreateDuplicate()
        {
            // Arrange
            await using var db = CreateInMemoryContext();
            var userA = new User { Id = Guid.NewGuid(), Username = "usera", Email = "a@test.com", FullName = "User A", PasswordHash = "x" };
            var userB = new User { Id = Guid.NewGuid(), Username = "userb", Email = "b@test.com", FullName = "User B", PasswordHash = "x" };
            db.Users.AddRange(userA, userB);
            await db.SaveChangesAsync();

            var sut = CreateService(db);

            // Act
            var (first, createdFirst) = await sut.GetOrCreateDirectConversationAsync(userA.Id, userB.Id);
            var (second, createdSecond) = await sut.GetOrCreateDirectConversationAsync(userB.Id, userA.Id);

            // Assert
            createdFirst.Should().BeTrue();
            createdSecond.Should().BeFalse();
            first.Id.Should().Be(second.Id);
            (await db.Conversations.CountAsync()).Should().Be(1);
        }

        [Fact]
        public async Task GetOrCreateDirectConversationAsync_WhenUsersAreBlocked_ThrowsForbidden403()
        {
            // Arrange
            await using var db = CreateInMemoryContext();
            var userA = new User { Id = Guid.NewGuid(), Username = "usera", Email = "a@test.com", FullName = "User A", PasswordHash = "x" };
            var userB = new User { Id = Guid.NewGuid(), Username = "userb", Email = "b@test.com", FullName = "User B", PasswordHash = "x" };
            db.Users.AddRange(userA, userB);
            db.Friendships.Add(new Friendship
            {
                Id = Guid.NewGuid(),
                RequesterId = userB.Id,
                AddresseeId = userA.Id,
                Status = FriendshipStatus.Blocked
            });
            await db.SaveChangesAsync();

            var sut = CreateService(db);

            // Act
            var act = () => sut.GetOrCreateDirectConversationAsync(userA.Id, userB.Id);

            // Assert
            await act.Should().ThrowAsync<AppException>()
                .Where(ex => ex.StatusCode == 403);
        }

        [Fact]
        public async Task GroupManagement_MemberCannotRenameOrKick_LastAdminLeaveTransfersRole()
        {
            // Arrange
            await using var db = CreateInMemoryContext();
            var admin = new User { Id = Guid.NewGuid(), Username = "admin", Email = "a@test.com", FullName = "Admin User", PasswordHash = "x" };
            var member1 = new User { Id = Guid.NewGuid(), Username = "member1", Email = "m1@test.com", FullName = "Member One", PasswordHash = "x" };
            var member2 = new User { Id = Guid.NewGuid(), Username = "member2", Email = "m2@test.com", FullName = "Member Two", PasswordHash = "x" };
            db.Users.AddRange(admin, member1, member2);
            await db.SaveChangesAsync();

            var sut = CreateService(db);
            var group = await sut.CreateGroupConversationAsync(
                admin.Id,
                new CreateGroupConversationRequest
                {
                    Name = "Team Alpha",
                    ParticipantIds = [member1.Id, member2.Id]
                });

            // Make member1 joined strictly earlier than member2 for deterministic promotion
            var p1 = await db.ConversationParticipants.FirstAsync(p => p.ConversationId == group.Id && p.UserId == member1.Id);
            var p2 = await db.ConversationParticipants.FirstAsync(p => p.ConversationId == group.Id && p.UserId == member2.Id);
            p1.JoinedAt = DateTime.UtcNow.AddMinutes(-10);
            p2.JoinedAt = DateTime.UtcNow.AddMinutes(-5);
            await db.SaveChangesAsync();

            // Act & Assert: non-admin cannot rename
            var renameByMember = () => sut.UpdateGroupConversationAsync(
                member1.Id,
                group.Id,
                new UpdateGroupConversationRequest { Name = "Hacked Name" });
            await renameByMember.Should().ThrowAsync<AppException>().Where(ex => ex.StatusCode == 403);

            // Act & Assert: non-admin cannot kick another member
            var kickByMember = () => sut.RemoveParticipantAsync(member1.Id, group.Id, member2.Id);
            await kickByMember.Should().ThrowAsync<AppException>().Where(ex => ex.StatusCode == 403);

            // Act: last admin leaves -> longest-standing member (member1) becomes Admin
            await sut.RemoveParticipantAsync(admin.Id, group.Id, admin.Id);

            // Assert
            var updatedMember1 = await db.ConversationParticipants
                .FirstAsync(p => p.ConversationId == group.Id && p.UserId == member1.Id);
            var updatedMember2 = await db.ConversationParticipants
                .FirstAsync(p => p.ConversationId == group.Id && p.UserId == member2.Id);

            updatedMember1.Role.Should().Be(ParticipantRole.Admin);
            updatedMember2.Role.Should().Be(ParticipantRole.Member);
        }

        [Fact]
        public async Task GetConversationsAsync_WhenDirectCounterpartIsBlocked_SetsBlockFlagsAndHidesPresence()
        {
            // Arrange
            await using var db = CreateInMemoryContext();
            var userA = new User { Id = Guid.NewGuid(), Username = "usera", Email = "a@test.com", FullName = "User A", PasswordHash = "x", IsOnline = true };
            var userB = new User { Id = Guid.NewGuid(), Username = "userb", Email = "b@test.com", FullName = "User B", PasswordHash = "x", IsOnline = true, LastSeen = DateTime.UtcNow };
            db.Users.AddRange(userA, userB);
            await db.SaveChangesAsync();

            var sut = CreateService(db);
            var (conversation, _) = await sut.GetOrCreateDirectConversationAsync(userA.Id, userB.Id);

            db.Friendships.Add(new Friendship
            {
                Id = Guid.NewGuid(),
                RequesterId = userA.Id,
                AddresseeId = userB.Id,
                Status = FriendshipStatus.Blocked,
                CreatedAt = DateTime.UtcNow,
                UpdatedAt = DateTime.UtcNow
            });
            await db.SaveChangesAsync();

            _presenceTrackerMock
                .Setup(p => p.GetOnlineUsers(It.IsAny<IEnumerable<Guid>>()))
                .Returns([userA.Id, userB.Id]);

            // Act
            var blockerView = (await sut.GetConversationsAsync(userA.Id)).Single(c => c.Id == conversation.Id);
            var blockedView = (await sut.GetConversationsAsync(userB.Id)).Single(c => c.Id == conversation.Id);

            // Assert
            blockerView.IsBlocked.Should().BeTrue();
            blockerView.BlockedByMe.Should().BeTrue();
            blockerView.IsOnline.Should().BeFalse();
            blockerView.LastSeen.Should().BeNull();
            blockerView.Participants.Single(p => p.UserId == userB.Id).IsOnline.Should().BeFalse();

            blockedView.IsBlocked.Should().BeTrue();
            blockedView.BlockedByMe.Should().BeFalse();
            blockedView.IsOnline.Should().BeFalse();
            blockedView.LastSeen.Should().BeNull();
            blockedView.Participants.Single(p => p.UserId == userA.Id).IsOnline.Should().BeFalse();
        }
    }
}
