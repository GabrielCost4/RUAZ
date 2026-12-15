using RUAZ.Application.Contracts;
using RUAZ.Application.ExceptionsAPI;
using RUAZ.Application.Interfaces;
using RUAZ.Domain.Entities;

namespace RUAZ.Application.Services
{
    public class NotificationService(
        INotificationRepository notificationRepository
    )
    {
        public async Task<PagedResult<NotificationResponse>> GetAllAsync(
            Guid recipientUserId,
            NotificationFilterRequest filter,
            CancellationToken cancellationToken = default)
        {
            var page = filter.Page < 1 ? 1 : filter.Page;
            var pageSize = filter.PageSize switch
            {
                < 1 => 10,
                > 100 => 100,
                _ => filter.PageSize
            };

            var (items, totalCount) = await notificationRepository.GetPagedByUserAsync(
                recipientUserId,
                page,
                pageSize,
                filter.OnlyUnread,
                cancellationToken);

            return new PagedResult<NotificationResponse>
            {
                Items = items.Select(ToResponse).ToList(),
                Page = page,
                PageSize = pageSize,
                TotalCount = totalCount
            };
        }

        public async Task MarkAsReadAsync(
            Guid id,
            Guid currentUserId,
            CancellationToken cancellationToken = default)
        {
            var notification = await notificationRepository.GetByIdAsync(id, cancellationToken)
                ?? throw new NotFoundException("Notificação não encontrada.");

            if (notification.RecipientUserId != currentUserId)
            {
                throw new ForbiddenException("Você não tem permissão para alterar esta notificação.");
            }

            if (notification.IsRead)
            {
                return;
            }

            notification.MarkAsRead(DateTime.UtcNow);
            await notificationRepository.UpdateAsync(notification, cancellationToken);
        }

        public async Task MarkAllAsReadAsync(
            Guid currentUserId,
            CancellationToken cancellationToken = default)
        {
            await notificationRepository.MarkAllAsReadAsync(currentUserId, DateTime.UtcNow, cancellationToken);
        }

        private static NotificationResponse ToResponse(Notification notification)
        {
            return new NotificationResponse
            {
                Id = notification.Id,
                RecipientUserId = notification.RecipientUserId,
                OrderId = notification.OrderId,
                Title = notification.Title,
                Message = notification.Message,
                IsRead = notification.IsRead,
                CreatedAt = notification.CreatedAt,
                ReadAt = notification.ReadAt
            };
        }
    }
}
