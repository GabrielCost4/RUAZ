using RUAZ.Domain.Enums;

namespace RUAZ.Application.Contracts
{
    public class OrderFilterRequest
    {
        public int Page { get; set; } = 1;
        public int PageSize { get; set; } = 10;
        public StatusOrder? Status { get; set; }
    }
}
