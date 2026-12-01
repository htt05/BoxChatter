using BoxChatter.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace BoxChatter.Infrastructure.Data
{
    /// <summary>
    /// Entity Framework Core database context for the BoxChatter application.
    /// </summary>
    public class AppDbContext : DbContext
    {
        /// <summary>
        /// Initializes a new instance of the <see cref="AppDbContext"/> class.
        /// </summary>
        /// <param name="options">The options used to configure the database context.</param>
        public AppDbContext(DbContextOptions<AppDbContext> options)
            : base(options)
        {
        }

        /// <summary>
        /// Gets or sets the users table.
        /// </summary>
        public DbSet<User> Users => Set<User>();

        /// <summary>
        /// Gets or sets the refresh tokens table.
        /// </summary>
        public DbSet<RefreshToken> RefreshTokens => Set<RefreshToken>();

        /// <summary>
        /// Gets or sets the friendships table.
        /// </summary>
        public DbSet<Friendship> Friendships => Set<Friendship>();

        /// <summary>
        /// Configures entity mappings by scanning the Infrastructure assembly for configurations.
        /// </summary>
        /// <param name="modelBuilder">The builder used to construct the EF Core model.</param>
        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            base.OnModelCreating(modelBuilder);
            modelBuilder.ApplyConfigurationsFromAssembly(typeof(AppDbContext).Assembly);
        }
    }
}
