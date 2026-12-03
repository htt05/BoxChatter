using BoxChatter.Application.Helpers;
using BoxChatter.Domain.Entities;
using BoxChatter.Domain.Enums;
using BoxChatter.Infrastructure.Data;
using BoxChatter.Infrastructure.Repositories;
using FluentAssertions;
using Microsoft.EntityFrameworkCore;

namespace BoxChatter.Tests.Repositories
{
    /// <summary>
    /// Repository-level tests for <see cref="NotificationRepository"/> verifying cursor pagination,
    /// unread filtering, query filters, and bulk read operations.
    /// </summary>
    public class NotificationRepositoryTests
    {
        private static AppDbContext CreateInMemoryContext()
        {
            var options = new DbContextOptionsBuilder<AppDbContext>()
                .UseInMemoryDatabase($"BoxChatter_NotifRepo_{Guid.NewGuid():N}")
                .Options;

            return new AppDbContext(options);
        }

        [Fact]
        public async Task GetNotificationsAsync_CollidingTimestamps_ShouldPaginateWithoutDuplicatesOrOmissions()
        {
            // Arrange
            await using var db = CreateInMemoryContext();
            var recipientId = Guid.NewGuid();
            var actorId = Guid.NewGuid();

            db.Users.AddRange(
                new User { Id = recipientId, Username = "recipient", Email = "r@test.com", FullName = "Recipient", PasswordHash = "x" },
                new User { Id = actorId, Username = "actor", Email = "a@test.com", FullName = "Actor", PasswordHash = "x" });

            var sharedTime = new DateTime(2026, 12, 2, 10, 0, 0, DateTimeKind.Utc);
            var createdIds = new List<Guid>();

            for (var i = 0; i < 12; i++)
            {
                var id = Guid.NewGuid();
                createdIds.Add(id);
                db.Notifications.Add(new Notification
                {
                    Id = id,
                    RecipientId = recipientId,
                    ActorId = actorId,
                    Type = NotificationType.Like,
                    ReferenceId = Guid.NewGuid(),
                    IsRead = i >= 8,
                    CreatedAt = i < 5 ? sharedTime : sharedTime.AddMinutes(-i)
                });
            }

            await db.SaveChangesAsync();
            var repo = new NotificationRepository(db);

            // Act
            var page1 = await repo.GetNotificationsAsync(recipientId, null, null, 7, unreadOnly: false);
            var decoded = CursorHelper.Decode(page1.NextCursor!);
            var page2 = await repo.GetNotificationsAsync(recipientId, decoded.CreatedAtUtc, decoded.Id, 7, unreadOnly: false);

            // Assert
            page1.Items.Should().HaveCount(7);
            page1.HasMore.Should().BeTrue();
            page1.UnreadCount.Should().Be(8);

            page2.Items.Should().HaveCount(5);
            page2.HasMore.Should().BeFalse();
            page2.NextCursor.Should().BeNull();

            var combinedIds = page1.Items.Select(n => n.Id).Concat(page2.Items.Select(n => n.Id)).ToList();
            combinedIds.Should().OnlyHaveUniqueItems();
            combinedIds.Should().BeEquivalentTo(createdIds);
        }

        [Fact]
        public async Task GetNotificationsAsync_UnreadOnlyAndSoftDeletedActor_ShouldFilterAccurately()
        {
            // Arrange
            await using var db = CreateInMemoryContext();
            var recipientId = Guid.NewGuid();
            var activeActorId = Guid.NewGuid();
            var deletedActorId = Guid.NewGuid();

            db.Users.AddRange(
                new User { Id = recipientId, Username = "rec", Email = "rec@test.com", FullName = "Recipient", PasswordHash = "x" },
                new User { Id = activeActorId, Username = "act", Email = "act@test.com", FullName = "Active Actor", PasswordHash = "x" },
                new User { Id = deletedActorId, Username = "del", Email = "del@test.com", FullName = "Deleted Actor", PasswordHash = "x", IsDeleted = true });

            var unreadActiveId = Guid.NewGuid();
            var readActiveId = Guid.NewGuid();
            var unreadDeletedActorId = Guid.NewGuid();

            db.Notifications.AddRange(
                new Notification { Id = unreadActiveId, RecipientId = recipientId, ActorId = activeActorId, Type = NotificationType.Comment, ReferenceId = Guid.NewGuid(), IsRead = false },
                new Notification { Id = readActiveId, RecipientId = recipientId, ActorId = activeActorId, Type = NotificationType.Like, ReferenceId = Guid.NewGuid(), IsRead = true },
                new Notification { Id = unreadDeletedActorId, RecipientId = recipientId, ActorId = deletedActorId, Type = NotificationType.FriendRequest, ReferenceId = deletedActorId, IsRead = false });

            await db.SaveChangesAsync();
            var repo = new NotificationRepository(db);

            // Act
            var unreadPage = await repo.GetNotificationsAsync(recipientId, null, null, 20, unreadOnly: true);

            // Assert
            unreadPage.Items.Select(n => n.Id).Should().Equal(unreadActiveId);
            unreadPage.UnreadCount.Should().Be(1);
        }

