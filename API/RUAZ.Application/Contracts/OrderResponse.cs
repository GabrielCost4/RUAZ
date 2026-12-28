using RUAZ.Domain.Enums;

namespace RUAZ.Application.Contracts
{
    public class OrderResponse
    {
        public Guid Id { get; set; }
        public Guid UserId { get; set; }
        public StatusOrder Status { get; set; }
        public decimal TotalAmount { get; set; }
        public DateTime CreatedAt { get; set; }
        public DateTime? UpdatedAt { get; set; }
        public DateTime? CancelledAt { get; set; }
        public ShippingAddressResponse? ShippingAddress { get; set; }
        public List<OrderItemResponse> Items { get; set; } = [];
    }
}
