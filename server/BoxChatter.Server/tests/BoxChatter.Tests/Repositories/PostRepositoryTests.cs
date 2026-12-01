using BoxChatter.Domain.Entities;
using BoxChatter.Domain.Enums;
using BoxChatter.Infrastructure.Data;
using BoxChatter.Infrastructure.Repositories;
using FluentAssertions;
using Microsoft.EntityFrameworkCore;

namespace BoxChatter.Tests.Repositories
{
    /// <summary>
    /// Repository-level tests for <see cref="PostRepository"/> verifying feed visibility rules and composite cursor pagination.
    /// </summary>
    public class PostRepositoryTests
    {
        private static AppDbContext CreateInMemoryContext()
        {
            var options = new DbContextOptionsBuilder<AppDbContext>()
                .UseInMemoryDatabase($"BoxChatter_PostRepo_{Guid.NewGuid():N}")
                .Options;

            return new AppDbContext(options);
        }

        [Fact]
        public async Task GetFeedAsync_ShouldExcludeFriendsOnlyMeStrangersAndBlockedUsers()
        {
            // Arrange
            await using var db = CreateInMemoryContext();
            var viewerId = Guid.NewGuid();
            var friendId = Guid.NewGuid();
            var strangerId = Guid.NewGuid();
            var blockedUserId = Guid.NewGuid();

            db.Users.AddRange(
                new User { Id = viewerId, Username = "viewer", Email = "v@test.com", FullName = "Viewer", PasswordHash = "x" },
                new User { Id = friendId, Username = "friend", Email = "f@test.com", FullName = "Friend", PasswordHash = "x" },
                new User { Id = strangerId, Username = "stranger", Email = "s@test.com", FullName = "Stranger", PasswordHash = "x" },
                new User { Id = blockedUserId, Username = "blocked", Email = "b@test.com", FullName = "Blocked", PasswordHash = "x" });

            db.Friendships.AddRange(
                new Friendship { Id = Guid.NewGuid(), RequesterId = viewerId, AddresseeId = friendId, Status = FriendshipStatus.Accepted },
                new Friendship { Id = Guid.NewGuid(), RequesterId = blockedUserId, AddresseeId = viewerId, Status = FriendshipStatus.Blocked });

            var ownOnlyMeId = Guid.NewGuid();
            var friendPublicId = Guid.NewGuid();
            var friendFriendsId = Guid.NewGuid();
            var friendOnlyMeId = Guid.NewGuid();
            var strangerPublicId = Guid.NewGuid();
            var blockedPublicId = Guid.NewGuid();

            var now = DateTime.UtcNow;
            db.Posts.AddRange(
                new Post { Id = ownOnlyMeId, UserId = viewerId, Content = "My OnlyMe", Privacy = PostPrivacy.OnlyMe, CreatedAt = now.AddMinutes(-1) },
                new Post { Id = friendPublicId, UserId = friendId, Content = "Friend Public", Privacy = PostPrivacy.Public, CreatedAt = now.AddMinutes(-2) },
                new Post { Id = friendFriendsId, UserId = friendId, Content = "Friend Friends", Privacy = PostPrivacy.Friends, CreatedAt = now.AddMinutes(-3) },
                new Post { Id = friendOnlyMeId, UserId = friendId, Content = "Friend OnlyMe", Privacy = PostPrivacy.OnlyMe, CreatedAt = now.AddMinutes(-4) },
                new Post { Id = strangerPublicId, UserId = strangerId, Content = "Stranger Public", Privacy = PostPrivacy.Public, CreatedAt = now.AddMinutes(-5) },
                new Post { Id = blockedPublicId, UserId = blockedUserId, Content = "Blocked Public", Privacy = PostPrivacy.Public, CreatedAt = now.AddMinutes(-6) });

            await db.SaveChangesAsync();

            var repo = new PostRepository(db);

            // Act
            var feed = await repo.GetFeedAsync(viewerId, null, null, 20);

            // Assert
            feed.Items.Select(p => p.Id).Should().BeEquivalentTo(new[]
            {
                ownOnlyMeId,
                friendPublicId,
                friendFriendsId
            });
        }

        [Fact]
        public async Task GetFeedAsync_15PostsWithCollidingTimestamps_ShouldPaginateWithoutDuplicatesOrOmissions()
        {
            // Arrange
            await using var db = CreateInMemoryContext();
            var viewerId = Guid.NewGuid();
            db.Users.Add(new User
            {
                Id = viewerId,
                Username = "viewer",
                Email = "v2@test.com",
                FullName = "Viewer Two",
                PasswordHash = "x"
            });

            var sharedTimestamp = new DateTime(2026, 12, 1, 12, 0, 0, 500, DateTimeKind.Utc);
            var createdIds = new List<Guid>();

            for (var i = 0; i < 15; i++)
            {
                var id = Guid.NewGuid();
                createdIds.Add(id);

                // First 6 posts share exact same millisecond CreatedAt to test composite (CreatedAt, Id) tie-breaking
                var createdAt = i < 6 ? sharedTimestamp : sharedTimestamp.AddSeconds(-i);
                db.Posts.Add(new Post
                {
                    Id = id,
                    UserId = viewerId,
                    Content = $"Post {i}",
                    Privacy = PostPrivacy.Public,
                    CreatedAt = createdAt
                });
            }

            await db.SaveChangesAsync();

            var repo = new PostRepository(db);

            // Act
            var page1 = await repo.GetFeedAsync(viewerId, null, null, 10);
            var cursor = BoxChatter.Application.Helpers.CursorHelper.Decode(page1.NextCursor!);
            var page2 = await repo.GetFeedAsync(viewerId, cursor.CreatedAtUtc, cursor.Id, 10);

            // Assert
            page1.Items.Should().HaveCount(10);
            page1.HasMore.Should().BeTrue();
            page1.NextCursor.Should().NotBeNullOrWhiteSpace();

            page2.Items.Should().HaveCount(5);
            page2.HasMore.Should().BeFalse();
            page2.NextCursor.Should().BeNull();

            var combinedIds = page1.Items.Select(x => x.Id).Concat(page2.Items.Select(x => x.Id)).ToList();
            combinedIds.Should().OnlyHaveUniqueItems();
            combinedIds.Should().BeEquivalentTo(createdIds);
        }

