using Serilog;
using Serilog.Events;

namespace BoxChatter.API.Extensions
{
    /// <summary>
    /// Extension methods for configuring Serilog structured logging.
    /// </summary>
    public static class LoggingExtensions
    {
        /// <summary>
        /// Configures Serilog logging levels and sinks based on the current hosting environment.
        /// </summary>
        /// <param name="builder">The web application builder.</param>
        /// <returns>The updated <see cref="WebApplicationBuilder"/> instance.</returns>
        public static WebApplicationBuilder ConfigureSerilog(this WebApplicationBuilder builder)
        {
            builder.Host.UseSerilog((context, services, loggerConfiguration) =>
            {
                var env = context.HostingEnvironment;
                var isDevOrTest = env.IsDevelopment() || env.IsEnvironment("Test");

                loggerConfiguration
                    .MinimumLevel.Is(isDevOrTest ? LogEventLevel.Information : LogEventLevel.Warning)
                    .MinimumLevel.Override("Microsoft.AspNetCore", LogEventLevel.Warning)
                    .MinimumLevel.Override("Microsoft.EntityFrameworkCore", LogEventLevel.Warning)
                    .ReadFrom.Services(services)
                    .Enrich.FromLogContext()
                    .WriteTo.Console()
                    .WriteTo.File(
                        path: "logs/boxchatter-.log",
                        rollingInterval: RollingInterval.Day,
                        retainedFileCountLimit: 7,
                        fileSizeLimitBytes: 5 * 1024 * 1024,
                        rollOnFileSizeLimit: true);
            });

            return builder;
        }
    }
}
