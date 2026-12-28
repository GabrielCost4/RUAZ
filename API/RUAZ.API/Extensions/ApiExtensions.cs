using RUAZ.API.ExceptionHandling;
using RUAZ.API.Filters;
using RUAZ.Application.Interfaces;
using RUAZ.Infrastructure.ExternalServices;

namespace RUAZ.API.Extensions
{
    public static class ApiExtensions
    {
        private const string DefaultViaCepBaseUrl = "https://viacep.com.br/";

        public static IServiceCollection AddApiPresentation(this IServiceCollection services, IConfiguration configuration)
        {
            var allowedOrigins = configuration.GetSection("Cors:AllowedOrigins").Get<string[]>() ?? [];
            var viaCepBaseUrl = configuration["ViaCep:BaseUrl"];
            if (string.IsNullOrWhiteSpace(viaCepBaseUrl))
            {
                viaCepBaseUrl = DefaultViaCepBaseUrl;
            }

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
            services.AddMemoryCache();
            services.AddHttpClient<ICepLookupService, ViaCepService>(client =>
            {
                client.BaseAddress = new Uri(viaCepBaseUrl);
                client.Timeout = TimeSpan.FromSeconds(5);
            });

            return services;
        }
    }
}
