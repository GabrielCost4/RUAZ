using Microsoft.EntityFrameworkCore;
using RUAZ.Application.Interfaces;
using RUAZ.Domain.Entities;
using RUAZ.Domain.Enums;
using RUAZ.Infrastructure.Data;

namespace RUAZ.Infrastructure.Repositories
{
    public class ProductReportRepository(
        AppDbContext _context
    ) : IProductReportRepository
    {
        public async Task<ProductReport?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default)
        {
            return await _context.ProductReports
                .FirstOrDefaultAsync(r => r.Id == id, cancellationToken);
        }

        public async Task<bool> HasPendingReportAsync(
            Guid productId,
            Guid reporterUserId,
            CancellationToken cancellationToken = default)
        {
            return await _context.ProductReports
                .AsNoTracking()
                .AnyAsync(
                    r => r.ProductId == productId
                        && r.ReporterUserId == reporterUserId
                        && r.Status == StatusProductReport.Pending,
                    cancellationToken);
        }

        public async Task<IReadOnlyList<ProductReport>> GetPendingByProductIdAsync(
            Guid productId,
            CancellationToken cancellationToken = default)
        {
            return await _context.ProductReports
                .Where(r => r.ProductId == productId && r.Status == StatusProductReport.Pending)
                .ToListAsync(cancellationToken);
        }

        public async Task<(IReadOnlyList<ProductReport> Items, int TotalCount)> GetPagedAsync(
            int page,
            int pageSize,
            StatusProductReport? status,
            CancellationToken cancellationToken = default)
        {
            var query = _context.ProductReports.AsNoTracking().AsQueryable();

            if (status.HasValue)
            {
                query = query.Where(r => r.Status == status.Value);
            }

            var totalCount = await query.CountAsync(cancellationToken);

            var items = await query
                .OrderByDescending(r => r.CreatedAt)
                .Skip((page - 1) * pageSize)
                .Take(pageSize)
                .ToListAsync(cancellationToken);

            return (items, totalCount);
        }

        public async Task AddAsync(ProductReport report, CancellationToken cancellationToken = default)
        {
            await _context.ProductReports.AddAsync(report, cancellationToken);
            await _context.SaveChangesAsync(cancellationToken);
        }

        public async Task UpdateAsync(ProductReport report, CancellationToken cancellationToken = default)
        {
            _context.ProductReports.Update(report);
            await _context.SaveChangesAsync(cancellationToken);
        }

        public async Task UpdateRangeAsync(
            IEnumerable<ProductReport> reports,
            CancellationToken cancellationToken = default)
        {
            _context.ProductReports.UpdateRange(reports);
            await _context.SaveChangesAsync(cancellationToken);
        }
    }
}
