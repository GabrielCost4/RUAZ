using RUAZ.Domain.Entities;

namespace RUAZ.Application.Interfaces
{
    public interface IOrderDispatchRepository
    {
        Task AddAsync(OrderDispatchItem item, CancellationToken cancellationToken = default);
        Task<IReadOnlyList<OrderDispatchItem>> DequeuePendingBatchAsync(
            int batchSize,
            DateTime now,
            CancellationToken cancellationToken = default);
        Task UpdateAsync(OrderDispatchItem item, CancellationToken cancellationToken = default);
    }
}
