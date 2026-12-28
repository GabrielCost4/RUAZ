using Moq;
using RUAZ.Application.Contracts;
using RUAZ.Application.ExceptionsAPI;
using RUAZ.Application.Interfaces;
using RUAZ.Application.Services;
using RUAZ.Domain.Entities;
using RUAZ.Domain.Enums;

namespace RUAZ.Tests
{
    public class OrderTests
    {
        private readonly Mock<IOrderRepository> _orderRepository = new();
        private readonly Mock<IProductRepository> _productRepository = new();
        private readonly Mock<IOrderDispatchRepository> _orderDispatchRepository = new();
        private readonly Mock<IOrderDispatchSignal> _orderDispatchSignal = new();
        private readonly Mock<IUnitOfWork> _unitOfWork = new();
        private readonly OrderService _sut;

        public OrderTests()
        {
            _unitOfWork
                .Setup(u => u.ExecuteInTransactionAsync(
                    It.IsAny<Func<CancellationToken, Task<OrderResponse>>>(),
                    It.IsAny<CancellationToken>()))
                .Returns((Func<CancellationToken, Task<OrderResponse>> action, CancellationToken ct) => action(ct));

            _sut = new OrderService(
                _orderRepository.Object,
                _productRepository.Object,
                _orderDispatchRepository.Object,
                _orderDispatchSignal.Object,
                _unitOfWork.Object);
        }

        [Fact]
        public async Task Create_ValidMultiItemOrder_DebitsStockBySizeInDeterministicOrderAndSavesOrder()
        {
            var userId = Guid.NewGuid();
            var productIdA = new Guid("00000000-0000-0000-0000-000000000001");
            var productIdB = new Guid("00000000-0000-0000-0000-000000000002");

            var productA = CreateProduct(productIdA, "Camiseta", ProductsCategory.Camisetas, 100m, ("M", 10));
            var productB = CreateProduct(productIdB, "Tênis", ProductsCategory.Tenis, 250m, ("41", 5));
            var sizeA = productA.Sizes[0];
            var sizeB = productB.Sizes[0];

            var debitOrder = new List<(Guid ProductId, Guid SizeId)>();
            Order? savedOrder = null;

            _productRepository
                .Setup(r => r.GetByIdsAsync(It.IsAny<IEnumerable<Guid>>(), It.IsAny<CancellationToken>()))
                .ReturnsAsync([productA, productB]);

            _productRepository
                .Setup(r => r.TryDecreaseSizeStockAsync(It.IsAny<Guid>(), It.IsAny<Guid>(), It.IsAny<int>(), It.IsAny<CancellationToken>()))
                .Callback<Guid, Guid, int, CancellationToken>((pid, sid, _, _) => debitOrder.Add((pid, sid)))
                .ReturnsAsync(true);

            _orderRepository
                .Setup(r => r.AddAsync(It.IsAny<Order>(), It.IsAny<CancellationToken>()))
                .Callback<Order, CancellationToken>((o, _) => savedOrder = o)
                .Returns(Task.CompletedTask);

            var result = await _sut.CreateAsync(new CreateOrderRequest
            {
                Items =
                [
                    new CreateOrderItemRequest { ProductId = productIdB, ProductSizeId = sizeB.Id, Quantity = 2 },
                    new CreateOrderItemRequest { ProductId = productIdA, ProductSizeId = sizeA.Id, Quantity = 3 }
                ]
            }, userId);

            Assert.Equal([(productIdA, sizeA.Id), (productIdB, sizeB.Id)], debitOrder);
            Assert.NotNull(savedOrder);
            Assert.Equal(userId, savedOrder.UserId);
            Assert.Equal(StatusOrder.Confirmed, savedOrder.Status);
            Assert.Equal(800m, savedOrder.TotalAmount);
            Assert.Equal(2, savedOrder.Items.Count);
            Assert.Contains(result.Items, i => i.ProductId == productIdA && i.Size == "M" && i.ProductSizeId == sizeA.Id);
            Assert.Contains(result.Items, i => i.ProductId == productIdB && i.Size == "41" && i.ProductSizeId == sizeB.Id);
            _orderRepository.Verify(r => r.AddAsync(It.IsAny<Order>(), It.IsAny<CancellationToken>()), Times.Once);
            _orderDispatchRepository.Verify(
                r => r.AddAsync(
                    It.Is<OrderDispatchItem>(d => d.OrderId == savedOrder.Id && d.Status == StatusOrderDispatch.Pending),
                    It.IsAny<CancellationToken>()),
                Times.Once);
            _orderDispatchSignal.Verify(s => s.Notify(), Times.Once);
        }

