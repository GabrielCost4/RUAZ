using RUAZ.Application.Contracts;
using RUAZ.Application.ExceptionsAPI;
using RUAZ.Application.Interfaces;
using RUAZ.Domain.Entities;
using RUAZ.Domain.Enums;

namespace RUAZ.Application.Services
{
    public class ProductReportService(
        IProductReportRepository productReportRepository,
        IProductRepository productRepository,
        IUnitOfWork unitOfWork
    )
    {
        public async Task<ProductReportResponse> CreateAsync(
            Guid productId,
            CreateProductReportRequest request,
            Guid reporterUserId,
            TypeActivity reporterRole,
            CancellationToken cancellationToken = default)
        {
            if (reporterRole == TypeActivity.Admin)
            {
                throw new ForbiddenException("Administradores devem excluir o produto diretamente em vez de denunciá-lo.");
            }

            var product = await productRepository.GetByIdAsNoTrackingAsync(productId, cancellationToken)
                ?? throw new NotFoundException("Produto não encontrado!");

            if (product.OwnerId == reporterUserId)
            {
                throw new BadRequestException("Você não pode denunciar seu próprio produto.");
            }

            var alreadyPending = await productReportRepository.HasPendingReportAsync(
                productId,
                reporterUserId,
                cancellationToken);

            if (alreadyPending)
            {
                throw new ConflictException("Você já possui uma denúncia pendente para este produto.");
            }

            var report = new ProductReport(
                product.Id,
                product.Title,
                reporterUserId,
                request.Reason,
                request.Details,
                DateTime.UtcNow);

            await productReportRepository.AddAsync(report, cancellationToken);
            return ToResponse(report);
        }

        public async Task<PagedResult<ProductReportResponse>> GetAllAsync(
            ProductReportFilterRequest filter,
            CancellationToken cancellationToken = default)
        {
            var page = filter.Page < 1 ? 1 : filter.Page;
            var pageSize = filter.PageSize switch
            {
                < 1 => 20,
                > 100 => 100,
                _ => filter.PageSize
            };

            var (items, totalCount) = await productReportRepository.GetPagedAsync(
                page,
                pageSize,
                filter.Status,
                cancellationToken);

            return new PagedResult<ProductReportResponse>
            {
                Items = items.Select(ToResponse).ToList(),
                Page = page,
                PageSize = pageSize,
                TotalCount = totalCount
            };
        }

        public async Task<ProductReportResponse> DismissAsync(
            Guid reportId,
            Guid adminId,
            CancellationToken cancellationToken = default)
        {
            var report = await productReportRepository.GetByIdAsync(reportId, cancellationToken)
                ?? throw new NotFoundException("Denúncia não encontrada!");

            if (report.Status != StatusProductReport.Pending)
            {
                throw new ConflictException("Esta denúncia já foi analisada.");
            }

            report.Dismiss(adminId, DateTime.UtcNow);
            await productReportRepository.UpdateAsync(report, cancellationToken);
            return ToResponse(report);
        }

        public async Task<ProductReportResponse> ResolveAndDeleteProductAsync(
            Guid reportId,
            Guid adminId,
            CancellationToken cancellationToken = default)
        {
            return await unitOfWork.ExecuteInTransactionAsync(async ct =>
            {
                var report = await productReportRepository.GetByIdAsync(reportId, ct)
                    ?? throw new NotFoundException("Denúncia não encontrada!");

                if (report.Status != StatusProductReport.Pending)
                {
                    throw new ConflictException("Esta denúncia já foi analisada.");
                }

                var now = DateTime.UtcNow;
                var pendingReports = await productReportRepository.GetPendingByProductIdAsync(report.ProductId, ct);

                if (pendingReports.Count == 0)
                {
                    report.MarkAsResolved(adminId, now);
                    await productReportRepository.UpdateAsync(report, ct);
                }
                else
                {
                    foreach (var item in pendingReports)
                    {
                        item.MarkAsResolved(adminId, now);
                    }

                    await productReportRepository.UpdateRangeAsync(pendingReports, ct);
                    report = pendingReports.FirstOrDefault(r => r.Id == reportId) ?? report;
                }

                var product = await productRepository.GetByIdAsync(report.ProductId, ct);
                if (product is not null)
                {
                    await productRepository.DeleteAsync(product, ct);
                }

                return ToResponse(report);
            }, cancellationToken);
        }

        private static ProductReportResponse ToResponse(ProductReport report)
        {
            return new ProductReportResponse
            {
                Id = report.Id,
                ProductId = report.ProductId,
                ProductTitle = report.ProductTitleSnapshot,
                ReporterUserId = report.ReporterUserId,
                Reason = report.Reason,
                Details = report.Details,
                Status = report.Status,
                CreatedAt = report.CreatedAt,
                ReviewedAt = report.ReviewedAt
            };
        }
    }
}
