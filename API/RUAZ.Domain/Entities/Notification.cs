using RUAZ.Domain.Base;

namespace RUAZ.Domain.Entities
{
    public class Notification : EntityBase
    {
        public Guid RecipientUserId { get; private set; }
        public Guid OrderId { get; private set; }
        public string Title { get; private set; } = string.Empty;
        public string Message { get; private set; } = string.Empty;
        public bool IsRead { get; private set; }
        public DateTime? ReadAt { get; private set; }

        private Notification()
        {
        }

        public Notification(
            Guid recipientUserId,
            Guid orderId,
            string title,
            string message,
            DateTime createdAt)
        {
            if (recipientUserId == Guid.Empty)
            {
                throw new ArgumentException("Destinatário da notificação inválido.", nameof(recipientUserId));
            }

            if (orderId == Guid.Empty)
            {
                throw new ArgumentException("Identificador do pedido inválido.", nameof(orderId));
            }

            if (string.IsNullOrWhiteSpace(title))
            {
                throw new ArgumentException("O título da notificação é obrigatório.", nameof(title));
            }

            if (string.IsNullOrWhiteSpace(message))
            {
                throw new ArgumentException("A mensagem da notificação é obrigatória.", nameof(message));
            }

            Id = Guid.NewGuid();
            RecipientUserId = recipientUserId;
            OrderId = orderId;
            Title = title.Trim();
            Message = message.Trim();
            IsRead = false;
            CreatedAt = createdAt;
        }

        public void MarkAsRead(DateTime readAt)
        {
            if (IsRead)
            {
                return;
            }

            IsRead = true;
            ReadAt = readAt;
            UpdatedAt = readAt;
        }
    }
}
