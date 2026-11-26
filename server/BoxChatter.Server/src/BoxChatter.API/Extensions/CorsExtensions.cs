using BoxChatter.Application.Models.Settings;

namespace BoxChatter.API.Extensions
{
    /// <summary>
    /// Extension methods for configuring Cross-Origin Resource Sharing (CORS).
    /// </summary>
    public static class CorsExtensions
    {
        /// <summary>
        /// The name of the default CORS policy applied to frontend clients.
        /// </summary>
        public const string DefaultCorsPolicyName = "BoxChatterCorsPolicy";

        /// <summary>
        /// Registers CORS settings and policy allowing configured frontend origins with credentials.
        /// </summary>
        /// <param name="services">The service collection to configure.</param>
        /// <param name="configuration">The application configuration.</param>
        /// <returns>The updated <see cref="IServiceCollection"/> instance.</returns>
        public static IServiceCollection AddCorsPolicy(this IServiceCollection services, IConfiguration configuration)
        {
            var corsSection = configuration.GetSection(CorsSettings.SectionName);
            services.Configure<CorsSettings>(corsSection);

            var corsSettings = corsSection.Get<CorsSettings>() ?? new CorsSettings();
            var allowedOrigins = corsSettings.AllowedOrigins.Length > 0
                ? corsSettings.AllowedOrigins
                : ["http://localhost:5173"];

            services.AddCors(options =>
            {
                options.AddPolicy(DefaultCorsPolicyName, policy =>
                {
                    policy
                        .WithOrigins(allowedOrigins)
                        .AllowAnyHeader()
                        .AllowAnyMethod()
                        .AllowCredentials();
                });
            });

            return services;
        }
    }
}
