using System.Reflection;
using BoxChatter.Application.Interfaces;
using BoxChatter.Application.Services;
using FluentValidation;
using Mapster;
using Microsoft.Extensions.DependencyInjection;

namespace BoxChatter.Application.Extensions
{
    /// <summary>
    /// Dependency injection extensions for registering Application layer services.
    /// </summary>
    public static class ApplicationServiceExtensions
    {
        /// <summary>
        /// Registers Application layer services, validators, and object mapping configuration.
        /// </summary>
        /// <param name="services">The service collection to configure.</param>
        /// <returns>The updated <see cref="IServiceCollection"/> instance.</returns>
        public static IServiceCollection AddApplicationServices(this IServiceCollection services)
        {
            var assembly = Assembly.GetExecutingAssembly();

            services.AddValidatorsFromAssembly(assembly);
            TypeAdapterConfig.GlobalSettings.Scan(assembly);

            services.AddScoped<IAuthService, AuthService>();
            services.AddScoped<IUserService, UserService>();
            services.AddScoped<IFriendService, FriendService>();
            services.AddScoped<IPostService, PostService>();
            services.AddScoped<ICommentService, CommentService>();
            services.AddScoped<IConversationService, ConversationService>();
            services.AddScoped<IMessageService, MessageService>();
            services.AddScoped<ICallService, CallService>();
            services.AddScoped<INotificationService, NotificationService>();
            services.AddScoped<IRssFeedSyncService, RssFeedSyncService>();

            return services;
        }
    }
}
