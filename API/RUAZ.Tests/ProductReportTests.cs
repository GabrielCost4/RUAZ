using Moq;
using RUAZ.Application.Contracts;
using RUAZ.Application.ExceptionsAPI;
using RUAZ.Application.Interfaces;
using RUAZ.Application.Services;
using RUAZ.Domain.Entities;
using RUAZ.Domain.Enums;

namespace RUAZ.Tests
{
    public class ProductReportTests
    {
        private readonly Mock<IProductReportRepository> _reportRepository = new();
        private readonly Mock<IProductRepository> _productRepository = new();
        private readonly Mock<IUnitOfWork> _unitOfWork = new();
        private readonly ProductReportService _sut;

        public ProductReportTests()
        {
            _unitOfWork
                .Setup(u => u.ExecuteInTransactionAsync(
                    It.IsAny<Func<CancellationToken, Task<ProductReportResponse>>>(),
                    It.IsAny<CancellationToken>()))
                .Returns((Func<CancellationToken, Task<ProductReportResponse>> action, CancellationToken ct) => action(ct));

            _sut = new ProductReportService(
                _reportRepository.Object,
                _productRepository.Object,
                _unitOfWork.Object);
        }

        [Theory]
        [InlineData(TypeActivity.User)]
        [InlineData(TypeActivity.Store)]
        public async Task Create_ValidReportByUserOrStore_CreatesPendingReport(TypeActivity role)
        {
            var productId = Guid.NewGuid();
            var ownerId = Guid.NewGuid();
            var reporterId = Guid.NewGuid();
            ProductReport? saved = null;

            _productRepository
                .Setup(r => r.GetByIdAsNoTrackingAsync(productId, It.IsAny<CancellationToken>()))
                .ReturnsAsync(CreateProduct(productId, ownerId, "Moletom Heavy"));

            _reportRepository
                .Setup(r => r.HasPendingReportAsync(productId, reporterId, It.IsAny<CancellationToken>()))
                .ReturnsAsync(false);

            _reportRepository
                .Setup(r => r.AddAsync(It.IsAny<ProductReport>(), It.IsAny<CancellationToken>()))
                .Callback<ProductReport, CancellationToken>((report, _) => saved = report)
                .Returns(Task.CompletedTask);

            var result = await _sut.CreateAsync(
                productId,
                new CreateProductReportRequest
                {
                    Reason = ProductReportReason.Counterfeit,
                    Details = "  Foto suspeita  "
                },
                reporterId,
                role);

            Assert.NotNull(saved);
            Assert.Equal(StatusProductReport.Pending, saved.Status);
            Assert.Equal("Moletom Heavy", saved.ProductTitleSnapshot);
            Assert.Equal("Foto suspeita", saved.Details);
            Assert.Equal(StatusProductReport.Pending, result.Status);
            Assert.Equal(ProductReportReason.Counterfeit, result.Reason);
            _reportRepository.Verify(r => r.AddAsync(It.IsAny<ProductReport>(), It.IsAny<CancellationToken>()), Times.Once);
        }

        [Fact]
        public async Task Create_ByOwner_ThrowsBadRequestException()
        {
            var productId = Guid.NewGuid();
            var ownerId = Guid.NewGuid();

            _productRepository
                .Setup(r => r.GetByIdAsNoTrackingAsync(productId, It.IsAny<CancellationToken>()))
                .ReturnsAsync(CreateProduct(productId, ownerId, "Calça Cargo"));

            await Assert.ThrowsAsync<BadRequestException>(() =>
                _sut.CreateAsync(
                    productId,
                    new CreateProductReportRequest { Reason = ProductReportReason.Other },
                    ownerId,
                    TypeActivity.User));

            _reportRepository.Verify(r => r.AddAsync(It.IsAny<ProductReport>(), It.IsAny<CancellationToken>()), Times.Never);
        }

        [Fact]
        public async Task Create_ByAdmin_ThrowsForbiddenException()
        {
            await Assert.ThrowsAsync<ForbiddenException>(() =>
                _sut.CreateAsync(
                    Guid.NewGuid(),
                    new CreateProductReportRequest { Reason = ProductReportReason.Fraud },
                    Guid.NewGuid(),
                    TypeActivity.Admin));

            _productRepository.Verify(
                r => r.GetByIdAsNoTrackingAsync(It.IsAny<Guid>(), It.IsAny<CancellationToken>()),
                Times.Never);
        }

