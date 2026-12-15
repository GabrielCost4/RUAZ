using System.Security.Claims;
using System.Text;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.IdentityModel.Tokens;
using RUAZ.API.Authorization;
using RUAZ.Domain.Enums;

namespace RUAZ.API.Extensions
{
    public static class AuthExtensions
    {
        public static IServiceCollection AddApiAuthentication(
            this IServiceCollection services,
            IConfiguration configuration)
        {
            var jwtKey = configuration["Jwt:Key"]
                ?? throw new InvalidOperationException("Jwt:Key não configurada.");

            services
                .AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
                .AddJwtBearer(options =>
                {
                    options.TokenValidationParameters = new TokenValidationParameters
                    {
                        ValidateIssuer = true,
                        ValidateAudience = true,
                        ValidateLifetime = true,
                        ValidateIssuerSigningKey = true,
                        ValidIssuer = configuration["Jwt:Issuer"],
                        ValidAudience = configuration["Jwt:Audience"],
                        IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwtKey)),
                        RoleClaimType = ClaimTypes.Role
                    };
                });

            return services;
        }

        public static IServiceCollection AddApiAuthorization(this IServiceCollection services)
        {
            services.AddAuthorizationBuilder()
                .AddPolicy(AuthPolicies.User, policy => policy.RequireRole(
                    nameof(TypeActivity.User), nameof(TypeActivity.Store), nameof(TypeActivity.Admin)))
                .AddPolicy(AuthPolicies.Store, policy => policy.RequireRole(
                    nameof(TypeActivity.Store), nameof(TypeActivity.Admin)))
                .AddPolicy(AuthPolicies.Admin, policy => policy.RequireRole(
                    nameof(TypeActivity.Admin)));

            return services;
        }
    }
}
