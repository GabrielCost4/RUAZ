using Microsoft.EntityFrameworkCore;
using RUAZ.Application.Interfaces;
using RUAZ.Domain.Entities;
using RUAZ.Domain.Enums;
using RUAZ.Infrastructure.Data;

namespace RUAZ.Infrastructure.Repositories
{
    public class OrderRepository(
        AppDbContext _context
    ) : IOrderRepository
    {
        public async Task AddAsync(Order order, CancellationToken cancellationToken = default)
        {
            await _context.Orders.AddAsync(order, cancellationToken);
            await _context.SaveChangesAsync(cancellationToken);
        }

        public async Task<Order?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default)
        {
            return await _context.Orders
                .AsNoTracking()
                .Include(o => o.Items)
                .FirstOrDefaultAsync(o => o.Id == id, cancellationToken);
        }

        public async Task<Order?> GetByIdForUpdateAsync(Guid id, CancellationToken cancellationToken = default)
        {
            var order = await _context.Orders
                .FromSqlInterpolated($"SELECT * FROM \"Orders\" WHERE \"Id\" = {id} FOR UPDATE")
                .FirstOrDefaultAsync(cancellationToken);

            if (order is not null)
            {
                await _context.Entry(order)
                    .Collection(o => o.Items)
                    .LoadAsync(cancellationToken);
            }

            return order;
        }

        public async Task<(IReadOnlyList<Order> Items, int TotalCount)> GetPagedByUserAsync(
            Guid userId,
            int page,
            int pageSize,
            StatusOrder? status,
            CancellationToken cancellationToken = default)
        {
            var query = _context.Orders
                .AsNoTracking()
                .Include(o => o.Items)
                .Where(o => o.UserId == userId);

            if (status.HasValue)
            {
                query = query.Where(o => o.Status == status.Value);
            }

            var totalCount = await query.CountAsync(cancellationToken);

            var items = await query
                .OrderByDescending(o => o.CreatedAt)
                .Skip((page - 1) * pageSize)
                .Take(pageSize)
                .ToListAsync(cancellationToken);

            return (items, totalCount);
        }

        public async Task UpdateAsync(Order order, CancellationToken cancellationToken = default)
        {
            _context.Orders.Update(order);
            await _context.SaveChangesAsync(cancellationToken);
        }
    }
}
