using RUAZ.Domain.Base;

namespace RUAZ.Domain.Entities
{
    public class ProductSize : EntityBase
    {
        public Guid ProductId { get; private set; }
        public string Size { get; private set; } = string.Empty;
        public int Stock { get; private set; }

        private ProductSize()
        {
        }

        public ProductSize(Guid productId, string size, int stock, DateTime createdAt)
        {
            if (productId == Guid.Empty)
            {
                throw new ArgumentException("Identificador do produto inválido.", nameof(productId));
            }

            if (string.IsNullOrWhiteSpace(size))
            {
                throw new ArgumentException("O tamanho do produto é obrigatório.", nameof(size));
            }

            Id = Guid.NewGuid();
            ProductId = productId;
            Size = size.Trim();
            SetStock(stock);
            CreatedAt = createdAt;
        }

        public void SetStock(int stock)
        {
            if (stock < 0)
            {
                throw new ArgumentOutOfRangeException(nameof(stock), "O estoque do tamanho não pode ser negativo.");
            }

            Stock = stock;
        }
    }
}