        [Fact]
        public async Task Create_DuplicateProductSizeIds_ConsolidatesQuantitiesBeforeStockDebit()
        {
            var userId = Guid.NewGuid();
            var productId = Guid.NewGuid();
            var product = CreateProduct(productId, "Boné", ProductsCategory.Bones, 50m, ("Único", 10));
            var size = product.Sizes[0];

            _productRepository
                .Setup(r => r.GetByIdsAsync(It.IsAny<IEnumerable<Guid>>(), It.IsAny<CancellationToken>()))
                .ReturnsAsync([product]);

            _productRepository
                .Setup(r => r.TryDecreaseSizeStockAsync(productId, size.Id, 5, It.IsAny<CancellationToken>()))
                .ReturnsAsync(true);

            _orderRepository
                .Setup(r => r.AddAsync(It.IsAny<Order>(), It.IsAny<CancellationToken>()))
                .Returns(Task.CompletedTask);

            var result = await _sut.CreateAsync(new CreateOrderRequest
            {
                Items =
                [
                    new CreateOrderItemRequest { ProductId = productId, ProductSizeId = size.Id, Quantity = 2 },
                    new CreateOrderItemRequest { ProductId = productId, ProductSizeId = size.Id, Quantity = 3 }
                ]
            }, userId);

            Assert.Single(result.Items);
            Assert.Equal(5, result.Items[0].Quantity);
            Assert.Equal("Único", result.Items[0].Size);
            Assert.Equal(250m, result.TotalAmount);
            _productRepository.Verify(
                r => r.TryDecreaseSizeStockAsync(productId, size.Id, 5, It.IsAny<CancellationToken>()),
                Times.Once);
        }

        [Theory]
        [InlineData(true, false, false, 1)]
        [InlineData(false, true, false, 1)]
        [InlineData(false, false, true, 1)]
        [InlineData(false, false, false, 0)]
        [InlineData(false, false, false, -2)]
        public async Task Create_InvalidItems_ThrowsBadRequestException(bool emptyList, bool emptyProductId, bool emptySizeId, int quantity)
        {
            var request = new CreateOrderRequest
            {
                Items = emptyList
                    ? []
                    :
                    [
                        new CreateOrderItemRequest
                        {
                            ProductId = emptyProductId ? Guid.Empty : Guid.NewGuid(),
                            ProductSizeId = emptySizeId ? Guid.Empty : Guid.NewGuid(),
                            Quantity = quantity
                        }
                    ]
            };

            await Assert.ThrowsAsync<BadRequestException>(() => _sut.CreateAsync(request, Guid.NewGuid()));

            _unitOfWork.Verify(
                u => u.ExecuteInTransactionAsync(
                    It.IsAny<Func<CancellationToken, Task<OrderResponse>>>(),
                    It.IsAny<CancellationToken>()),
                Times.Never);
        }

