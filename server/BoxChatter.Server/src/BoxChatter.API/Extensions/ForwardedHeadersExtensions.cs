using System.Net;
using BoxChatter.Application.Models.Settings;
using Microsoft.AspNetCore.HttpOverrides;
using ProxyNetwork = Microsoft.AspNetCore.HttpOverrides.IPNetwork;

namespace BoxChatter.API.Extensions
{
    /// <summary>
    /// Dependency injection extensions for configuring reverse proxy forwarded headers.
    /// </summary>
    public static class ForwardedHeadersExtensions
    {
        /// <summary>
        /// Configures <see cref="ForwardedHeadersOptions"/> so rate limiting and scheme detection
        /// read the real client IP and protocol when running behind a trusted reverse proxy.
        /// </summary>
        /// <param name="services">The service collection to configure.</param>
        /// <param name="configuration">The application configuration.</param>
        /// <returns>The updated <see cref="IServiceCollection"/> instance.</returns>
        public static IServiceCollection AddForwardedHeadersConfiguration(
            this IServiceCollection services,
            IConfiguration configuration)
        {
            var section = configuration.GetSection(ForwardedHeadersSettings.SectionName);
            services.Configure<ForwardedHeadersSettings>(section);

            var settings = section.Get<ForwardedHeadersSettings>() ?? new ForwardedHeadersSettings();

            services.Configure<ForwardedHeadersOptions>(options =>
            {
                options.ForwardedHeaders = ForwardedHeaders.XForwardedFor | ForwardedHeaders.XForwardedProto;
                options.ForwardLimit = settings.ForwardLimit > 0 ? settings.ForwardLimit : 1;

                if (settings.TrustAllProxies)
                {
                    options.KnownNetworks.Clear();
                    options.KnownProxies.Clear();
                    return;
                }

                foreach (var proxyIp in settings.KnownProxies)
                {
                    if (IPAddress.TryParse(proxyIp, out var address))
                    {
                        options.KnownProxies.Add(address);
                    }
                }

                foreach (var cidr in settings.KnownNetworks)
                {
                    var parts = cidr.Split('/', StringSplitOptions.RemoveEmptyEntries);
                    if (parts.Length == 2 &&
                        IPAddress.TryParse(parts[0], out var prefix) &&
                        int.TryParse(parts[1], out var prefixLength))
                    {
                        options.KnownNetworks.Add(new ProxyNetwork(prefix, prefixLength));
                    }
                }
            });

            return services;
        }

        /// <summary>
        /// Enables <c>UseForwardedHeaders</c> when <see cref="ForwardedHeadersSettings.Enabled"/> is <c>true</c>.
        /// </summary>
        /// <param name="app">The web application pipeline builder.</param>
        /// <param name="configuration">The application configuration.</param>
        /// <returns>The updated <see cref="IApplicationBuilder"/> instance.</returns>
        public static IApplicationBuilder UseConfiguredForwardedHeaders(
            this IApplicationBuilder app,
            IConfiguration configuration)
        {
            var settings = configuration
                .GetSection(ForwardedHeadersSettings.SectionName)
                .Get<ForwardedHeadersSettings>();

            if (settings?.Enabled == true)
            {
                app.UseForwardedHeaders();
            }

            return app;
        }
    }
}
