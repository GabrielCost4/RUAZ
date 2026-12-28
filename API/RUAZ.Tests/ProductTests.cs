using Moq;
using RUAZ.Application.Contracts;
using RUAZ.Application.ExceptionsAPI;
using RUAZ.Application.Interfaces;
using RUAZ.Application.Services;
using RUAZ.Domain.Entities;
using RUAZ.Domain.Enums;

namespace RUAZ.Tests
{
    public class ProductTests
    {
        private readonly Mock<IProductRepository> _productRepository = new();
        private readonly ProductService _sut;

        public ProductTests()
        {
            _sut = new ProductService(_productRepository.Object);
        }

        [Fact]
        public async Task Create_ValidProductWithSizes_SetsOwnerTotalStockAndAvailableStatus()
        {
            var ownerId = Guid.NewGuid();
            Product? saved = null;

            _productRepository
                .Setup(r => r.AddAsync(It.IsAny<Product>(), It.IsAny<CancellationToken>()))
                .Callback<Product, CancellationToken>((p, _) => saved = p)
                .Returns(Task.CompletedTask);

            var result = await _sut.CreateAsync(new CreateProductRequest
            {
                Title = "  Tênis Street  ",
                Description = "  Edição limitada ",
                Price = 299.90m,
                Category = ProductsCategory.Tenis,
                Sizes =
                [
                    new ProductSizeRequest { Size = "40", Stock = 3 },
                    new ProductSizeRequest { Size = "42", Stock = 2 }
                ]
            }, ownerId, "https://cdn.ruaz.dev/products/tenis.png");

            Assert.NotNull(saved);
            Assert.Equal(ownerId, saved.OwnerId);
            Assert.Equal("Tênis Street", saved.Title);
            Assert.Equal(5, saved.Stock);
            Assert.Equal(2, saved.Sizes.Count);
            Assert.Equal("https://cdn.ruaz.dev/products/tenis.png", saved.ImageUrl);
            Assert.Equal("https://cdn.ruaz.dev/products/tenis.png", result.ImageUrl);
            Assert.Equal(StatusProduct.Available, saved.Status);
            Assert.Equal(StatusProduct.Available, result.Status);
            Assert.Equal(5, result.Stock);
            Assert.Equal(2, result.Sizes.Count);
            Assert.Equal(ownerId, result.OwnerId);
            _productRepository.Verify(r => r.AddAsync(It.IsAny<Product>(), It.IsAny<CancellationToken>()), Times.Once);
        }

        [Fact]
        public async Task Create_ZeroStockAcrossSizes_SetsExhaustedStatus()
        {
            var ownerId = Guid.NewGuid();

            _productRepository
                .Setup(r => r.AddAsync(It.IsAny<Product>(), It.IsAny<CancellationToken>()))
                .Returns(Task.CompletedTask);

            var result = await _sut.CreateAsync(new CreateProductRequest
            {
                Title = "Jaqueta",
                Description = "Preta",
                Price = 150m,
                Category = ProductsCategory.Jaquetas,
                Sizes = [new ProductSizeRequest { Size = "M", Stock = 0 }]
            }, ownerId);

            Assert.Equal(StatusProduct.Exhausted, result.Status);
            Assert.Equal(0, result.Stock);
            Assert.Null(result.ImageUrl);
        }

        [Fact]
        public async Task Create_InvalidSizeForCategory_ThrowsBadRequestException()
        {
            await Assert.ThrowsAsync<BadRequestException>(() =>
                _sut.CreateAsync(new CreateProductRequest
                {
                    Title = "Camiseta Boxy",
                    Price = 120m,
                    Category = ProductsCategory.Camisetas,
                    Sizes = [new ProductSizeRequest { Size = "42", Stock = 3 }]
                }, Guid.NewGuid()));

            _productRepository.Verify(r => r.AddAsync(It.IsAny<Product>(), It.IsAny<CancellationToken>()), Times.Never);
        }

        [Fact]
        public async Task GetAll_NormalizesPaginationAndForwardsFilters()
        {
            var item = CreateProduct(Guid.NewGuid(), Guid.NewGuid(), "Calça Cargo", ProductsCategory.Calcas, 89.90m, ("M", 3));

            var products = new List<Product> { item };

            _productRepository
                .Setup(r => r.GetPagedAsync(1, 100, ProductsCategory.Calcas, StatusProduct.Available, null, It.IsAny<CancellationToken>()))
                .ReturnsAsync((products, 1));

            var result = await _sut.GetAllAsync(new ProductFilterRequest
            {
                Page = 0,
                PageSize = 500,
                Category = ProductsCategory.Calcas,
                Status = StatusProduct.Available
            });

            Assert.Equal(1, result.Page);
            Assert.Equal(100, result.PageSize);
            Assert.Equal(1, result.TotalCount);
            Assert.Single(result.Items);
            Assert.Equal("Calça Cargo", result.Items[0].Title);
            Assert.Equal(89.90m, result.Items[0].Price);
            Assert.Equal(3, result.Items[0].Stock);
            Assert.Equal(StatusProduct.Available, result.Items[0].Status);
        }

