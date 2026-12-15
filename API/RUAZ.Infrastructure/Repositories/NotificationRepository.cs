using Microsoft.EntityFrameworkCore;
using RUAZ.Application.Interfaces;
using RUAZ.Domain.Entities;
using RUAZ.Infrastructure.Data;

namespace RUAZ.Infrastructure.Repositories
{
    public class NotificationRepository(
        AppDbContext _context
    ) : INotificationRepository
    {
        public async Task AddRangeAsync(
            IEnumerable<Notification> notifications,
            CancellationToken cancellationToken = default)
        {
            await _context.Notifications.AddRangeAsync(notifications, cancellationToken);
            await _context.SaveChangesAsync(cancellationToken);
        }

        public async Task<bool> ExistsForOrderAndRecipientAsync(
            Guid orderId,
            Guid recipientUserId,
            CancellationToken cancellationToken = default)
        {
            return await _context.Notifications
                .AsNoTracking()
                .AnyAsync(
                    n => n.OrderId == orderId && n.RecipientUserId == recipientUserId,
                    cancellationToken);
        }

        public async Task<Notification?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default)
        {
            return await _context.Notifications
                .FirstOrDefaultAsync(n => n.Id == id, cancellationToken);
        }

        public async Task<(IReadOnlyList<Notification> Items, int TotalCount)> GetPagedByUserAsync(
            Guid recipientUserId,
            int page,
            int pageSize,
            bool onlyUnread,
            CancellationToken cancellationToken = default)
        {
            var query = _context.Notifications
                .AsNoTracking()
                .Where(n => n.RecipientUserId == recipientUserId);

            if (onlyUnread)
            {
                query = query.Where(n => !n.IsRead);
            }

            var totalCount = await query.CountAsync(cancellationToken);

            var items = await query
                .OrderByDescending(n => n.CreatedAt)
                .Skip((page - 1) * pageSize)
                .Take(pageSize)
                .ToListAsync(cancellationToken);

            return (items, totalCount);
        }

        public async Task UpdateAsync(Notification notification, CancellationToken cancellationToken = default)
        {
            _context.Notifications.Update(notification);
            await _context.SaveChangesAsync(cancellationToken);
        }

        public async Task MarkAllAsReadAsync(
            Guid recipientUserId,
            DateTime readAt,
            CancellationToken cancellationToken = default)
        {
            await _context.Notifications
                .Where(n => n.RecipientUserId == recipientUserId && !n.IsRead)
                .ExecuteUpdateAsync(setters => setters
                    .SetProperty(n => n.IsRead, true)
                    .SetProperty(n => n.ReadAt, readAt)
                    .SetProperty(n => n.UpdatedAt, readAt),
                    cancellationToken);
        }
    }
}
