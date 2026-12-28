using Moq;
using RUAZ.Application.Contracts;
using RUAZ.Application.ExceptionsAPI;
using RUAZ.Application.Interfaces;
using RUAZ.Application.Services;
using RUAZ.Domain.Entities;
using RUAZ.Domain.Enums;

namespace RUAZ.Tests
{
    public class OrderDispatchAndNotificationTests
    {
        private readonly Mock<IOrderDispatchRepository> _orderDispatchRepository = new();
        private readonly Mock<IOrderRepository> _orderRepository = new();
        private readonly Mock<IProductRepository> _productRepository = new();
        private readonly Mock<INotificationRepository> _notificationRepository = new();
        private readonly Mock<IUnitOfWork> _unitOfWork = new();
        private readonly OrderDispatchProcessor _processor;
        private readonly NotificationService _notificationService;

        public OrderDispatchAndNotificationTests()
        {
            _unitOfWork
                .Setup(u => u.ExecuteInTransactionAsync(
                    It.IsAny<Func<CancellationToken, Task<int>>>(),
                    It.IsAny<CancellationToken>()))
                .Returns((Func<CancellationToken, Task<int>> action, CancellationToken ct) => action(ct));

            _processor = new OrderDispatchProcessor(
                _orderDispatchRepository.Object,
                _orderRepository.Object,
                _productRepository.Object,
                _notificationRepository.Object,
                _unitOfWork.Object);

            _notificationService = new NotificationService(_notificationRepository.Object);
        }

        [Fact]
        public async Task ProcessBatch_ConfirmedOrderWithMultipleOwners_CreatesOneNotificationPerOwnerAndCompletesDispatch()
        {
            var buyerId = Guid.NewGuid();
            var ownerA = Guid.NewGuid();
            var ownerB = Guid.NewGuid();

            var productA1 = CreateProduct(ownerA, "Camiseta Preta", 80m);
            var productA2 = CreateProduct(ownerA, "Boné Street", 60m);
            var productB1 = CreateProduct(ownerB, "Tênis Runner", 300m);

            var now = DateTime.UtcNow;
            var order = new Order(buyerId, now);
            order.AddItem(productA1.Id, productA1.Sizes[0].Id, "M", productA1.Title, 2, productA1.Price, now);
            order.AddItem(productA2.Id, productA2.Sizes[0].Id, "M", productA2.Title, 1, productA2.Price, now);
            order.AddItem(productB1.Id, productB1.Sizes[0].Id, "M", productB1.Title, 3, productB1.Price, now);

            var dispatchItem = new OrderDispatchItem(order.Id, now);
            List<Notification>? savedNotifications = null;

            _orderDispatchRepository
                .Setup(r => r.DequeuePendingBatchAsync(10, It.IsAny<DateTime>(), It.IsAny<CancellationToken>()))
                .ReturnsAsync([dispatchItem]);

            _orderRepository
                .Setup(r => r.GetByIdAsync(order.Id, It.IsAny<CancellationToken>()))
                .ReturnsAsync(order);

            _productRepository
                .Setup(r => r.GetByIdsAsync(It.IsAny<IEnumerable<Guid>>(), It.IsAny<CancellationToken>()))
                .ReturnsAsync([productA1, productA2, productB1]);

            _notificationRepository
                .Setup(r => r.ExistsForOrderAndRecipientAsync(order.Id, It.IsAny<Guid>(), It.IsAny<CancellationToken>()))
                .ReturnsAsync(false);

            _notificationRepository
                .Setup(r => r.AddRangeAsync(It.IsAny<IEnumerable<Notification>>(), It.IsAny<CancellationToken>()))
                .Callback<IEnumerable<Notification>, CancellationToken>((list, _) => savedNotifications = list.ToList())
                .Returns(Task.CompletedTask);

            var processed = await _processor.ProcessNextBatchAsync();

            Assert.Equal(1, processed);
            Assert.Equal(StatusOrderDispatch.Completed, dispatchItem.Status);
            Assert.NotNull(dispatchItem.ProcessedAt);
            Assert.NotNull(savedNotifications);
            Assert.Equal(2, savedNotifications.Count);

            var notifA = Assert.Single(savedNotifications, n => n.RecipientUserId == ownerA);
            Assert.Contains("Camiseta Preta (x2)", notifA.Message);
            Assert.Contains("Boné Street (x1)", notifA.Message);

            var notifB = Assert.Single(savedNotifications, n => n.RecipientUserId == ownerB);
            Assert.Contains("Tênis Runner (x3)", notifB.Message);

            _orderDispatchRepository.Verify(r => r.UpdateAsync(dispatchItem, It.IsAny<CancellationToken>()), Times.Once);
        }

