namespace RUAZ.Application.Contracts
{
    public class CreateOrderItemRequest
    {
        public Guid ProductId { get; set; }
        public Guid ProductSizeId { get; set; }
        public int Quantity { get; set; }
    }
}
