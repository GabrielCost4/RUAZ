using Microsoft.EntityFrameworkCore;
using RUAZ.Application.Interfaces;
using RUAZ.Domain.Entities;
using RUAZ.Domain.Enums;
using RUAZ.Infrastructure.Data;

namespace RUAZ.Infrastructure.Repositories
{
    public class OrderDispatchRepository(
        AppDbContext _context
    ) : IOrderDispatchRepository
    {
        public async Task AddAsync(OrderDispatchItem item, CancellationToken cancellationToken = default)
        {
            await _context.OrderDispatchQueue.AddAsync(item, cancellationToken);
            await _context.SaveChangesAsync(cancellationToken);
        }

        public async Task<IReadOnlyList<OrderDispatchItem>> DequeuePendingBatchAsync(
            int batchSize,
            DateTime now,
            CancellationToken cancellationToken = default)
        {
            var pendingStatus = (int)StatusOrderDispatch.Pending;

            return await _context.OrderDispatchQueue
                .FromSqlInterpolated(
                    $"SELECT * FROM \"OrderDispatchQueue\" WHERE \"Status\" = {pendingStatus} AND \"NextAttemptAt\" <= {now} ORDER BY \"CreatedAt\" LIMIT {batchSize} FOR UPDATE SKIP LOCKED")
                .ToListAsync(cancellationToken);
        }

        public async Task UpdateAsync(OrderDispatchItem item, CancellationToken cancellationToken = default)
        {
            _context.OrderDispatchQueue.Update(item);
            await _context.SaveChangesAsync(cancellationToken);
        }
    }
}
