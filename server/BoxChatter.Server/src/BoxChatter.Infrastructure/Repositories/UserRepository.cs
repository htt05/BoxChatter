using BoxChatter.Application.Interfaces;
using BoxChatter.Domain.Entities;
using BoxChatter.Domain.Enums;
using BoxChatter.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;

namespace BoxChatter.Infrastructure.Repositories
{
    /// <summary>
    /// Entity Framework Core repository implementation for <see cref="User"/> entities.
    /// </summary>
    public class UserRepository : GenericRepository<User>, IUserRepository
    {
        private readonly AppDbContext _appDbContext;

        /// <summary>
        /// Initializes a new instance of the <see cref="UserRepository"/> class.
        /// </summary>
        /// <param name="dbContext">The application database context.</param>
        public UserRepository(AppDbContext dbContext)
            : base(dbContext)
        {
            _appDbContext = dbContext;
        }

        /// <inheritdoc />
        public async Task<User?> GetByEmailAsync(string email, CancellationToken cancellationToken = default)
        {
            return await DbSet.FirstOrDefaultAsync(u => u.Email == email, cancellationToken);
        }

        /// <inheritdoc />
        public async Task<User?> GetByUsernameAsync(string username, CancellationToken cancellationToken = default)
        {
            return await DbSet.FirstOrDefaultAsync(u => u.Username == username, cancellationToken);
        }

        /// <inheritdoc />
        public async Task<bool> ExistsByEmailOrUsernameAsync(
            string email,
            string username,
            CancellationToken cancellationToken = default)
        {
            return await DbSet.AnyAsync(
                u => u.Email == email || u.Username == username,
                cancellationToken);
        }

        /// <inheritdoc />
        public async Task<IReadOnlyList<User>> SearchUsersAsync(
            Guid currentUserId,
            string query,
            int limit,
            CancellationToken cancellationToken = default)
        {
            var queryBuilder = DbSet
                .AsNoTracking()
                .Where(u => u.Id != currentUserId && !u.IsBot);

            if (_appDbContext.Database.IsRelational())
            {
                var likePattern = LikePatternHelper.BuildContainsPattern(query);
                queryBuilder = queryBuilder.Where(u =>
                    EF.Functions.Like(u.Username, likePattern, LikePatternHelper.EscapeCharacter)
                    || EF.Functions.Like(u.FullName, likePattern, LikePatternHelper.EscapeCharacter));
            }
            else
            {
                queryBuilder = queryBuilder.Where(u =>
                    u.Username.Contains(query, StringComparison.OrdinalIgnoreCase)
                    || u.FullName.Contains(query, StringComparison.OrdinalIgnoreCase));
            }

            return await queryBuilder
                .Where(u => !_appDbContext.Friendships.Any(f =>
                    f.Status == FriendshipStatus.Blocked
                    && ((f.RequesterId == currentUserId && f.AddresseeId == u.Id)
                        || (f.RequesterId == u.Id && f.AddresseeId == currentUserId))))
                .OrderBy(u => u.FullName)
                .ThenBy(u => u.Username)
                .Take(limit)
                .ToListAsync(cancellationToken);
        }

        /// <inheritdoc />
        public async Task<IReadOnlyList<User>> GetByIdsAsync(
            IReadOnlyCollection<Guid> userIds,
            CancellationToken cancellationToken = default)
        {
            if (userIds.Count == 0)
            {
                return Array.Empty<User>();
            }

            return await DbSet
                .AsNoTracking()
                .Where(u => userIds.Contains(u.Id))
                .ToListAsync(cancellationToken);
        }
    }
}
