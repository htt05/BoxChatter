using System.Reflection;
using Microsoft.OpenApi.Models;

namespace BoxChatter.API.Extensions
{
    /// <summary>
    /// Extension methods for configuring Swagger / OpenAPI documentation.
    /// </summary>
    public static class SwaggerExtensions
    {
        /// <summary>
        /// Registers Swagger generator with JWT Bearer authentication support and XML documentation comments.
        /// </summary>
        /// <param name="services">The service collection to configure.</param>
        /// <returns>The updated <see cref="IServiceCollection"/> instance.</returns>
        public static IServiceCollection AddSwaggerDocumentation(this IServiceCollection services)
        {
            services.AddEndpointsApiExplorer();
            services.AddSwaggerGen(options =>
            {
                options.SwaggerDoc("v1", new OpenApiInfo
                {
                    Title = "BoxChatter API",
                    Version = "v1",
                    Description = "Backend REST API for BoxChatter social and real-time messaging platform."
                });

                var bearerScheme = new OpenApiSecurityScheme
                {
                    Name = "Authorization",
                    Description = "Enter JWT Bearer token in the format: Bearer {your_token}",
                    In = ParameterLocation.Header,
                    Type = SecuritySchemeType.Http,
                    Scheme = "bearer",
                    BearerFormat = "JWT",
                    Reference = new OpenApiReference
                    {
                        Type = ReferenceType.SecurityScheme,
                        Id = "Bearer"
                    }
                };

                options.AddSecurityDefinition("Bearer", bearerScheme);
                options.AddSecurityRequirement(new OpenApiSecurityRequirement
                {
                    {
                        bearerScheme,
                        Array.Empty<string>()
                    }
                });

                var apiXmlFile = $"{Assembly.GetExecutingAssembly().GetName().Name}.xml";
                var apiXmlPath = Path.Combine(AppContext.BaseDirectory, apiXmlFile);

                if (File.Exists(apiXmlPath))
                {
                    options.IncludeXmlComments(apiXmlPath);
                }
            });

            return services;
        }

        /// <summary>
        /// Enables Swagger and Swagger UI middleware in the Development environment.
        /// </summary>
        /// <param name="app">The configured web application.</param>
        /// <returns>The updated <see cref="WebApplication"/> instance.</returns>
        public static WebApplication UseSwaggerDocumentation(this WebApplication app)
        {
            if (app.Environment.IsDevelopment())
            {
                app.UseSwagger();
                app.UseSwaggerUI(options =>
                {
                    options.SwaggerEndpoint("/swagger/v1/swagger.json", "BoxChatter API v1");
                });
            }

            return app;
        }
    }
}
