using RUAZ.Domain.Entities;
using RUAZ.Domain.Enums;

namespace RUAZ.Application.Interfaces
{
    public interface IProductReportRepository
    {
        Task<ProductReport?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default);
        Task<bool> HasPendingReportAsync(Guid productId, Guid reporterUserId, CancellationToken cancellationToken = default);
        Task<IReadOnlyList<ProductReport>> GetPendingByProductIdAsync(Guid productId, CancellationToken cancellationToken = default);
        Task<(IReadOnlyList<ProductReport> Items, int TotalCount)> GetPagedAsync(
            int page,
            int pageSize,
            StatusProductReport? status,
            CancellationToken cancellationToken = default);
        Task AddAsync(ProductReport report, CancellationToken cancellationToken = default);
        Task UpdateAsync(ProductReport report, CancellationToken cancellationToken = default);
        Task UpdateRangeAsync(IEnumerable<ProductReport> reports, CancellationToken cancellationToken = default);
    }
}