        [Fact]
        public async Task Create_NonExistentProduct_ThrowsNotFoundException()
        {
            var missingId = Guid.NewGuid();

            _productRepository
                .Setup(r => r.GetByIdsAsync(It.IsAny<IEnumerable<Guid>>(), It.IsAny<CancellationToken>()))
                .ReturnsAsync([]);

            await Assert.ThrowsAsync<NotFoundException>(() => _sut.CreateAsync(new CreateOrderRequest
            {
                Items = [new CreateOrderItemRequest { ProductId = missingId, ProductSizeId = Guid.NewGuid(), Quantity = 1 }]
            }, Guid.NewGuid()));

            _productRepository.Verify(
                r => r.TryDecreaseSizeStockAsync(It.IsAny<Guid>(), It.IsAny<Guid>(), It.IsAny<int>(), It.IsAny<CancellationToken>()),
                Times.Never);
            _orderRepository.Verify(
                r => r.AddAsync(It.IsAny<Order>(), It.IsAny<CancellationToken>()),
                Times.Never);
            _orderDispatchRepository.Verify(
                r => r.AddAsync(It.IsAny<OrderDispatchItem>(), It.IsAny<CancellationToken>()),
                Times.Never);
            _orderDispatchSignal.Verify(s => s.Notify(), Times.Never);
        }

        [Fact]
        public async Task Create_InsufficientStockOnSecondItem_ThrowsConflictExceptionAndDoesNotSaveOrder()
        {
            var productIdA = new Guid("00000000-0000-0000-0000-000000000001");
            var productIdB = new Guid("00000000-0000-0000-0000-000000000002");

            var productA = CreateProduct(productIdA, "Camiseta", ProductsCategory.Camisetas, 100m, ("M", 10));
            var productB = CreateProduct(productIdB, "Tênis", ProductsCategory.Tenis, 250m, ("40", 1));
            var sizeA = productA.Sizes[0];
            var sizeB = productB.Sizes[0];

            _productRepository
                .Setup(r => r.GetByIdsAsync(It.IsAny<IEnumerable<Guid>>(), It.IsAny<CancellationToken>()))
                .ReturnsAsync([productA, productB]);

            _productRepository
                .Setup(r => r.TryDecreaseSizeStockAsync(productIdA, sizeA.Id, 1, It.IsAny<CancellationToken>()))
                .ReturnsAsync(true);
            _productRepository
                .Setup(r => r.TryDecreaseSizeStockAsync(productIdB, sizeB.Id, 2, It.IsAny<CancellationToken>()))
                .ReturnsAsync(false);

            await Assert.ThrowsAsync<ConflictException>(() => _sut.CreateAsync(new CreateOrderRequest
            {
                Items =
                [
                    new CreateOrderItemRequest { ProductId = productIdA, ProductSizeId = sizeA.Id, Quantity = 1 },
                    new CreateOrderItemRequest { ProductId = productIdB, ProductSizeId = sizeB.Id, Quantity = 2 }
                ]
            }, Guid.NewGuid()));

            _orderRepository.Verify(
                r => r.AddAsync(It.IsAny<Order>(), It.IsAny<CancellationToken>()),
                Times.Never);
            _orderDispatchRepository.Verify(
                r => r.AddAsync(It.IsAny<OrderDispatchItem>(), It.IsAny<CancellationToken>()),
                Times.Never);
            _orderDispatchSignal.Verify(s => s.Notify(), Times.Never);
        }

        [Fact]
        public async Task Create_OwnProduct_ThrowsForbiddenExceptionWithoutDebitingStock()
        {
            var ownerId = Guid.NewGuid();
            var productId = Guid.NewGuid();
            var product = CreateProduct(productId, "Calça Cargo", ProductsCategory.Calcas, 180m, ("M", 4));
            product.OwnerId = ownerId;

            _productRepository
                .Setup(r => r.GetByIdsAsync(It.IsAny<IEnumerable<Guid>>(), It.IsAny<CancellationToken>()))
                .ReturnsAsync([product]);

            await Assert.ThrowsAsync<ForbiddenException>(() =>
                _sut.CreateAsync(new CreateOrderRequest
                {
                    Items = [new CreateOrderItemRequest { ProductId = productId, ProductSizeId = product.Sizes[0].Id, Quantity = 1 }]
                }, ownerId));

            _productRepository.Verify(
                r => r.TryDecreaseSizeStockAsync(It.IsAny<Guid>(), It.IsAny<Guid>(), It.IsAny<int>(), It.IsAny<CancellationToken>()),
                Times.Never);
            _orderRepository.Verify(
                r => r.AddAsync(It.IsAny<Order>(), It.IsAny<CancellationToken>()),
                Times.Never);
        }

