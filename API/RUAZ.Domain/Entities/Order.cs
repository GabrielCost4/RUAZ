using RUAZ.Domain.Base;
using RUAZ.Domain.Enums;

namespace RUAZ.Domain.Entities
{
    public class Order : EntityBase
    {
        public Guid UserId { get; private set; }
        public StatusOrder Status { get; private set; }
        public decimal TotalAmount { get; private set; }
        public DateTime? CancelledAt { get; private set; }
        public ShippingAddress? ShippingAddress { get; private set; }
        public List<OrderItem> Items { get; private set; } = [];

        private Order()
        {
        }

        public Order(Guid userId, DateTime createdAt)
        {
            if (userId == Guid.Empty)
            {
                throw new ArgumentException("Identificador do usuário inválido.", nameof(userId));
            }

            Id = Guid.NewGuid();
            UserId = userId;
            Status = StatusOrder.Confirmed;
            CreatedAt = createdAt;
        }

        public void AddItem(
            Guid productId,
            Guid productSizeId,
            string size,
            string productTitle,
            int quantity,
            decimal unitPrice,
            DateTime createdAt)
        {
            var item = new OrderItem(Id, productId, productSizeId, size, productTitle, quantity, unitPrice, createdAt);
            Items.Add(item);
            TotalAmount += item.Subtotal;
        }

        public void SetShippingAddress(ShippingAddress address)
        {
            ShippingAddress = address ?? throw new ArgumentNullException(nameof(address));
        }

        public void Cancel(DateTime cancelledAt)
        {
            if (Status == StatusOrder.Cancelled)
            {
                throw new InvalidOperationException("Este pedido já foi cancelado.");
            }

            Status = StatusOrder.Cancelled;
            CancelledAt = cancelledAt;
            UpdatedAt = cancelledAt;
        }
    }
}
