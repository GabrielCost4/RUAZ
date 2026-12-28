using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using RUAZ.Application.Interfaces;
using RUAZ.Infrastructure.BackgroundServices;
using RUAZ.Infrastructure.Data;
using RUAZ.Infrastructure.Repositories;
using RUAZ.Infrastructure.Security;

namespace RUAZ.Infrastructure
{
    public static class DependencyInjection
    {
        public static IServiceCollection AddInfrastructure(
            this IServiceCollection services,
            IConfiguration configuration)
        {
            services.AddDbContext<AppDbContext>(options =>
                options.UseNpgsql(
                    configuration.GetConnectionString("DefaultConnection")
                )
            );

            services.AddScoped<IUserRepository, UserRepository>();
            services.AddScoped<IProductRepository, ProductRepository>();
            services.AddScoped<IProductReportRepository, ProductReportRepository>();
            services.AddScoped<IOrderRepository, OrderRepository>();
            services.AddScoped<IOrderDispatchRepository, OrderDispatchRepository>();
            services.AddScoped<INotificationRepository, NotificationRepository>();
            services.AddScoped<IUnitOfWork, EfUnitOfWork>();
            services.AddScoped<IPasswordHasher, PasswordHasher>();
            services.AddScoped<IJWTService, JWTService>();

            services.AddSingleton<IOrderDispatchSignal, OrderDispatchSignal>();
            services.AddHostedService<OrderDispatchWorker>();

            return services;
        }
    }
}
