using BoxChatter.Application.Interfaces;
using BoxChatter.Domain.Entities;
using BoxChatter.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;

namespace BoxChatter.Infrastructure.Repositories
{
    /// <summary>
    /// Entity Framework Core repository implementation for <see cref="User"/> entities.
    /// </summary>
    public class UserRepository : GenericRepository<User>, IUserRepository
    {
        /// <summary>
        /// Initializes a new instance of the <see cref="UserRepository"/> class.
        /// </summary>
        /// <param name="dbContext">The application database context.</param>
        public UserRepository(AppDbContext dbContext)
            : base(dbContext)
        {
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
    }
}
