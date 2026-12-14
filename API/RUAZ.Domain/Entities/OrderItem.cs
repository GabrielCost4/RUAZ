using RUAZ.Domain.Base;

namespace RUAZ.Domain.Entities
{
    public class OrderItem : EntityBase
    {
        public Guid OrderId { get; private set; }
        public Guid ProductId { get; private set; }
        public string ProductTitle { get; private set; } = string.Empty;
        public int Quantity { get; private set; }
        public decimal UnitPrice { get; private set; }
        public decimal Subtotal { get; private set; }

        private OrderItem()
        {
        }

        public OrderItem(Guid orderId, Guid productId, string productTitle, int quantity, decimal unitPrice, DateTime createdAt)
        {
            if (productId == Guid.Empty)
            {
                throw new ArgumentException("Identificador do produto inválido.", nameof(productId));
            }

            if (quantity <= 0)
            {
                throw new ArgumentOutOfRangeException(nameof(quantity), "A quantidade do item deve ser maior que zero.");
            }

            if (unitPrice < 0)
            {
                throw new ArgumentOutOfRangeException(nameof(unitPrice), "O preço unitário não pode ser negativo.");
            }

            Id = Guid.NewGuid();
            OrderId = orderId;
            ProductId = productId;
            ProductTitle = productTitle;
            Quantity = quantity;
            UnitPrice = unitPrice;
            Subtotal = quantity * unitPrice;
            CreatedAt = createdAt;
        }
    }
}
