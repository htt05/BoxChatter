using System.Diagnostics;
using BoxChatter.Application.Interfaces;
using BoxChatter.Application.Models.Settings;
using BoxChatter.Infrastructure.Data;
using BoxChatter.Infrastructure.Repositories;
using BoxChatter.Infrastructure.Security;
using BoxChatter.Infrastructure.Services;
using Lib.Net.Http.WebPush;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using MySqlConnector;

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

            var serverVersion = ResolveServerVersion(configuration, connectionString);

            services.AddDbContext<AppDbContext>(options =>
            {
                options.UseMySql(connectionString, serverVersion, mySqlOptions =>
                {
                    mySqlOptions.EnableRetryOnFailure(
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
            services.AddScoped<ICallRepository, CallRepository>();
            services.AddScoped<INotificationRepository, NotificationRepository>();
            services.AddScoped<IUserPushSubscriptionRepository, UserPushSubscriptionRepository>();
            services.AddScoped<IUnitOfWork, UnitOfWork>();

            services.AddSingleton<IPresenceTracker, InMemoryPresenceTracker>();
            services.AddSingleton<ICallTracker, InMemoryCallTracker>();
            services.AddSingleton<ICallTimeoutScheduler, CallTimeoutScheduler>();
            services.AddSingleton<IPasswordHasher, BCryptPasswordHasher>();
            services.AddSingleton<ITokenService, JwtTokenService>();

            services.Configure<CallSettings>(configuration.GetSection(CallSettings.SectionName));
            services.AddHttpClient<ICloudflareTurnClient, CloudflareTurnClient>(client =>
            {
                client.Timeout = TimeSpan.FromSeconds(5);
            });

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

            var webPushSection = configuration.GetSection(WebPushSettings.SectionName);
            services.Configure<WebPushSettings>(webPushSection);
            services.AddHttpClient<PushServiceClient>(client =>
            {
                client.Timeout = TimeSpan.FromSeconds(15);
            });
            services.AddScoped<IPushTransportClient, LibNetPushTransportClient>();
            services.AddSingleton<WebPushService>();
            services.AddSingleton<IWebPushService>(sp => sp.GetRequiredService<WebPushService>());
            services.AddScoped<IWebPushDispatcher, WebPushDispatcher>();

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

        private static ServerVersion ResolveServerVersion(IConfiguration configuration, string connectionString)
        {
            var configuredVersion = configuration["DatabaseSettings:MySqlServerVersion"];
            if (!string.IsNullOrWhiteSpace(configuredVersion) && Version.TryParse(configuredVersion.Trim(), out var parsedVersion))
            {
                return new MySqlServerVersion(parsedVersion);
            }

            var envName = configuration["ASPNETCORE_ENVIRONMENT"]
                ?? configuration["DOTNET_ENVIRONMENT"]
                ?? Environment.GetEnvironmentVariable("ASPNETCORE_ENVIRONMENT")
                ?? Environment.GetEnvironmentVariable("DOTNET_ENVIRONMENT");

            if (string.Equals(envName, "Development", StringComparison.OrdinalIgnoreCase))
            {
                try
                {
                    var probeBuilder = new MySqlConnectionStringBuilder(connectionString)
                    {
                        ConnectionTimeout = 2
                    };

                    return ServerVersion.AutoDetect(probeBuilder.ConnectionString);
                }
                catch (Exception ex)
                {
                    Trace.TraceWarning(
                        $"MySQL ServerVersion.AutoDetect failed ({ex.Message}); falling back to MySQL 8.0.36.");
                }
            }

            return new MySqlServerVersion(new Version(8, 0, 36));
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
