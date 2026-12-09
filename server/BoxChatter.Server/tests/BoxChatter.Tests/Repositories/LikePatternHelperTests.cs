using BoxChatter.Domain.Entities;
using BoxChatter.Domain.Enums;
using BoxChatter.Infrastructure.Data;
using BoxChatter.Infrastructure.Repositories;
using FluentAssertions;
using Microsoft.EntityFrameworkCore;

namespace BoxChatter.Tests.Repositories
{
    /// <summary>
    /// Tests for <see cref="LikePatternHelper"/> and repository wildcard search behavior.
    /// </summary>
    public class LikePatternHelperTests
    {
        private static AppDbContext CreateInMemoryContext()
        {
            var options = new DbContextOptionsBuilder<AppDbContext>()
                .UseInMemoryDatabase($"BoxChatter_LikeSearch_{Guid.NewGuid():N}")
                .Options;

            return new AppDbContext(options);
        }

        [Theory]
        [InlineData("alice", "%alice%")]
        [InlineData("100%", "%100\\%%")]
        [InlineData("user_name", "%user\\_name%")]
        [InlineData("a\\b", "%a\\\\b%")]
        [InlineData("[admin]", "%[admin]%")]
        [InlineData("Nguyễn Văn Ánh", "%Nguyễn Văn Ánh%")]
        public void BuildContainsPattern_ShouldEscapeMySqlWildcardsAndPreserveBrackets(string input, string expected)
        {
            // Arrange & Act
            var result = LikePatternHelper.BuildContainsPattern(input);

            // Assert
            result.Should().Be(expected);
        }

        [Fact]
        public async Task SearchUsersAsync_WithPercentUnderscoreAndBrackets_ShouldNotMatchUnrelatedUsers()
        {
            // Arrange
            await using var db = CreateInMemoryContext();
            var currentUserId = Guid.NewGuid();
            var percentUserId = Guid.NewGuid();
            var underscoreUserId = Guid.NewGuid();
            var bracketUserId = Guid.NewGuid();
            var normalUserId = Guid.NewGuid();

            db.Users.AddRange(
                new User { Id = currentUserId, Username = "me", Email = "me@test.com", FullName = "Me", PasswordHash = "x" },
                new User { Id = percentUserId, Username = "sale_50%", Email = "p@test.com", FullName = "Sale 50% User", PasswordHash = "x" },
                new User { Id = underscoreUserId, Username = "dev_ops", Email = "u@test.com", FullName = "Dev Ops", PasswordHash = "x" },
                new User { Id = bracketUserId, Username = "[vip]_tag", Email = "b@test.com", FullName = "[VIP] Tag", PasswordHash = "x" },
                new User { Id = normalUserId, Username = "plainuser", Email = "n@test.com", FullName = "Plain User", PasswordHash = "x" });

            await db.SaveChangesAsync();
            var repo = new UserRepository(db);

            // Act
            var percentMatches = await repo.SearchUsersAsync(currentUserId, "%", 20);
            var underscoreMatches = await repo.SearchUsersAsync(currentUserId, "_", 20);
            var bracketMatches = await repo.SearchUsersAsync(currentUserId, "[", 20);

            // Assert
            percentMatches.Select(u => u.Id).Should().Equal(percentUserId);
            underscoreMatches.Select(u => u.Id).Should().BeEquivalentTo(new[] { percentUserId, underscoreUserId, bracketUserId });
            bracketMatches.Select(u => u.Id).Should().Equal(bracketUserId);
        }

        [Fact]
        public async Task GetAcceptedFriendshipsAsync_WithWildcardQuery_ShouldMatchOnlyLiteralCharacters()
        {
            // Arrange
            await using var db = CreateInMemoryContext();
            var currentUserId = Guid.NewGuid();
            var literalFriendId = Guid.NewGuid();
            var otherFriendId = Guid.NewGuid();

            db.Users.AddRange(
                new User { Id = currentUserId, Username = "me2", Email = "me2@test.com", FullName = "Me Two", PasswordHash = "x" },
                new User { Id = literalFriendId, Username = "top_100%", Email = "lit@test.com", FullName = "Top 100% Friend", PasswordHash = "x" },
                new User { Id = otherFriendId, Username = "otherfriend", Email = "oth@test.com", FullName = "Other Friend", PasswordHash = "x" });

            db.Friendships.AddRange(
                new Friendship { Id = Guid.NewGuid(), RequesterId = currentUserId, AddresseeId = literalFriendId, Status = FriendshipStatus.Accepted },
                new Friendship { Id = Guid.NewGuid(), RequesterId = currentUserId, AddresseeId = otherFriendId, Status = FriendshipStatus.Accepted });

            await db.SaveChangesAsync();
            var repo = new FriendshipRepository(db);

            // Act
            var matches = await repo.GetAcceptedFriendshipsAsync(currentUserId, "100%");

            // Assert
            matches.Should().HaveCount(1);
            matches[0].AddresseeId.Should().Be(literalFriendId);
        }
    }
}