        [Fact]
        public async Task GetAll_NormalizesPaginationAndForwardsUserAndStatus()
        {
            var userId = Guid.NewGuid();
            var order = CreateOrderWithItem(userId, Guid.NewGuid(), Guid.NewGuid(), "G", "Moletom", 2, 120m);

            _orderRepository
                .Setup(r => r.GetPagedByUserAsync(userId, 1, 100, StatusOrder.Confirmed, It.IsAny<CancellationToken>()))
                .ReturnsAsync(([order], 1));

            var result = await _sut.GetAllAsync(userId, new OrderFilterRequest
            {
                Page = 0,
                PageSize = 500,
                Status = StatusOrder.Confirmed
            });

            Assert.Equal(1, result.Page);
            Assert.Equal(100, result.PageSize);
            Assert.Equal(1, result.TotalCount);
            Assert.Single(result.Items);
            Assert.Equal(order.Id, result.Items[0].Id);
        }

        [Theory]
        [InlineData(true, TypeActivity.User)]
        [InlineData(false, TypeActivity.Admin)]
        public async Task GetById_OwnerOrAdmin_ReturnsOrder(bool isOwner, TypeActivity role)
        {
            var ownerId = Guid.NewGuid();
            var callerId = isOwner ? ownerId : Guid.NewGuid();
            var order = CreateOrderWithItem(ownerId, Guid.NewGuid(), Guid.NewGuid(), "M", "Jaqueta", 1, 300m);

            _orderRepository
                .Setup(r => r.GetByIdAsync(order.Id, It.IsAny<CancellationToken>()))
                .ReturnsAsync(order);

            var result = await _sut.GetByIdAsync(order.Id, callerId, role);

            Assert.Equal(order.Id, result.Id);
            Assert.Equal(300m, result.TotalAmount);
        }

        [Fact]
        public async Task GetById_OtherUser_ThrowsForbiddenException()
        {
            var order = CreateOrderWithItem(Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), "M", "Jaqueta", 1, 300m);

            _orderRepository
                .Setup(r => r.GetByIdAsync(order.Id, It.IsAny<CancellationToken>()))
                .ReturnsAsync(order);

            await Assert.ThrowsAsync<ForbiddenException>(() =>
                _sut.GetByIdAsync(order.Id, Guid.NewGuid(), TypeActivity.User));
        }

        [Fact]
        public async Task GetById_NotFound_ThrowsNotFoundException()
        {
            var orderId = Guid.NewGuid();

            _orderRepository
                .Setup(r => r.GetByIdAsync(orderId, It.IsAny<CancellationToken>()))
                .ReturnsAsync((Order?)null);

            await Assert.ThrowsAsync<NotFoundException>(() =>
                _sut.GetByIdAsync(orderId, Guid.NewGuid(), TypeActivity.User));
        }

