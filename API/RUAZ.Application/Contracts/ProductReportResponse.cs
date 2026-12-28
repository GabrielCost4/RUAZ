using RUAZ.Domain.Enums;

namespace RUAZ.Application.Contracts
{
    public class ProductReportResponse
    {
        public Guid Id { get; set; }
        public Guid ProductId { get; set; }
        public string ProductTitle { get; set; } = string.Empty;
        public Guid ReporterUserId { get; set; }
        public ProductReportReason Reason { get; set; }
        public string Details { get; set; } = string.Empty;
        public StatusProductReport Status { get; set; }
        public DateTime CreatedAt { get; set; }
        public DateTime? ReviewedAt { get; set; }
    }
}
