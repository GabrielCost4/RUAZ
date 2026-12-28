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
        public async Task<Product?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default)
        {
            return await _context.Products
                .Include(p => p.Sizes)
                .FirstOrDefaultAsync(p => p.Id == id, cancellationToken);
        }

        public async Task<Product?> GetByIdAsNoTrackingAsync(Guid id, CancellationToken cancellationToken = default)
        {
            return await _context.Products
                .AsNoTracking()
                .Include(p => p.Sizes)
                .FirstOrDefaultAsync(p => p.Id == id, cancellationToken);
        }

        public async Task<(IReadOnlyList<Product> Items, int TotalCount)> GetPagedAsync(
            int page,
            int pageSize,
            ProductsCategory? category,
            StatusProduct? status,
            string? search = null,
            CancellationToken cancellationToken = default)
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

            var totalCount = await query.CountAsync(cancellationToken);

            var items = await query
                .Include(p => p.Sizes)
                .OrderByDescending(p => p.CreatedAt)
                .Skip((page - 1) * pageSize)
                .Take(pageSize)
                .ToListAsync(cancellationToken);

            return (items, totalCount);
        }

        public async Task AddAsync(Product product, CancellationToken cancellationToken = default)
        {
            await _context.Products.AddAsync(product, cancellationToken);
            await _context.SaveChangesAsync(cancellationToken);
        }

        public async Task UpdateAsync(Product product, CancellationToken cancellationToken = default)
        {
            _context.Products.Update(product);
            await _context.SaveChangesAsync(cancellationToken);
        }

        public async Task DeleteAsync(Product product, CancellationToken cancellationToken = default)
        {
            _context.Products.Remove(product);
            await _context.SaveChangesAsync(cancellationToken);
        }

        public async Task<IReadOnlyList<Product>> GetByIdsAsync(
            IEnumerable<Guid> ids,
            CancellationToken cancellationToken = default)
        {
            var idList = ids.Distinct().ToList();

            return await _context.Products
                .AsNoTracking()
                .Include(p => p.Sizes)
                .Where(p => idList.Contains(p.Id))
                .ToListAsync(cancellationToken);
        }

        public async Task<(IReadOnlyList<Product> Items, int TotalCount)> GetPagedByOwnerIdAsync(
            Guid ownerId,
            int page,
            int pageSize,
            CancellationToken cancellationToken = default)
        {
            var query = _context.Products
                .AsNoTracking()
                .Where(p => p.OwnerId == ownerId);

            var totalCount = await query.CountAsync(cancellationToken);

            var items = await query
                .Include(p => p.Sizes)
                .OrderByDescending(p => p.CreatedAt)
                .Skip((page - 1) * pageSize)
                .Take(pageSize)
                .ToListAsync(cancellationToken);

            return (items, totalCount);
        }

        public async Task<bool> TryDecreaseSizeStockAsync(
            Guid productId,
            Guid productSizeId,
            int quantity,
            CancellationToken cancellationToken = default)
        {
            var now = DateTime.UtcNow;
            var affectedRows = await _context.ProductSizes
                .Where(s => s.Id == productSizeId && s.ProductId == productId && s.Stock >= quantity)
                .ExecuteUpdateAsync(setters => setters
                    .SetProperty(s => s.Stock, s => s.Stock - quantity)
                    .SetProperty(s => s.UpdatedAt, now),
                    cancellationToken);

            if (affectedRows != 1)
            {
                return false;
            }

            var hasRemainingStock = await _context.ProductSizes
                .AsNoTracking()
                .AnyAsync(s => s.ProductId == productId && s.Stock > 0, cancellationToken);

            if (!hasRemainingStock)
            {
                await _context.Products
                    .Where(p => p.Id == productId && p.Status != StatusProduct.Exhausted)
                    .ExecuteUpdateAsync(setters => setters
                        .SetProperty(p => p.Status, StatusProduct.Exhausted)
                        .SetProperty(p => p.UpdatedAt, now),
                        cancellationToken);
            }

            return true;
        }

        public async Task IncreaseSizeStockAsync(
            Guid productId,
            Guid productSizeId,
            int quantity,
            CancellationToken cancellationToken = default)
        {
            var now = DateTime.UtcNow;
            await _context.ProductSizes
                .Where(s => s.Id == productSizeId && s.ProductId == productId)
                .ExecuteUpdateAsync(setters => setters
                    .SetProperty(s => s.Stock, s => s.Stock + quantity)
                    .SetProperty(s => s.UpdatedAt, now),
                    cancellationToken);

            await _context.Products
                .Where(p => p.Id == productId && p.Status != StatusProduct.Available)
                .ExecuteUpdateAsync(setters => setters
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
