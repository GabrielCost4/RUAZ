using RUAZ.Domain.Base;

namespace RUAZ.Domain.Entities
{
    public class OrderItem : EntityBase
    {
        public Guid OrderId { get; private set; }
        public Guid ProductId { get; private set; }
        public Guid? ProductSizeId { get; private set; }
        public string Size { get; private set; } = string.Empty;
        public string ProductTitle { get; private set; } = string.Empty;
        public int Quantity { get; private set; }
        public decimal UnitPrice { get; private set; }
        public decimal Subtotal { get; private set; }

        private OrderItem()
        {
        }

        public OrderItem(
            Guid orderId,
            Guid productId,
            Guid productSizeId,
            string size,
            string productTitle,
            int quantity,
            decimal unitPrice,
            DateTime createdAt)
        {
            if (productId == Guid.Empty)
            {
                throw new ArgumentException("Identificador do produto inválido.", nameof(productId));
            }

            if (productSizeId == Guid.Empty)
            {
                throw new ArgumentException("Identificador do tamanho inválido.", nameof(productSizeId));
            }

            if (string.IsNullOrWhiteSpace(size))
            {
                throw new ArgumentException("O tamanho do item é obrigatório.", nameof(size));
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
            ProductSizeId = productSizeId;
            Size = size.Trim();
            ProductTitle = productTitle;
            Quantity = quantity;
            UnitPrice = unitPrice;
            Subtotal = quantity * unitPrice;
            CreatedAt = createdAt;
        }
    }
}
