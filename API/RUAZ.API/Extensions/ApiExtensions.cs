using RUAZ.API.ExceptionHandling;
using RUAZ.API.Filters;

namespace RUAZ.API.Extensions
{
    public static class ApiExtensions
    {
        public static IServiceCollection AddApiPresentation(this IServiceCollection services, IConfiguration configuration)
        {
            var allowedOrigins = configuration.GetSection("Cors:AllowedOrigins").Get<string[]>() ?? [];

            services.AddOpenApi();
            services.AddCors(options =>
            {
                options.AddPolicy("RuazWebDev", policy =>
                {
                    policy.WithOrigins(allowedOrigins)
                        .AllowAnyHeader()
                        .AllowAnyMethod();
                });
            });
            services.AddControllers(options =>
            {
                options.Filters.Add<ValidationActionFilter>();
            });
            services.AddProblemDetails();
            services.AddExceptionHandler<GlobalExceptionHandler>();

            return services;
        }
    }
}
