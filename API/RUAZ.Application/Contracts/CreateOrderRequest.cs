namespace RUAZ.Application.Contracts
{
    public class CreateOrderRequest
    {
        public List<CreateOrderItemRequest> Items { get; set; } = [];
    }
}
