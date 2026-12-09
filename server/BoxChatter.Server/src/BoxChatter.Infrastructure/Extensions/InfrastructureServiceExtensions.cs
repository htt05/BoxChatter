using BoxChatter.Application.Interfaces;
using BoxChatter.Application.Models.Settings;
using BoxChatter.Infrastructure.Data;
using BoxChatter.Infrastructure.Repositories;
using BoxChatter.Infrastructure.Security;
using BoxChatter.Infrastructure.Services;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace BoxChatter.Infrastructure.Extensions
{
    /// <summary>
    /// Dependency injection extensions for registering Infrastructure layer services.
    /// </summary>
    public static class InfrastructureServiceExtensions
    {
        /// <summary>
        /// Registers database context, repositories, unit of work, storage providers, and security services.
        /// </summary>
        /// <param name="services">The service collection to configure.</param>
        /// <param name="configuration">The application configuration containing connection strings.</param>
        /// <param name="localUploadsRootPath">Optional absolute root path for local file storage fallback.</param>
        /// <returns>The updated <see cref="IServiceCollection"/> instance.</returns>
        public static IServiceCollection AddInfrastructureServices(
            this IServiceCollection services,
            IConfiguration configuration,
            string? localUploadsRootPath = null)
        {
            var connectionString = configuration.GetConnectionString("DefaultConnection");

            if (string.IsNullOrWhiteSpace(connectionString))
            {
                throw new InvalidOperationException("Connection string 'DefaultConnection' is not configured.");
            }

            services.AddDbContext<AppDbContext>(options =>
            {
                options.UseSqlServer(connectionString, sqlOptions =>
                {
                    sqlOptions.UseCompatibilityLevel(120);
                    sqlOptions.EnableRetryOnFailure(
                        maxRetryCount: 3,
                        maxRetryDelay: TimeSpan.FromSeconds(5),
                        errorNumbersToAdd: null);
                });
            });

            services.AddScoped(typeof(IGenericRepository<>), typeof(GenericRepository<>));
            services.AddScoped<IUserRepository, UserRepository>();
            services.AddScoped<IRefreshTokenRepository, RefreshTokenRepository>();
            services.AddScoped<IFriendshipRepository, FriendshipRepository>();
            services.AddScoped<IPostRepository, PostRepository>();
            services.AddScoped<ICommentRepository, CommentRepository>();
            services.AddScoped<IConversationRepository, ConversationRepository>();
            services.AddScoped<IMessageRepository, MessageRepository>();
            services.AddScoped<INotificationRepository, NotificationRepository>();
            services.AddScoped<IUnitOfWork, UnitOfWork>();

            services.AddSingleton<IPresenceTracker, InMemoryPresenceTracker>();
            services.AddSingleton<IPasswordHasher, BCryptPasswordHasher>();
            services.AddSingleton<ITokenService, JwtTokenService>();

            services.AddMemoryCache();
            services.AddHttpClient();
            services.AddHttpClient("RssFeedClient", client =>
            {
                client.Timeout = TimeSpan.FromSeconds(30);
                client.DefaultRequestHeaders.UserAgent.ParseAdd("BoxChatterRssSync/1.0");
            });

            var rssSection = configuration.GetSection(RssSyncSettings.SectionName);
            services.Configure<RssSyncSettings>(rssSection);
            services.AddScoped<IRssFeedFetcher, RssFeedFetcher>();

            var aiSection = configuration.GetSection(AiSettings.SectionName);
            services.Configure<AiSettings>(aiSection);

            services.AddSingleton<IAiRateLimitService, AiRateLimitService>();
            services.AddSingleton<IAiStreamCoordinator, AiStreamCoordinator>();
            services.AddScoped<IAiChatService, GeminiAiChatService>();

            var cloudinarySection = configuration.GetSection(CloudinarySettings.SectionName);
            services.Configure<CloudinarySettings>(cloudinarySection);
            var cloudinarySettings = cloudinarySection.Get<CloudinarySettings>();

            if (cloudinarySettings?.IsConfigured == true)
            {
                services.AddSingleton<IFileStorageService, CloudinaryStorageService>();
            }
            else
            {
                RegisterLocalFileStorage(services, localUploadsRootPath);
            }

            return services;
        }

        private static void RegisterLocalFileStorage(IServiceCollection services, string? localUploadsRootPath)
        {
            var uploadsPath = string.IsNullOrWhiteSpace(localUploadsRootPath)
                ? Path.Combine(Directory.GetCurrentDirectory(), "wwwroot", "uploads")
                : localUploadsRootPath;

            services.AddSingleton<IFileStorageService>(sp =>
            {
                var logger = sp.GetRequiredService<ILogger<LocalFileStorageService>>();
                return new LocalFileStorageService(uploadsPath, logger);
            });
        }
    }
}
