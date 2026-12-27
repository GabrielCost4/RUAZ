using Microsoft.Extensions.Diagnostics.HealthChecks;
using RUAZ.Infrastructure.Data;

namespace RUAZ.API.HealthChecks
{
    public sealed class PostgresHealthCheck(AppDbContext dbContext) : IHealthCheck
    {
        public async Task<HealthCheckResult> CheckHealthAsync(
            HealthCheckContext context,
            CancellationToken cancellationToken = default)
        {
            try
            {
                var canConnect = await dbContext.Database.CanConnectAsync(cancellationToken);
                return canConnect
                    ? HealthCheckResult.Healthy("PostgreSQL acessível.")
                    : HealthCheckResult.Unhealthy("Não foi possível conectar ao PostgreSQL.");
            }
            catch (Exception ex)
            {
                return HealthCheckResult.Unhealthy("Erro ao verificar conexão com PostgreSQL.", ex);
            }
        }
    }
}
