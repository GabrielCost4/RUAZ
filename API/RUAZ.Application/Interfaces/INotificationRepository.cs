using RUAZ.Domain.Entities;

namespace RUAZ.Application.Interfaces
{
    public interface INotificationRepository
    {
        Task AddRangeAsync(IEnumerable<Notification> notifications, CancellationToken cancellationToken = default);
        Task<bool> ExistsForOrderAndRecipientAsync(
            Guid orderId,
            Guid recipientUserId,
            CancellationToken cancellationToken = default);
        Task<Notification?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default);
        Task<(IReadOnlyList<Notification> Items, int TotalCount)> GetPagedByUserAsync(
            Guid recipientUserId,
            int page,
            int pageSize,
            bool onlyUnread,
            CancellationToken cancellationToken = default);
        Task UpdateAsync(Notification notification, CancellationToken cancellationToken = default);
        Task MarkAllAsReadAsync(Guid recipientUserId, DateTime readAt, CancellationToken cancellationToken = default);
    }
}
