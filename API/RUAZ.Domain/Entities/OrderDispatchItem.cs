using RUAZ.Domain.Base;
using RUAZ.Domain.Enums;

namespace RUAZ.Domain.Entities
{
    public class OrderDispatchItem : EntityBase
    {
        private static readonly TimeSpan[] RetryDelays =
        [
            TimeSpan.FromSeconds(10),
            TimeSpan.FromSeconds(30),
            TimeSpan.FromMinutes(2),
            TimeSpan.FromMinutes(10),
            TimeSpan.FromMinutes(30)
        ];

        public Guid OrderId { get; private set; }
        public StatusOrderDispatch Status { get; private set; }
        public int Attempts { get; private set; }
        public DateTime NextAttemptAt { get; private set; }
        public DateTime? ProcessedAt { get; private set; }
        public string? LastError { get; private set; }

        private OrderDispatchItem()
        {
        }

        public OrderDispatchItem(Guid orderId, DateTime createdAt)
        {
            if (orderId == Guid.Empty)
            {
                throw new ArgumentException("Identificador do pedido inválido.", nameof(orderId));
            }

            Id = Guid.NewGuid();
            OrderId = orderId;
            Status = StatusOrderDispatch.Pending;
            Attempts = 0;
            NextAttemptAt = createdAt;
            CreatedAt = createdAt;
        }

        public void MarkCompleted(DateTime processedAt)
        {
            Status = StatusOrderDispatch.Completed;
            ProcessedAt = processedAt;
            UpdatedAt = processedAt;
            LastError = null;
        }

        public void RegisterFailure(string errorMessage, DateTime failedAt, int maxAttempts = 5)
        {
            Attempts++;
            LastError = errorMessage.Length > 1000 ? errorMessage[..1000] : errorMessage;
            UpdatedAt = failedAt;

            if (Attempts >= maxAttempts)
            {
                Status = StatusOrderDispatch.Failed;
                ProcessedAt = failedAt;
                return;
            }

            Status = StatusOrderDispatch.Pending;
            var delayIndex = Math.Min(Attempts - 1, RetryDelays.Length - 1);
            NextAttemptAt = failedAt.Add(RetryDelays[delayIndex]);
        }
    }
}
