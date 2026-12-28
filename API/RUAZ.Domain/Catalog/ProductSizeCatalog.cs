using RUAZ.Domain.Enums;

namespace RUAZ.Domain.Catalog
{
    public static class ProductSizeCatalog
    {
        private static readonly Dictionary<ProductsCategory, IReadOnlyList<string>> AllowedByCategory = new()
        {
            [ProductsCategory.Camisetas] = ["PP", "P", "M", "G", "GG", "XG"],
            [ProductsCategory.Moletons] = ["PP", "P", "M", "G", "GG", "XG"],
            [ProductsCategory.Jaquetas] = ["PP", "P", "M", "G", "GG", "XG"],
            [ProductsCategory.Calcas] = ["P", "M", "G", "GG", "36", "38", "40", "42", "44", "46"],
            [ProductsCategory.Tenis] = ["36", "37", "38", "39", "40", "41", "42", "43", "44"],
            [ProductsCategory.Bones] = ["Único"],
            [ProductsCategory.Correntes] = ["Único"],
            [ProductsCategory.Acessorios] = ["Único"]
        };

        public static IReadOnlyList<string> GetAllowedSizes(ProductsCategory category)
        {
            return AllowedByCategory.TryGetValue(category, out var sizes) ? sizes : [];
        }

        public static string? NormalizeIfValid(ProductsCategory category, string? size)
        {
            if (string.IsNullOrWhiteSpace(size))
            {
                return null;
            }

            var trimmed = size.Trim();
            var allowed = GetAllowedSizes(category);

            foreach (var candidate in allowed)
            {
                if (string.Equals(candidate, trimmed, StringComparison.OrdinalIgnoreCase))
                {
                    return candidate;
                }

                if (candidate == "Único" && string.Equals(trimmed, "Unico", StringComparison.OrdinalIgnoreCase))
                {
                    return candidate;
                }
            }

            return null;
        }

        public static bool IsValidSize(ProductsCategory category, string? size)
        {
            return NormalizeIfValid(category, size) is not null;
        }
    }
}
