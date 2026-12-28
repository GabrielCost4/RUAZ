using RUAZ.Domain.Enums;

namespace RUAZ.Application.Contracts
{
    public class CreateProductReportRequest
    {
        public ProductReportReason Reason { get; set; }
        public string? Details { get; set; }
    }
}