        [Fact]
        public async Task ProcessBatch_NotificationAlreadyExists_DoesNotDuplicateAndCompletesDispatch()
        {
            var ownerId = Guid.NewGuid();
            var product = CreateProduct(ownerId, "Jaqueta", 200m);
            var now = DateTime.UtcNow;
            var order = new Order(Guid.NewGuid(), now);
            order.AddItem(product.Id, product.Sizes[0].Id, "M", product.Title, 1, product.Price, now);

            var dispatchItem = new OrderDispatchItem(order.Id, now);

            _orderDispatchRepository
                .Setup(r => r.DequeuePendingBatchAsync(10, It.IsAny<DateTime>(), It.IsAny<CancellationToken>()))
                .ReturnsAsync([dispatchItem]);

            _orderRepository
                .Setup(r => r.GetByIdAsync(order.Id, It.IsAny<CancellationToken>()))
                .ReturnsAsync(order);

            _productRepository
                .Setup(r => r.GetByIdsAsync(It.IsAny<IEnumerable<Guid>>(), It.IsAny<CancellationToken>()))
                .ReturnsAsync([product]);

            _notificationRepository
                .Setup(r => r.ExistsForOrderAndRecipientAsync(order.Id, ownerId, It.IsAny<CancellationToken>()))
                .ReturnsAsync(true);

            var processed = await _processor.ProcessNextBatchAsync();

            Assert.Equal(1, processed);
            Assert.Equal(StatusOrderDispatch.Completed, dispatchItem.Status);
            _notificationRepository.Verify(
                r => r.AddRangeAsync(It.IsAny<IEnumerable<Notification>>(), It.IsAny<CancellationToken>()),
                Times.Never);
        }

        [Fact]
        public async Task ProcessBatch_CancelledOrder_SkipsNotificationAndCompletesDispatch()
        {
            var now = DateTime.UtcNow;
            var order = new Order(Guid.NewGuid(), now);
            order.AddItem(Guid.NewGuid(), Guid.NewGuid(), "M", "Moletom", 1, 150m, now);
            order.Cancel(now.AddSeconds(1));

            var dispatchItem = new OrderDispatchItem(order.Id, now);

            _orderDispatchRepository
                .Setup(r => r.DequeuePendingBatchAsync(10, It.IsAny<DateTime>(), It.IsAny<CancellationToken>()))
                .ReturnsAsync([dispatchItem]);

            _orderRepository
                .Setup(r => r.GetByIdAsync(order.Id, It.IsAny<CancellationToken>()))
                .ReturnsAsync(order);

            var processed = await _processor.ProcessNextBatchAsync();

            Assert.Equal(1, processed);
            Assert.Equal(StatusOrderDispatch.Completed, dispatchItem.Status);
            _notificationRepository.Verify(
                r => r.AddRangeAsync(It.IsAny<IEnumerable<Notification>>(), It.IsAny<CancellationToken>()),
                Times.Never);
        }

        [Fact]
        public async Task ProcessBatch_TransientFailure_SchedulesRetryWithBackoff()
        {
            var now = DateTime.UtcNow;
            var dispatchItem = new OrderDispatchItem(Guid.NewGuid(), now);

            _orderDispatchRepository
                .Setup(r => r.DequeuePendingBatchAsync(10, It.IsAny<DateTime>(), It.IsAny<CancellationToken>()))
                .ReturnsAsync([dispatchItem]);

            _orderRepository
                .Setup(r => r.GetByIdAsync(dispatchItem.OrderId, It.IsAny<CancellationToken>()))
                .ThrowsAsync(new InvalidOperationException("Falha temporária"));

            var processed = await _processor.ProcessNextBatchAsync();

            Assert.Equal(1, processed);
            Assert.Equal(StatusOrderDispatch.Pending, dispatchItem.Status);
            Assert.Equal(1, dispatchItem.Attempts);
            Assert.Equal("Falha temporária", dispatchItem.LastError);
            Assert.True(dispatchItem.NextAttemptAt > now);
            _orderDispatchRepository.Verify(r => r.UpdateAsync(dispatchItem, It.IsAny<CancellationToken>()), Times.Once);
        }

