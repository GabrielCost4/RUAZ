using RUAZ.Domain.Entities;
using RUAZ.Domain.Enums;

namespace RUAZ.Application.Interfaces
{
    public interface IOrderRepository
    {
        Task AddAsync(Order order, CancellationToken cancellationToken = default);
        Task<Order?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default);
        Task<Order?> GetByIdForUpdateAsync(Guid id, CancellationToken cancellationToken = default);
        Task<(IReadOnlyList<Order> Items, int TotalCount)> GetPagedByUserAsync(
            Guid userId,
            int page,
            int pageSize,
            StatusOrder? status,
            CancellationToken cancellationToken = default);
        Task UpdateAsync(Order order, CancellationToken cancellationToken = default);
    }
}
