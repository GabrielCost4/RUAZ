using RUAZ.Domain.Enums;

namespace RUAZ.Application.Contracts
{
    public class ProductReportFilterRequest
    {
        public int Page { get; set; } = 1;
        public int PageSize { get; set; } = 20;
        public StatusProductReport? Status { get; set; }
    }
}
