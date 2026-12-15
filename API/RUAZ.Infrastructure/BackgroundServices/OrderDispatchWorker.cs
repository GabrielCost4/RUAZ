using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using RUAZ.Application.Interfaces;
using RUAZ.Application.Services;

namespace RUAZ.Infrastructure.BackgroundServices
{
    public sealed class OrderDispatchWorker(
        IServiceScopeFactory scopeFactory,
        IOrderDispatchSignal signal,
        ILogger<OrderDispatchWorker> logger
    ) : BackgroundService
    {
        private const int BatchSize = 10;
        private static readonly TimeSpan FallbackInterval = TimeSpan.FromSeconds(30);
        private static readonly TimeSpan ErrorRetryDelay = TimeSpan.FromSeconds(5);

        protected override async Task ExecuteAsync(CancellationToken stoppingToken)
        {
            while (!stoppingToken.IsCancellationRequested)
            {
                try
                {
                    int processed;
                    do
                    {
                        using var scope = scopeFactory.CreateScope();
                        var processor = scope.ServiceProvider.GetRequiredService<OrderDispatchProcessor>();
                        processed = await processor.ProcessNextBatchAsync(BatchSize, stoppingToken);

                        if (processed > 0)
                        {
                            logger.LogInformation("OrderDispatchWorker processou {Count} pedido(s) da fila.", processed);
                        }
                    }
                    while (processed == BatchSize && !stoppingToken.IsCancellationRequested);

                    await signal.WaitAsync(FallbackInterval, stoppingToken);
                }
                catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
                {
                    break;
                }
                catch (Exception ex)
                {
                    logger.LogError(ex, "Erro inesperado ao processar a fila de pedidos.");
                    await Task.Delay(ErrorRetryDelay, stoppingToken);
                }
            }
        }
    }
}
