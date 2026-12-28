using System.ComponentModel.DataAnnotations.Schema;
using RUAZ.Domain.Base;
using RUAZ.Domain.Catalog;
using RUAZ.Domain.Enums;

namespace RUAZ.Domain.Entities
{
    public class Product : EntityBase
    {
        public string Title { get; set; } = string.Empty;
        public string Description { get; set; } = string.Empty;
        public decimal Price { get; private set; }
        public string? ImageUrl { get; set; } = string.Empty;
        public Guid OwnerId { get; set; }
        public ProductsCategory Category { get; set; }
        public StatusProduct Status { get; private set; }
        public List<ProductSize> Sizes { get; private set; } = [];

        [NotMapped]
        public int Stock => Sizes.Sum(s => s.Stock);

        public void SetPrice(decimal price)
        {
            if (price < 0)
            {
                throw new ArgumentOutOfRangeException(nameof(price), "O preço do produto não pode ser negativo.");
            }

            Price = price;
        }

        public void ReplaceSizes(IEnumerable<(string Size, int Stock)> sizes, DateTime timestamp)
        {
            if (Id == Guid.Empty)
            {
                Id = Guid.NewGuid();
            }

            var incoming = sizes?.ToList()
                ?? throw new ArgumentException("Informe ao menos um tamanho para o produto.", nameof(sizes));

            if (incoming.Count == 0)
            {
                throw new ArgumentException("Informe ao menos um tamanho para o produto.", nameof(sizes));
            }

            var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            var existingBySize = Sizes.ToDictionary(s => s.Size, StringComparer.OrdinalIgnoreCase);
            var nextSizes = new List<ProductSize>(incoming.Count);

            foreach (var (rawSize, stock) in incoming)
            {
                var normalizedSize = ProductSizeCatalog.NormalizeIfValid(Category, rawSize)
                    ?? throw new ArgumentException($"Tamanho '{rawSize}' inválido para a categoria {Category}.", nameof(sizes));

                if (!seen.Add(normalizedSize))
                {
                    throw new ArgumentException($"O tamanho '{normalizedSize}' foi informado mais de uma vez.", nameof(sizes));
                }

                if (existingBySize.TryGetValue(normalizedSize, out var existing))
                {
                    existing.SetStock(stock);
                    existing.UpdatedAt = timestamp;
                    nextSizes.Add(existing);
                }
                else
                {
                    nextSizes.Add(new ProductSize(Id, normalizedSize, stock, timestamp));
                }
            }

            Sizes.Clear();
            Sizes.AddRange(nextSizes);
            SyncStatusFromSizes();
        }

        public void SyncStatusFromSizes()
        {
            Status = Sizes.Any(s => s.Stock > 0)
                ? StatusProduct.Available
                : StatusProduct.Exhausted;
        }
    }
}
