using BoxChatter.API.Extensions;
using BoxChatter.API.Middleware;
using BoxChatter.Application.Extensions;
using BoxChatter.Infrastructure.Extensions;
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

            builder.Services.AddApplicationServices();
            builder.Services.AddInfrastructureServices(builder.Configuration);
            builder.Services.AddForwardedHeadersConfiguration(builder.Configuration);
            builder.Services.AddCorsPolicy(builder.Configuration);
            builder.Services.AddJwtAuthentication(builder.Configuration);
            builder.Services.AddRateLimitingPolicies();
            builder.Services.AddControllers();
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

            app.UseCors(CorsExtensions.DefaultCorsPolicyName);
            app.UseRateLimiter();
            app.UseAuthentication();
            app.UseAuthorization();
            app.MapControllers();

            app.Run();
        }
    }
}
