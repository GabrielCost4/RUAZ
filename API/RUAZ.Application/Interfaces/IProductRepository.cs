using RUAZ.Domain.Entities;
using RUAZ.Domain.Enums;

namespace RUAZ.Application.Interfaces
{
    public interface IProductRepository
    {
        Task<Product?> GetByIdAsync(Guid id);
        Task<(IReadOnlyList<Product> Items, int TotalCount)> GetPagedAsync(
            int page,
            int pageSize,
            ProductsCategory? category,
            StatusProduct? status,
            string? search = null);
        Task AddAsync(Product product);
        Task UpdateAsync(Product product);
        Task DeleteAsync(Product product);
        Task<IReadOnlyList<Product>> GetByIdsAsync(IEnumerable<Guid> ids, CancellationToken cancellationToken = default);
        Task<bool> TryDecreaseStockAsync(Guid productId, int quantity, CancellationToken cancellationToken = default);
        Task IncreaseStockAsync(Guid productId, int quantity, CancellationToken cancellationToken = default);
    }
}