        [Fact]
        public async Task GetAll_TrimsSearchTermAndForwardsToRepository()
        {
            var item = CreateProduct(Guid.NewGuid(), Guid.NewGuid(), "Hoodie Concrete", ProductsCategory.Moletons, 249.90m, ("G", 4));

            _productRepository
                .Setup(r => r.GetPagedAsync(1, 10, null, null, "Hoodie", It.IsAny<CancellationToken>()))
                .ReturnsAsync((new List<Product> { item }, 1));

            var result = await _sut.GetAllAsync(new ProductFilterRequest
            {
                Search = "  Hoodie  "
            });

            Assert.Single(result.Items);
            Assert.Equal("Hoodie Concrete", result.Items[0].Title);
            _productRepository.Verify(
                r => r.GetPagedAsync(1, 10, null, null, "Hoodie", It.IsAny<CancellationToken>()),
                Times.Once);
        }

        [Fact]
        public async Task GetById_Existing_ReturnsProduct()
        {
            var id = Guid.NewGuid();
            var product = CreateProduct(id, Guid.NewGuid(), "Boné", ProductsCategory.Bones, 59.90m, ("Único", 2));

            _productRepository
                .Setup(r => r.GetByIdAsNoTrackingAsync(id, It.IsAny<CancellationToken>()))
                .ReturnsAsync(product);

            var result = await _sut.GetByIdAsync(id);

            Assert.Equal(id, result.Id);
            Assert.Equal("Boné", result.Title);
            Assert.Equal(59.90m, result.Price);
            Assert.Equal(2, result.Stock);
            Assert.Single(result.Sizes);
            Assert.Equal("Único", result.Sizes[0].Size);
            Assert.Equal(StatusProduct.Available, result.Status);
        }

        [Fact]
        public async Task GetById_NotFound_ThrowsNotFoundException()
        {
            var id = Guid.NewGuid();
            _productRepository
                .Setup(r => r.GetByIdAsNoTrackingAsync(id, It.IsAny<CancellationToken>()))
                .ReturnsAsync((Product?)null);

            await Assert.ThrowsAsync<NotFoundException>(() => _sut.GetByIdAsync(id));
        }

        [Fact]
        public async Task Update_ByOwner_UpdatesProductSizesAndStatus()
        {
            var ownerId = Guid.NewGuid();
            var product = CreateProduct(Guid.NewGuid(), ownerId, "Antigo", ProductsCategory.Moletons, 100m, ("M", 5));
            product.Description = "Desc antiga";
            product.ImageUrl = "https://cdn.ruaz.dev/products/antigo.png";

            _productRepository
                .Setup(r => r.GetByIdAsync(product.Id, It.IsAny<CancellationToken>()))
                .ReturnsAsync(product);
            _productRepository
                .Setup(r => r.UpdateAsync(product, It.IsAny<CancellationToken>()))
                .Returns(Task.CompletedTask);

            var result = await _sut.UpdateAsync(product.Id, new UpdateProductRequest
            {
                Title = "Novo Título",
                Description = "Nova Desc",
                Price = 120m,
                Category = ProductsCategory.Correntes,
                ImageUrl = null,
                Sizes = [new ProductSizeRequest { Size = "Único", Stock = 0 }]
            }, ownerId);

            Assert.Equal("Novo Título", result.Title);
            Assert.Equal(120m, result.Price);
            Assert.Equal(0, result.Stock);
            Assert.Equal(StatusProduct.Exhausted, result.Status);
            Assert.Equal("https://cdn.ruaz.dev/products/antigo.png", result.ImageUrl);
            Assert.NotNull(result.UpdatedAt);
            _productRepository.Verify(r => r.UpdateAsync(product, It.IsAny<CancellationToken>()), Times.Once);
        }

        [Fact]
        public async Task Update_ByNonOwner_IncludingAdmin_ThrowsForbiddenException()
        {
            var ownerId = Guid.NewGuid();
            var otherUserId = Guid.NewGuid();
            var product = CreateProduct(Guid.NewGuid(), ownerId, "Produto", ProductsCategory.Camisetas, 50m, ("M", 1));

            _productRepository
                .Setup(r => r.GetByIdAsync(product.Id, It.IsAny<CancellationToken>()))
                .ReturnsAsync(product);

            await Assert.ThrowsAsync<ForbiddenException>(() =>
                _sut.UpdateAsync(product.Id, new UpdateProductRequest
                {
                    Title = "Alterado",
                    Price = 10m,
                    Category = ProductsCategory.Camisetas,
                    Sizes = [new ProductSizeRequest { Size = "M", Stock = 1 }]
                }, otherUserId));

            _productRepository.Verify(r => r.UpdateAsync(It.IsAny<Product>(), It.IsAny<CancellationToken>()), Times.Never);
        }

        [Fact]
        public async Task Update_NotFound_ThrowsNotFoundException()
        {
            var id = Guid.NewGuid();
            _productRepository
                .Setup(r => r.GetByIdAsync(id, It.IsAny<CancellationToken>()))
                .ReturnsAsync((Product?)null);

            await Assert.ThrowsAsync<NotFoundException>(() =>
                _sut.UpdateAsync(id, new UpdateProductRequest
                {
                    Title = "Produto",
                    Price = 10m,
                    Category = ProductsCategory.Camisetas,
                    Sizes = [new ProductSizeRequest { Size = "M", Stock = 1 }]
                }, Guid.NewGuid()));
        }

