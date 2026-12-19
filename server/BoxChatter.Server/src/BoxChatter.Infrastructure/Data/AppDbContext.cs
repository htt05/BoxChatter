using BoxChatter.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Pomelo.EntityFrameworkCore.MySql.Infrastructure;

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
        /// Gets or sets the posts table.
        /// </summary>
        public DbSet<Post> Posts => Set<Post>();

        /// <summary>
        /// Gets or sets the post media table.
        /// </summary>
        public DbSet<PostMedia> PostMedia => Set<PostMedia>();

        /// <summary>
        /// Gets or sets the post likes table.
        /// </summary>
        public DbSet<PostLike> PostLikes => Set<PostLike>();

        /// <summary>
        /// Gets or sets the comments table.
        /// </summary>
        public DbSet<Comment> Comments => Set<Comment>();

        /// <summary>
        /// Gets or sets the chat conversations table.
        /// </summary>
        public DbSet<Conversation> Conversations => Set<Conversation>();

        /// <summary>
        /// Gets or sets the conversation participants table.
        /// </summary>
        public DbSet<ConversationParticipant> ConversationParticipants => Set<ConversationParticipant>();

        /// <summary>
        /// Gets or sets the chat messages table.
        /// </summary>
        public DbSet<Message> Messages => Set<Message>();

        /// <summary>
        /// Gets or sets the notifications table.
        /// </summary>
        public DbSet<Notification> Notifications => Set<Notification>();

        /// <summary>
        /// Gets or sets the user Web Push subscriptions table.
        /// </summary>
        public DbSet<UserPushSubscription> UserPushSubscriptions => Set<UserPushSubscription>();

        /// <summary>
        /// Gets or sets the voice calls table.
        /// </summary>
        public DbSet<Call> Calls => Set<Call>();

        /// <summary>
        /// Configures entity mappings by scanning the Infrastructure assembly for configurations.
        /// </summary>
        /// <param name="modelBuilder">The builder used to construct the EF Core model.</param>
        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            base.OnModelCreating(modelBuilder);
            modelBuilder.HasCharSet("utf8mb4");
            modelBuilder.UseGuidCollation("ascii_bin");
            modelBuilder.ApplyConfigurationsFromAssembly(typeof(AppDbContext).Assembly);
        }
    }
}
