using FluentValidation;
using Microsoft.Extensions.DependencyInjection;
using RUAZ.Application.Observability;
using RUAZ.Application.Services;
using RUAZ.Application.Validators;

namespace RUAZ.Application
{
    public static class DependencyInjection
    {
        public static IServiceCollection AddApplication(this IServiceCollection services)
        {
            services.AddSingleton<RuazMetrics>();

            services.AddScoped<AuthService>();
            services.AddScoped<RegisterService>();
            services.AddScoped<ProductService>();
            services.AddScoped<ProductReportService>();
            services.AddScoped<OrderService>();
            services.AddScoped<OrderDispatchProcessor>();
            services.AddScoped<NotificationService>();
            services.AddScoped<UserService>();

            services.AddValidatorsFromAssemblyContaining<RegisterRequestValidator>();

            return services;
        }
    }
}
