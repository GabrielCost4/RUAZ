using Microsoft.EntityFrameworkCore;
using RUAZ.Application.Interfaces;
using RUAZ.Domain.Entities;
using RUAZ.Domain.Enums;
using RUAZ.Infrastructure.Data;

namespace RUAZ.Infrastructure.Repositories
{
    public class ProductRepository(
        AppDbContext _context
    ) : IProductRepository
    {
        public async Task<Product?> GetByIdAsync(Guid id)
        {
            return await _context.Products
                .FirstOrDefaultAsync(p => p.Id == id);
        }

        public async Task<(IReadOnlyList<Product> Items, int TotalCount)> GetPagedAsync(
            int page,
            int pageSize,
            ProductsCategory? category,
            StatusProduct? status,
            string? search = null)
        {
            var query = _context.Products.AsNoTracking().AsQueryable();

            if (category.HasValue)
            {
                query = query.Where(p => p.Category == category.Value);
            }

            if (status.HasValue)
            {
                query = query.Where(p => p.Status == status.Value);
            }

            if (!string.IsNullOrWhiteSpace(search))
            {
                var pattern = $"%{EscapeLikePattern(search)}%";
                query = query.Where(p => EF.Functions.ILike(p.Title, pattern, "\\"));
            }

            var totalCount = await query.CountAsync();

            var items = await query
                .OrderByDescending(p => p.CreatedAt)
                .Skip((page - 1) * pageSize)
                .Take(pageSize)
                .ToListAsync();

            return (items, totalCount);
        }

        public async Task AddAsync(Product product)
        {
            await _context.Products.AddAsync(product);
            await _context.SaveChangesAsync();
        }

        public async Task UpdateAsync(Product product)
        {
            _context.Products.Update(product);
            await _context.SaveChangesAsync();
        }

        public async Task DeleteAsync(Product product)
        {
            _context.Products.Remove(product);
            await _context.SaveChangesAsync();
        }

        public async Task<IReadOnlyList<Product>> GetByIdsAsync(
            IEnumerable<Guid> ids,
            CancellationToken cancellationToken = default)
        {
            var idList = ids.Distinct().ToList();

            return await _context.Products
                .AsNoTracking()
                .Where(p => idList.Contains(p.Id))
                .ToListAsync(cancellationToken);
        }

        public async Task<bool> TryDecreaseStockAsync(
            Guid productId,
            int quantity,
            CancellationToken cancellationToken = default)
        {
            var now = DateTime.UtcNow;
            var affectedRows = await _context.Products
                .Where(p => p.Id == productId && p.Stock >= quantity)
                .ExecuteUpdateAsync(setters => setters
                    .SetProperty(p => p.Stock, p => p.Stock - quantity)
                    .SetProperty(
                        p => p.Status,
                        p => p.Stock - quantity == 0 ? StatusProduct.Exhausted : StatusProduct.Available)
                    .SetProperty(p => p.UpdatedAt, now),
                    cancellationToken);

            return affectedRows == 1;
        }

        public async Task IncreaseStockAsync(
            Guid productId,
            int quantity,
            CancellationToken cancellationToken = default)
        {
            var now = DateTime.UtcNow;
            await _context.Products
                .Where(p => p.Id == productId)
                .ExecuteUpdateAsync(setters => setters
                    .SetProperty(p => p.Stock, p => p.Stock + quantity)
                    .SetProperty(p => p.Status, StatusProduct.Available)
                    .SetProperty(p => p.UpdatedAt, now),
                    cancellationToken);
        }

        private static string EscapeLikePattern(string value)
        {
            return value
                .Replace("\\", "\\\\")
                .Replace("%", "\\%")
                .Replace("_", "\\_");
        }
    }
}
