namespace RUAZ.Application.Contracts
{
    public class ProductSizeResponse
    {
        public Guid Id { get; set; }
        public string Size { get; set; } = string.Empty;
        public int Stock { get; set; }
    }
}