        [Fact]
        public async Task MarkAllAsReadAsync_ShouldMarkOnlyRecipientNotificationsAsRead()
        {
            // Arrange
            await using var db = CreateInMemoryContext();
            var recipientA = Guid.NewGuid();
            var recipientB = Guid.NewGuid();
            var actor = Guid.NewGuid();

            db.Users.AddRange(
                new User { Id = recipientA, Username = "reca", Email = "reca@test.com", FullName = "Rec A", PasswordHash = "x" },
                new User { Id = recipientB, Username = "recb", Email = "recb@test.com", FullName = "Rec B", PasswordHash = "x" },
                new User { Id = actor, Username = "actor", Email = "actor@test.com", FullName = "Actor", PasswordHash = "x" });

            db.Notifications.AddRange(
                new Notification { Id = Guid.NewGuid(), RecipientId = recipientA, ActorId = actor, Type = NotificationType.Like, ReferenceId = Guid.NewGuid(), IsRead = false },
                new Notification { Id = Guid.NewGuid(), RecipientId = recipientA, ActorId = actor, Type = NotificationType.Comment, ReferenceId = Guid.NewGuid(), IsRead = false },
                new Notification { Id = Guid.NewGuid(), RecipientId = recipientB, ActorId = actor, Type = NotificationType.Like, ReferenceId = Guid.NewGuid(), IsRead = false });

            await db.SaveChangesAsync();
            var repo = new NotificationRepository(db);

            // Act
            await repo.MarkAllAsReadAsync(recipientA);

            // Assert
            (await repo.GetUnreadCountAsync(recipientA)).Should().Be(0);
            (await repo.GetUnreadCountAsync(recipientB)).Should().Be(1);
        }

        [Fact]
        public async Task DeleteFriendRequestNotificationsAsync_ShouldDeleteOnlyMatchingFriendRequestAndReturnIds()
        {
            // Arrange
            await using var db = CreateInMemoryContext();
            var recipientId = Guid.NewGuid();
            var actorId = Guid.NewGuid();

            db.Users.AddRange(
                new User { Id = recipientId, Username = "rec_fr", Email = "rec_fr@test.com", FullName = "Rec FR", PasswordHash = "x" },
                new User { Id = actorId, Username = "act_fr", Email = "act_fr@test.com", FullName = "Act FR", PasswordHash = "x" });

            var friendRequestNotifId = Guid.NewGuid();
            var likeNotifId = Guid.NewGuid();

            db.Notifications.AddRange(
                new Notification { Id = friendRequestNotifId, RecipientId = recipientId, ActorId = actorId, Type = NotificationType.FriendRequest, ReferenceId = actorId, IsRead = false },
                new Notification { Id = likeNotifId, RecipientId = recipientId, ActorId = actorId, Type = NotificationType.Like, ReferenceId = Guid.NewGuid(), IsRead = false });

            await db.SaveChangesAsync();
            var repo = new NotificationRepository(db);

            // Act
            var removedIds = await repo.DeleteFriendRequestNotificationsAsync(recipientId, actorId);
            await db.SaveChangesAsync();

            // Assert
            removedIds.Should().Equal(friendRequestNotifId);
            (await db.Notifications.FindAsync(friendRequestNotifId)).Should().BeNull();
            (await db.Notifications.FindAsync(likeNotifId)).Should().NotBeNull();
        }
    }
}