        [Fact]
        public async Task GetFeedAsync_NewPostInsertedAfterPage1_ShouldNotDuplicateItemsOnPage2()
        {
            // Arrange
            await using var db = CreateInMemoryContext();
            var viewerId = Guid.NewGuid();
            db.Users.Add(new User
            {
                Id = viewerId,
                Username = "viewer",
                Email = "v3@test.com",
                FullName = "Viewer Three",
                PasswordHash = "x"
            });

            var baseTime = new DateTime(2026, 12, 1, 10, 0, 0, DateTimeKind.Utc);
            for (var i = 0; i < 15; i++)
            {
                db.Posts.Add(new Post
                {
                    Id = Guid.NewGuid(),
                    UserId = viewerId,
                    Content = $"Initial Post {i}",
                    Privacy = PostPrivacy.Public,
                    CreatedAt = baseTime.AddMinutes(-i)
                });
            }

            await db.SaveChangesAsync();
            var repo = new PostRepository(db);

            // Act: load page 1, then insert a brand new post at the top before loading page 2
            var page1 = await repo.GetFeedAsync(viewerId, null, null, 10);

            var brandNewPostId = Guid.NewGuid();
            db.Posts.Add(new Post
            {
                Id = brandNewPostId,
                UserId = viewerId,
                Content = "Brand New Post",
                Privacy = PostPrivacy.Public,
                CreatedAt = baseTime.AddMinutes(5)
            });
            await db.SaveChangesAsync();

            var cursor = BoxChatter.Application.Helpers.CursorHelper.Decode(page1.NextCursor!);
            var page2 = await repo.GetFeedAsync(viewerId, cursor.CreatedAtUtc, cursor.Id, 10);

            // Assert
            page1.Items.Should().HaveCount(10);
            page2.Items.Should().HaveCount(5);
            page2.Items.Select(p => p.Id).Should().NotContain(brandNewPostId);
            page2.Items.Select(p => p.Id).Should().NotIntersectWith(page1.Items.Select(p => p.Id));
        }

        [Fact]
        public async Task GetFeedAsync_AfterUnfriend_ShouldExcludeFormerFriendsOnlyPosts()
        {
            // Arrange
            await using var db = CreateInMemoryContext();
            var viewerId = Guid.NewGuid();
            var formerFriendId = Guid.NewGuid();

            db.Users.AddRange(
                new User { Id = viewerId, Username = "viewer", Email = "v4@test.com", FullName = "Viewer Four", PasswordHash = "x" },
                new User { Id = formerFriendId, Username = "former", Email = "ff@test.com", FullName = "Former Friend", PasswordHash = "x" });

            var friendship = new Friendship
            {
                Id = Guid.NewGuid(),
                RequesterId = viewerId,
                AddresseeId = formerFriendId,
                Status = FriendshipStatus.Accepted
            };
            db.Friendships.Add(friendship);

            var friendsOnlyPostId = Guid.NewGuid();
            db.Posts.Add(new Post
            {
                Id = friendsOnlyPostId,
                UserId = formerFriendId,
                Content = "Friends only secret",
                Privacy = PostPrivacy.Friends,
                CreatedAt = DateTime.UtcNow
            });
            await db.SaveChangesAsync();

            var repo = new PostRepository(db);
            var feedBefore = await repo.GetFeedAsync(viewerId, null, null, 10);

            // Act: unfriend
            db.Friendships.Remove(friendship);
            await db.SaveChangesAsync();
            var feedAfter = await repo.GetFeedAsync(viewerId, null, null, 10);

            // Assert
            feedBefore.Items.Select(p => p.Id).Should().Contain(friendsOnlyPostId);
            feedAfter.Items.Should().BeEmpty();
        }

        [Fact]
        public async Task ToggleLikeAsync_SequentialToggles_ShouldMaintainAccurateStateAndCount()
        {
            // Arrange
            await using var db = CreateInMemoryContext();
            var userId = Guid.NewGuid();
            var postId = Guid.NewGuid();

            db.Users.Add(new User
            {
                Id = userId,
                Username = "liker",
                Email = "like@test.com",
                FullName = "Liker",
                PasswordHash = "x"
            });
            db.Posts.Add(new Post
            {
                Id = postId,
                UserId = userId,
                Content = "Likeable post",
                Privacy = PostPrivacy.Public,
                CreatedAt = DateTime.UtcNow
            });
            await db.SaveChangesAsync();

            var repo = new PostRepository(db);

            // Act
            var firstToggle = await repo.ToggleLikeAsync(postId, userId);
            var secondToggle = await repo.ToggleLikeAsync(postId, userId);

            // Assert
            firstToggle.IsLiked.Should().BeTrue();
            firstToggle.LikesCount.Should().Be(1);

            secondToggle.IsLiked.Should().BeFalse();
            secondToggle.LikesCount.Should().Be(0);
        }
    }
}
