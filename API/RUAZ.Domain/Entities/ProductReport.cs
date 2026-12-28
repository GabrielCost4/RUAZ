using RUAZ.Domain.Base;
using RUAZ.Domain.Enums;

namespace RUAZ.Domain.Entities
{
    public class ProductReport : EntityBase
    {
        public Guid ProductId { get; private set; }
        public string ProductTitleSnapshot { get; private set; } = string.Empty;
        public Guid ReporterUserId { get; private set; }
        public ProductReportReason Reason { get; private set; }
        public string Details { get; private set; } = string.Empty;
        public StatusProductReport Status { get; private set; }
        public Guid? ReviewedByAdminId { get; private set; }
        public DateTime? ReviewedAt { get; private set; }

        private ProductReport()
        {
        }

        public ProductReport(
            Guid productId,
            string productTitleSnapshot,
            Guid reporterUserId,
            ProductReportReason reason,
            string? details,
            DateTime createdAt)
        {
            if (productId == Guid.Empty)
            {
                throw new ArgumentException("Identificador do produto inválido.", nameof(productId));
            }

            if (reporterUserId == Guid.Empty)
            {
                throw new ArgumentException("Identificador do denunciante inválido.", nameof(reporterUserId));
            }

            if (string.IsNullOrWhiteSpace(productTitleSnapshot))
            {
                throw new ArgumentException("O título do produto denunciado é obrigatório.", nameof(productTitleSnapshot));
            }

            var normalizedDetails = details?.Trim() ?? string.Empty;
            if (normalizedDetails.Length > 500)
            {
                throw new ArgumentOutOfRangeException(nameof(details), "Os detalhes da denúncia devem ter no máximo 500 caracteres.");
            }

            Id = Guid.NewGuid();
            ProductId = productId;
            ProductTitleSnapshot = productTitleSnapshot.Trim();
            ReporterUserId = reporterUserId;
            Reason = reason;
            Details = normalizedDetails;
            Status = StatusProductReport.Pending;
            CreatedAt = createdAt;
        }

        public void MarkAsResolved(Guid adminId, DateTime reviewedAt)
        {
            if (adminId == Guid.Empty)
            {
                throw new ArgumentException("Identificador do administrador inválido.", nameof(adminId));
            }

            if (Status != StatusProductReport.Pending)
            {
                throw new InvalidOperationException("Esta denúncia já foi analisada.");
            }

            Status = StatusProductReport.Resolved;
            ReviewedByAdminId = adminId;
            ReviewedAt = reviewedAt;
            UpdatedAt = reviewedAt;
        }

        public void Dismiss(Guid adminId, DateTime reviewedAt)
        {
            if (adminId == Guid.Empty)
            {
                throw new ArgumentException("Identificador do administrador inválido.", nameof(adminId));
            }

            if (Status != StatusProductReport.Pending)
            {
                throw new InvalidOperationException("Esta denúncia já foi analisada.");
            }

            Status = StatusProductReport.Dismissed;
            ReviewedByAdminId = adminId;
            ReviewedAt = reviewedAt;
            UpdatedAt = reviewedAt;
        }
    }
}