        [Theory]
        [InlineData(true, TypeActivity.User)]
        [InlineData(false, TypeActivity.Admin)]
        public async Task Cancel_ConfirmedOrderByOwnerOrAdmin_MarksCancelledAndRestoresSizeStock(bool isOwner, TypeActivity role)
        {
            var ownerId = Guid.NewGuid();
            var callerId = isOwner ? ownerId : Guid.NewGuid();
            var productIdA = new Guid("00000000-0000-0000-0000-000000000001");
            var productIdB = new Guid("00000000-0000-0000-0000-000000000002");
            var sizeIdA = Guid.NewGuid();
            var sizeIdB = Guid.NewGuid();

            var order = new Order(ownerId, DateTime.UtcNow);
            order.AddItem(productIdB, sizeIdB, "41", "Tênis", 2, 200m, DateTime.UtcNow);
            order.AddItem(productIdA, sizeIdA, "M", "Camiseta", 4, 50m, DateTime.UtcNow);

            var restoreOrder = new List<(Guid ProductId, Guid SizeId)>();

            _orderRepository
                .Setup(r => r.GetByIdForUpdateAsync(order.Id, It.IsAny<CancellationToken>()))
                .ReturnsAsync(order);

            _productRepository
                .Setup(r => r.IncreaseSizeStockAsync(It.IsAny<Guid>(), It.IsAny<Guid>(), It.IsAny<int>(), It.IsAny<CancellationToken>()))
                .Callback<Guid, Guid, int, CancellationToken>((pid, sid, _, _) => restoreOrder.Add((pid, sid)))
                .Returns(Task.CompletedTask);

            _orderRepository
                .Setup(r => r.UpdateAsync(order, It.IsAny<CancellationToken>()))
                .Returns(Task.CompletedTask);

            var result = await _sut.CancelAsync(order.Id, callerId, role);

            Assert.Equal(StatusOrder.Cancelled, result.Status);
            Assert.NotNull(result.CancelledAt);
            Assert.Equal([(productIdA, sizeIdA), (productIdB, sizeIdB)], restoreOrder);
            _productRepository.Verify(r => r.IncreaseSizeStockAsync(productIdA, sizeIdA, 4, It.IsAny<CancellationToken>()), Times.Once);
            _productRepository.Verify(r => r.IncreaseSizeStockAsync(productIdB, sizeIdB, 2, It.IsAny<CancellationToken>()), Times.Once);
            _orderRepository.Verify(r => r.UpdateAsync(order, It.IsAny<CancellationToken>()), Times.Once);
        }

        [Fact]
        public async Task Cancel_AlreadyCancelledOrder_ThrowsConflictExceptionWithoutRestoringStock()
        {
            var ownerId = Guid.NewGuid();
            var order = CreateOrderWithItem(ownerId, Guid.NewGuid(), Guid.NewGuid(), "Único", "Boné", 2, 60m);
            order.Cancel(DateTime.UtcNow);

            _orderRepository
                .Setup(r => r.GetByIdForUpdateAsync(order.Id, It.IsAny<CancellationToken>()))
                .ReturnsAsync(order);

            await Assert.ThrowsAsync<ConflictException>(() =>
                _sut.CancelAsync(order.Id, ownerId, TypeActivity.User));

            _productRepository.Verify(
                r => r.IncreaseSizeStockAsync(It.IsAny<Guid>(), It.IsAny<Guid>(), It.IsAny<int>(), It.IsAny<CancellationToken>()),
                Times.Never);
            _orderRepository.Verify(
                r => r.UpdateAsync(It.IsAny<Order>(), It.IsAny<CancellationToken>()),
                Times.Never);
        }

        [Fact]
        public async Task Cancel_ByOtherNonAdminUser_ThrowsForbiddenException()
        {
            var order = CreateOrderWithItem(Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), "Único", "Boné", 2, 60m);

            _orderRepository
                .Setup(r => r.GetByIdForUpdateAsync(order.Id, It.IsAny<CancellationToken>()))
                .ReturnsAsync(order);

            await Assert.ThrowsAsync<ForbiddenException>(() =>
                _sut.CancelAsync(order.Id, Guid.NewGuid(), TypeActivity.Store));

            _productRepository.Verify(
                r => r.IncreaseSizeStockAsync(It.IsAny<Guid>(), It.IsAny<Guid>(), It.IsAny<int>(), It.IsAny<CancellationToken>()),
                Times.Never);
            _orderRepository.Verify(
                r => r.UpdateAsync(It.IsAny<Order>(), It.IsAny<CancellationToken>()),
                Times.Never);
        }

        private static Product CreateProduct(
            Guid id,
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
                OwnerId = Guid.NewGuid(),
                CreatedAt = now
            };
            product.SetPrice(price);
            product.ReplaceSizes(sizes, now);
            return product;
        }

        private static Order CreateOrderWithItem(
            Guid userId,
            Guid productId,
            Guid productSizeId,
            string size,
            string title,
            int quantity,
            decimal unitPrice)
        {
            var now = DateTime.UtcNow;
            var order = new Order(userId, now);
            order.AddItem(productId, productSizeId, size, title, quantity, unitPrice, now);
            return order;
        }
    }
}
