using RUAZ.API.ExceptionHandling;
using RUAZ.API.Filters;

namespace RUAZ.API.Extensions
{
    public static class ApiExtensions
    {
        public static IServiceCollection AddApiPresentation(this IServiceCollection services)
        {
            services.AddOpenApi();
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
