using BoxChatter.API.BackgroundServices;
using BoxChatter.API.Extensions;
using BoxChatter.API.Hubs;
using BoxChatter.API.Middleware;
using BoxChatter.API.Services;
using BoxChatter.Application.Extensions;
using BoxChatter.Application.Interfaces;
using BoxChatter.Infrastructure.Extensions;
using Microsoft.AspNetCore.ResponseCompression;
using Serilog;

namespace BoxChatter.API
{
    /// <summary>
    /// Application entry point for configuring services and the HTTP request pipeline.
    /// </summary>
    public class Program
    {
        /// <summary>
        /// Boots and runs the BoxChatter ASP.NET Core web application.
        /// </summary>
        /// <param name="args">Command-line arguments.</param>
        public static void Main(string[] args)
        {
            var builder = WebApplication.CreateBuilder(args);

            builder.ConfigureSerilog();

            var webRootPath = builder.Environment.WebRootPath
                ?? Path.Combine(builder.Environment.ContentRootPath, "wwwroot");
            var localUploadsRoot = Path.Combine(webRootPath, "uploads");
            Directory.CreateDirectory(localUploadsRoot);

            builder.Services.AddResponseCompression(options =>
            {
                options.EnableForHttps = true;
                options.Providers.Add<BrotliCompressionProvider>();
                options.Providers.Add<GzipCompressionProvider>();
                options.MimeTypes = ResponseCompressionDefaults.MimeTypes.Concat(
                    new[] { "application/json", "application/problem+json" });
            });
            builder.Services.AddApplicationServices();
            builder.Services.AddInfrastructureServices(builder.Configuration, localUploadsRoot);
            builder.Services.AddForwardedHeadersConfiguration(builder.Configuration);
            builder.Services.AddCorsPolicy(builder.Configuration);
            builder.Services.AddJwtAuthentication(builder.Configuration);
            builder.Services.AddRateLimitingPolicies();
            builder.Services.AddHostedService<RefreshTokenCleanupService>();
            builder.Services.AddHostedService<RssSyncBackgroundService>();
            builder.Services.AddHostedService<WebPushBackgroundService>();
            builder.Services.AddSignalR()
                .AddJsonProtocol(options =>
                {
                    options.PayloadSerializerOptions.Converters.Add(new UtcDateTimeJsonConverter());
                });
            builder.Services.AddScoped<IChatNotifier, SignalRChatNotifier>();
            builder.Services.AddScoped<ICallNotifier, SignalRCallNotifier>();
            builder.Services.AddScoped<INotificationNotifier, SignalRNotificationNotifier>();
            builder.Services.AddControllers()
                .AddJsonOptions(options =>
                {
                    options.JsonSerializerOptions.Converters.Add(new UtcDateTimeJsonConverter());
                });
            builder.Services.AddSwaggerDocumentation();

            var app = builder.Build();

            app.UseConfiguredForwardedHeaders(builder.Configuration);
            app.UseMiddleware<GlobalExceptionMiddleware>();
            app.UseSerilogRequestLogging();
            app.UseSwaggerDocumentation();

            if (!app.Environment.IsDevelopment())
            {
                app.UseHttpsRedirection();
            }

            app.UseResponseCompression();
            app.UseCors(CorsExtensions.DefaultCorsPolicyName);
            app.UseStaticFiles(new StaticFileOptions
            {
                OnPrepareResponse = ctx =>
                {
                    if (ctx.Context.Request.Path.StartsWithSegments("/uploads"))
                    {
                        ctx.Context.Response.Headers.CacheControl = "public, max-age=604800";
                    }
                }
            });
            app.UseRateLimiter();
            app.UseAuthentication();
            app.UseAuthorization();
            app.MapControllers();
            app.MapHub<ChatterHub>("/hubs/chatter");

            app.Run();
        }
    }
}