        [Fact]
        public async Task Create_DuplicatePendingReport_ThrowsConflictException()
        {
            var productId = Guid.NewGuid();
            var ownerId = Guid.NewGuid();
            var reporterId = Guid.NewGuid();

            _productRepository
                .Setup(r => r.GetByIdAsNoTrackingAsync(productId, It.IsAny<CancellationToken>()))
                .ReturnsAsync(CreateProduct(productId, ownerId, "Boné Street"));

            _reportRepository
                .Setup(r => r.HasPendingReportAsync(productId, reporterId, It.IsAny<CancellationToken>()))
                .ReturnsAsync(true);

            await Assert.ThrowsAsync<ConflictException>(() =>
                _sut.CreateAsync(
                    productId,
                    new CreateProductReportRequest { Reason = ProductReportReason.Fraud },
                    reporterId,
                    TypeActivity.User));

            _reportRepository.Verify(r => r.AddAsync(It.IsAny<ProductReport>(), It.IsAny<CancellationToken>()), Times.Never);
        }

        [Fact]
        public async Task Dismiss_PendingReport_MarksAsDismissed()
        {
            var adminId = Guid.NewGuid();
            var report = new ProductReport(
                Guid.NewGuid(),
                "Jaqueta",
                Guid.NewGuid(),
                ProductReportReason.WrongCategory,
                "Categoria errada",
                DateTime.UtcNow);

            _reportRepository
                .Setup(r => r.GetByIdAsync(report.Id, It.IsAny<CancellationToken>()))
                .ReturnsAsync(report);

            _reportRepository
                .Setup(r => r.UpdateAsync(report, It.IsAny<CancellationToken>()))
                .Returns(Task.CompletedTask);

            var result = await _sut.DismissAsync(report.Id, adminId);

            Assert.Equal(StatusProductReport.Dismissed, result.Status);
            Assert.NotNull(result.ReviewedAt);
            Assert.Equal(adminId, report.ReviewedByAdminId);
            _reportRepository.Verify(r => r.UpdateAsync(report, It.IsAny<CancellationToken>()), Times.Once);
        }

        [Fact]
        public async Task ResolveAndDeleteProduct_PendingReport_ResolvesAllPendingAndDeletesProduct()
        {
            var adminId = Guid.NewGuid();
            var productId = Guid.NewGuid();
            var product = CreateProduct(productId, Guid.NewGuid(), "Tênis Suspeito");
            var report1 = new ProductReport(productId, product.Title, Guid.NewGuid(), ProductReportReason.Fraud, null, DateTime.UtcNow);
            var report2 = new ProductReport(productId, product.Title, Guid.NewGuid(), ProductReportReason.Counterfeit, null, DateTime.UtcNow);

            _reportRepository
                .Setup(r => r.GetByIdAsync(report1.Id, It.IsAny<CancellationToken>()))
                .ReturnsAsync(report1);

            _reportRepository
                .Setup(r => r.GetPendingByProductIdAsync(productId, It.IsAny<CancellationToken>()))
                .ReturnsAsync([report1, report2]);

            _reportRepository
                .Setup(r => r.UpdateRangeAsync(It.IsAny<IEnumerable<ProductReport>>(), It.IsAny<CancellationToken>()))
                .Returns(Task.CompletedTask);

            _productRepository
                .Setup(r => r.GetByIdAsync(productId, It.IsAny<CancellationToken>()))
                .ReturnsAsync(product);

            _productRepository
                .Setup(r => r.DeleteAsync(product, It.IsAny<CancellationToken>()))
                .Returns(Task.CompletedTask);

            var result = await _sut.ResolveAndDeleteProductAsync(report1.Id, adminId);

            Assert.Equal(StatusProductReport.Resolved, result.Status);
            Assert.Equal(StatusProductReport.Resolved, report1.Status);
            Assert.Equal(StatusProductReport.Resolved, report2.Status);
            _reportRepository.Verify(
                r => r.UpdateRangeAsync(It.IsAny<IEnumerable<ProductReport>>(), It.IsAny<CancellationToken>()),
                Times.Once);
            _productRepository.Verify(r => r.DeleteAsync(product, It.IsAny<CancellationToken>()), Times.Once);
        }

        private static Product CreateProduct(Guid id, Guid ownerId, string title)
        {
            var now = DateTime.UtcNow;
            var product = new Product
            {
                Id = id,
                Title = title,
                Category = ProductsCategory.Moletons,
                OwnerId = ownerId,
                CreatedAt = now
            };
            product.SetPrice(199m);
            product.ReplaceSizes([("M", 3)], now);
            return product;
        }
    }
}