        [Fact]
        public async Task Delete_ByOwner_DeletesProduct()
        {
            var ownerId = Guid.NewGuid();
            var product = CreateProduct(Guid.NewGuid(), ownerId, "Produto", ProductsCategory.Camisetas, 50m, ("M", 1));

            _productRepository
                .Setup(r => r.GetByIdAsync(product.Id, It.IsAny<CancellationToken>()))
                .ReturnsAsync(product);
            _productRepository
                .Setup(r => r.DeleteAsync(product, It.IsAny<CancellationToken>()))
                .Returns(Task.CompletedTask);

            await _sut.DeleteAsync(product.Id, ownerId, TypeActivity.User);

            _productRepository.Verify(r => r.DeleteAsync(product, It.IsAny<CancellationToken>()), Times.Once);
        }

        [Fact]
        public async Task Delete_ByAdminOnOtherUsersProduct_DeletesProduct()
        {
            var ownerId = Guid.NewGuid();
            var adminId = Guid.NewGuid();
            var product = CreateProduct(Guid.NewGuid(), ownerId, "Produto de terceiro", ProductsCategory.Camisetas, 50m, ("M", 1));

            _productRepository
                .Setup(r => r.GetByIdAsync(product.Id, It.IsAny<CancellationToken>()))
                .ReturnsAsync(product);
            _productRepository
                .Setup(r => r.DeleteAsync(product, It.IsAny<CancellationToken>()))
                .Returns(Task.CompletedTask);

            await _sut.DeleteAsync(product.Id, adminId, TypeActivity.Admin);

            _productRepository.Verify(r => r.DeleteAsync(product, It.IsAny<CancellationToken>()), Times.Once);
        }

        [Theory]
        [InlineData(TypeActivity.User)]
        [InlineData(TypeActivity.Store)]
        public async Task Delete_ByNonOwnerNonAdmin_ThrowsForbiddenException(TypeActivity role)
        {
            var ownerId = Guid.NewGuid();
            var otherId = Guid.NewGuid();
            var product = CreateProduct(Guid.NewGuid(), ownerId, "Produto de terceiro", ProductsCategory.Camisetas, 50m, ("M", 1));

            _productRepository
                .Setup(r => r.GetByIdAsync(product.Id, It.IsAny<CancellationToken>()))
                .ReturnsAsync(product);

            await Assert.ThrowsAsync<ForbiddenException>(() =>
                _sut.DeleteAsync(product.Id, otherId, role));

            _productRepository.Verify(r => r.DeleteAsync(It.IsAny<Product>(), It.IsAny<CancellationToken>()), Times.Never);
        }

        [Fact]
        public async Task Delete_NotFound_ThrowsNotFoundException()
        {
            var id = Guid.NewGuid();
            _productRepository
                .Setup(r => r.GetByIdAsync(id, It.IsAny<CancellationToken>()))
                .ReturnsAsync((Product?)null);

            await Assert.ThrowsAsync<NotFoundException>(() =>
                _sut.DeleteAsync(id, Guid.NewGuid(), TypeActivity.Admin));
        }

        [Fact]
        public void Product_SetPrice_Negative_ThrowsArgumentOutOfRangeException()
        {
            var product = new Product();
            Assert.Throws<ArgumentOutOfRangeException>(() => product.SetPrice(-0.01m));
        }

        [Fact]
        public void Product_ReplaceSizes_NegativeStock_ThrowsArgumentOutOfRangeException()
        {
            var product = new Product { Id = Guid.NewGuid(), Category = ProductsCategory.Camisetas };
            Assert.Throws<ArgumentOutOfRangeException>(() =>
                product.ReplaceSizes([("M", -1)], DateTime.UtcNow));
        }

        [Fact]
        public void Product_ReplaceSizes_UpdatesTotalStockAndStatusAutomatically()
        {
            var product = new Product { Id = Guid.NewGuid(), Category = ProductsCategory.Camisetas };

            product.ReplaceSizes([("P", 2), ("M", 3)], DateTime.UtcNow);
            Assert.Equal(5, product.Stock);
            Assert.Equal(StatusProduct.Available, product.Status);

            product.ReplaceSizes([("P", 0), ("M", 0)], DateTime.UtcNow);
            Assert.Equal(0, product.Stock);
            Assert.Equal(StatusProduct.Exhausted, product.Status);
        }

        private static Product CreateProduct(
            Guid id,
            Guid ownerId,
            string title,
            ProductsCategory category,
            decimal price,
            params (string Size, int Stock)[] sizes)
        {
            var now = DateTime.UtcNow;
            var product = new Product
            {
                Id = id,
                Title = title,
                Category = category,
                OwnerId = ownerId,
                CreatedAt = now
            };
            product.SetPrice(price);
            product.ReplaceSizes(sizes, now);
            return product;
        }
    }
}
