using System.Diagnostics;
using RUAZ.Application.Interfaces;
using RUAZ.Application.Observability;
using RUAZ.Domain.Entities;
using RUAZ.Domain.Enums;

namespace RUAZ.Application.Services
{
    public class OrderDispatchProcessor(
        IOrderDispatchRepository orderDispatchRepository,
        IOrderRepository orderRepository,
        IProductRepository productRepository,
        INotificationRepository notificationRepository,
        IUnitOfWork unitOfWork,
        RuazMetrics? metrics = null
    )
    {
        private const int MaxAttempts = 5;

        public async Task<int> ProcessNextBatchAsync(
            int batchSize = 10,
            CancellationToken cancellationToken = default)
        {
            var startedAt = Stopwatch.GetTimestamp();
            var processedCount = 0;

            try
            {
                processedCount = await unitOfWork.ExecuteInTransactionAsync(async ct =>
                {
                    var now = DateTime.UtcNow;
                    var pendingItems = await orderDispatchRepository.DequeuePendingBatchAsync(batchSize, now, ct);

                    if (pendingItems.Count == 0)
                    {
                        return 0;
                    }

                    foreach (var dispatchItem in pendingItems)
                    {
                        await ProcessItemAsync(dispatchItem, ct);
                    }

                    return pendingItems.Count;
                }, cancellationToken);

                return processedCount;
            }
            finally
            {
                if (processedCount > 0)
                {
                    metrics?.RecordDispatchBatchDuration(
                        Stopwatch.GetElapsedTime(startedAt).TotalMilliseconds,
                        processedCount);
                }
            }
        }

        private async Task ProcessItemAsync(OrderDispatchItem dispatchItem, CancellationToken cancellationToken)
        {
            try
            {
                var order = await orderRepository.GetByIdAsync(dispatchItem.OrderId, cancellationToken);

                if (order is null || order.Status == StatusOrder.Cancelled)
                {
                    dispatchItem.MarkCompleted(DateTime.UtcNow);
                    await orderDispatchRepository.UpdateAsync(dispatchItem, cancellationToken);
                    metrics?.RecordDispatchItemProcessed("skipped");
                    return;
                }

                var productIds = order.Items.Select(i => i.ProductId).Distinct().ToList();
                var products = await productRepository.GetByIdsAsync(productIds, cancellationToken);
                var productsById = products.ToDictionary(p => p.Id);

                var itemsByOwner = order.Items
                    .Where(item => productsById.ContainsKey(item.ProductId))
                    .GroupBy(item => productsById[item.ProductId].OwnerId);

                var now = DateTime.UtcNow;
                var notificationsToAdd = new List<Notification>();

                foreach (var ownerGroup in itemsByOwner)
                {
                    var ownerId = ownerGroup.Key;
                    var alreadyExists = await notificationRepository.ExistsForOrderAndRecipientAsync(
                        order.Id,
                        ownerId,
                        cancellationToken);

                    if (alreadyExists)
                    {
                        continue;
                    }

                    var summary = string.Join(
                        ", ",
                        ownerGroup.Select(i => $"{i.ProductTitle} (x{i.Quantity})"));

                    var message = $"Novo pedido #{order.Id.ToString()[..8]} recebido com seus produtos: {summary}.";
                    notificationsToAdd.Add(new Notification(ownerId, order.Id, "Novo pedido recebido", message, now));
                }

                if (notificationsToAdd.Count > 0)
                {
                    await notificationRepository.AddRangeAsync(notificationsToAdd, cancellationToken);
                }

                dispatchItem.MarkCompleted(DateTime.UtcNow);
                await orderDispatchRepository.UpdateAsync(dispatchItem, cancellationToken);
                metrics?.RecordDispatchItemProcessed("completed");
            }
            catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
            {
                throw;
            }
            catch (Exception ex)
            {
                dispatchItem.RegisterFailure(ex.Message, DateTime.UtcNow, MaxAttempts);
                await orderDispatchRepository.UpdateAsync(dispatchItem, cancellationToken);
                metrics?.RecordDispatchItemProcessed("failed");
            }
        }
    }
}
