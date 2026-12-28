using RUAZ.Domain.Entities;
using RUAZ.Domain.Enums;

namespace RUAZ.Application.Interfaces
{
    public interface IProductRepository
    {
        Task<Product?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default);
        Task<Product?> GetByIdAsNoTrackingAsync(Guid id, CancellationToken cancellationToken = default);
        Task<(IReadOnlyList<Product> Items, int TotalCount)> GetPagedAsync(
            int page,
            int pageSize,
            ProductsCategory? category,
            StatusProduct? status,
            string? search = null,
            CancellationToken cancellationToken = default);
        Task AddAsync(Product product, CancellationToken cancellationToken = default);
        Task UpdateAsync(Product product, CancellationToken cancellationToken = default);
        Task DeleteAsync(Product product, CancellationToken cancellationToken = default);
        Task<IReadOnlyList<Product>> GetByIdsAsync(IEnumerable<Guid> ids, CancellationToken cancellationToken = default);
        Task<(IReadOnlyList<Product> Items, int TotalCount)> GetPagedByOwnerIdAsync(
            Guid ownerId,
            int page,
            int pageSize,
            CancellationToken cancellationToken = default);
        Task<bool> TryDecreaseStockAsync(Guid productId, int quantity, CancellationToken cancellationToken = default);
        Task IncreaseStockAsync(Guid productId, int quantity, CancellationToken cancellationToken = default);
    }
}