        [Fact]
        public async Task ProcessBatch_ReachesMaxAttempts_MarksAsFailed()
        {
            var now = DateTime.UtcNow;
            var dispatchItem = new OrderDispatchItem(Guid.NewGuid(), now);
            for (var i = 0; i < 4; i++)
            {
                dispatchItem.RegisterFailure("Erro anterior", now);
            }

            _orderDispatchRepository
                .Setup(r => r.DequeuePendingBatchAsync(10, It.IsAny<DateTime>(), It.IsAny<CancellationToken>()))
                .ReturnsAsync([dispatchItem]);

            _orderRepository
                .Setup(r => r.GetByIdAsync(dispatchItem.OrderId, It.IsAny<CancellationToken>()))
                .ThrowsAsync(new InvalidOperationException("Falha definitiva"));

            await _processor.ProcessNextBatchAsync();

            Assert.Equal(StatusOrderDispatch.Failed, dispatchItem.Status);
            Assert.Equal(5, dispatchItem.Attempts);
            Assert.NotNull(dispatchItem.ProcessedAt);
            Assert.Equal("Falha definitiva", dispatchItem.LastError);
        }

        [Fact]
        public async Task GetAll_NormalizesPaginationAndForwardsUserAndOnlyUnread()
        {
            var userId = Guid.NewGuid();
            var notification = new Notification(userId, Guid.NewGuid(), "Novo pedido recebido", "Item vendido", DateTime.UtcNow);

            _notificationRepository
                .Setup(r => r.GetPagedByUserAsync(userId, 1, 100, true, It.IsAny<CancellationToken>()))
                .ReturnsAsync(([notification], 1));

            var result = await _notificationService.GetAllAsync(userId, new NotificationFilterRequest
            {
                Page = 0,
                PageSize = 500,
                OnlyUnread = true
            });

            Assert.Equal(1, result.Page);
            Assert.Equal(100, result.PageSize);
            Assert.Equal(1, result.TotalCount);
            Assert.Single(result.Items);
            Assert.Equal(notification.Id, result.Items[0].Id);
        }

        [Fact]
        public async Task MarkAsRead_ByOwner_MarksAsReadAndUpdatesRepository()
        {
            var ownerId = Guid.NewGuid();
            var notification = new Notification(ownerId, Guid.NewGuid(), "Novo pedido recebido", "Item vendido", DateTime.UtcNow);

            _notificationRepository
                .Setup(r => r.GetByIdAsync(notification.Id, It.IsAny<CancellationToken>()))
                .ReturnsAsync(notification);

            await _notificationService.MarkAsReadAsync(notification.Id, ownerId);

            Assert.True(notification.IsRead);
            Assert.NotNull(notification.ReadAt);
            _notificationRepository.Verify(r => r.UpdateAsync(notification, It.IsAny<CancellationToken>()), Times.Once);
        }

        [Fact]
        public async Task MarkAsRead_ByOtherUser_ThrowsForbiddenException()
        {
            var notification = new Notification(Guid.NewGuid(), Guid.NewGuid(), "Novo pedido recebido", "Item vendido", DateTime.UtcNow);

            _notificationRepository
                .Setup(r => r.GetByIdAsync(notification.Id, It.IsAny<CancellationToken>()))
                .ReturnsAsync(notification);

            await Assert.ThrowsAsync<ForbiddenException>(() =>
                _notificationService.MarkAsReadAsync(notification.Id, Guid.NewGuid()));

            _notificationRepository.Verify(
                r => r.UpdateAsync(It.IsAny<Notification>(), It.IsAny<CancellationToken>()),
                Times.Never);
        }

        [Fact]
        public async Task MarkAsRead_NotFound_ThrowsNotFoundException()
        {
            var notificationId = Guid.NewGuid();
            _notificationRepository
                .Setup(r => r.GetByIdAsync(notificationId, It.IsAny<CancellationToken>()))
                .ReturnsAsync((Notification?)null);

            await Assert.ThrowsAsync<NotFoundException>(() =>
                _notificationService.MarkAsReadAsync(notificationId, Guid.NewGuid()));
        }

        [Fact]
        public async Task MarkAllAsRead_MarksUserNotificationsAsRead()
        {
            var userId = Guid.NewGuid();

            await _notificationService.MarkAllAsReadAsync(userId);

            _notificationRepository.Verify(
                r => r.MarkAllAsReadAsync(userId, It.IsAny<DateTime>(), It.IsAny<CancellationToken>()),
                Times.Once);
        }

        private static Product CreateProduct(Guid ownerId, string title, decimal price)
        {
            var now = DateTime.UtcNow;
            var product = new Product
            {
                Id = Guid.NewGuid(),
                Title = title,
                Category = ProductsCategory.Moletons,
                OwnerId = ownerId,
                CreatedAt = now
            };
            product.SetPrice(price);
            product.ReplaceSizes([("M", 10)], now);
            return product;
        }
    }
}
