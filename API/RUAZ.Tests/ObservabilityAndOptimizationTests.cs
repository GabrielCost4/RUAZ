using System.Diagnostics.Metrics;
using FluentValidation;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Abstractions;
using Microsoft.AspNetCore.Mvc.Filters;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.DependencyInjection;
using Moq;
using RUAZ.API.Contracts;
using RUAZ.API.Filters;
using RUAZ.Application.Contracts;
using RUAZ.Application.ExceptionsAPI;
using RUAZ.Application.Interfaces;
using RUAZ.Application.Observability;
using RUAZ.Application.Services;
using RUAZ.Application.Validators;
using RUAZ.Domain.Entities;
using RUAZ.Domain.Enums;

namespace RUAZ.Tests
{
    public class ObservabilityAndOptimizationTests
    {
        [Fact]
        public async Task OrderService_Create_RecordsCreatedAndDurationMetrics()
        {
            using var metrics = new RuazMetrics();
            var longMeasurements = new List<(string Name, long Value)>();
            var doubleMeasurements = new List<(string Name, double Value, string? Operation)>();

            using var listener = CreateListener(
                (name, value, _) => longMeasurements.Add((name, value)),
                (name, value, tags) => doubleMeasurements.Add((name, value, GetTag(tags, "operation"))));

            var productId = Guid.NewGuid();
            var product = CreateProduct(productId, Guid.NewGuid(), "Moletom RUAZ", 180m, 5);

            var orderRepo = new Mock<IOrderRepository>();
            var productRepo = new Mock<IProductRepository>();
            var dispatchRepo = new Mock<IOrderDispatchRepository>();
            var signal = new Mock<IOrderDispatchSignal>();
            var uow = CreateOrderUnitOfWork();

            productRepo
                .Setup(r => r.GetByIdsAsync(It.IsAny<IEnumerable<Guid>>(), It.IsAny<CancellationToken>()))
                .ReturnsAsync([product]);
            productRepo
                .Setup(r => r.TryDecreaseSizeStockAsync(productId, product.Sizes[0].Id, 2, It.IsAny<CancellationToken>()))
                .ReturnsAsync(true);

            var service = new OrderService(
                orderRepo.Object,
                productRepo.Object,
                dispatchRepo.Object,
                signal.Object,
                uow.Object,
                metrics);

            await service.CreateAsync(new CreateOrderRequest
            {
                Items = [new CreateOrderItemRequest { ProductId = productId, ProductSizeId = product.Sizes[0].Id, Quantity = 2 }]
            }, Guid.NewGuid());

            Assert.Contains(longMeasurements, m => m.Name == "ruaz.orders.created" && m.Value == 1);
            Assert.Contains(doubleMeasurements, m =>
                m.Name == "ruaz.orders.transaction.duration" && m.Operation == "create" && m.Value >= 0);
        }

        [Fact]
        public async Task OrderService_CreateInsufficientStock_RecordsConflictMetric()
        {
            using var metrics = new RuazMetrics();
            var longMeasurements = new List<(string Name, long Value)>();

            using var listener = CreateListener(
                (name, value, _) => longMeasurements.Add((name, value)),
                (_, _, _) => { });

            var productId = Guid.NewGuid();
            var product = CreateProduct(productId, Guid.NewGuid(), "Shape Skate", 320m, 1);

            var orderRepo = new Mock<IOrderRepository>();
            var productRepo = new Mock<IProductRepository>();
            var dispatchRepo = new Mock<IOrderDispatchRepository>();
            var signal = new Mock<IOrderDispatchSignal>();
            var uow = CreateOrderUnitOfWork();

            productRepo
                .Setup(r => r.GetByIdsAsync(It.IsAny<IEnumerable<Guid>>(), It.IsAny<CancellationToken>()))
                .ReturnsAsync([product]);
            productRepo
                .Setup(r => r.TryDecreaseSizeStockAsync(productId, product.Sizes[0].Id, 5, It.IsAny<CancellationToken>()))
                .ReturnsAsync(false);

            var service = new OrderService(
                orderRepo.Object,
                productRepo.Object,
                dispatchRepo.Object,
                signal.Object,
                uow.Object,
                metrics);

            await Assert.ThrowsAsync<ConflictException>(() => service.CreateAsync(new CreateOrderRequest
            {
                Items = [new CreateOrderItemRequest { ProductId = productId, ProductSizeId = product.Sizes[0].Id, Quantity = 5 }]
            }, Guid.NewGuid()));

            Assert.Contains(longMeasurements, m => m.Name == "ruaz.orders.stock_conflicts" && m.Value == 1);
            Assert.DoesNotContain(longMeasurements, m => m.Name == "ruaz.orders.created");
        }

        [Fact]
        public async Task OrderService_Cancel_RecordsCancelledAndDurationMetrics()
        {
            using var metrics = new RuazMetrics();
            var longMeasurements = new List<(string Name, long Value)>();
            var doubleMeasurements = new List<(string Name, double Value, string? Operation)>();

            using var listener = CreateListener(
                (name, value, _) => longMeasurements.Add((name, value)),
                (name, value, tags) => doubleMeasurements.Add((name, value, GetTag(tags, "operation"))));

            var userId = Guid.NewGuid();
            var now = DateTime.UtcNow;
            var order = new Order(userId, now);
            order.AddItem(Guid.NewGuid(), Guid.NewGuid(), "M", "Camiseta", 1, 90m, now);

            var orderRepo = new Mock<IOrderRepository>();
            var productRepo = new Mock<IProductRepository>();
            var dispatchRepo = new Mock<IOrderDispatchRepository>();
            var signal = new Mock<IOrderDispatchSignal>();
            var uow = CreateOrderUnitOfWork();

            orderRepo
                .Setup(r => r.GetByIdForUpdateAsync(order.Id, It.IsAny<CancellationToken>()))
                .ReturnsAsync(order);

            var service = new OrderService(
                orderRepo.Object,
                productRepo.Object,
                dispatchRepo.Object,
                signal.Object,
                uow.Object,
                metrics);

            await service.CancelAsync(order.Id, userId, TypeActivity.User);

            Assert.Contains(longMeasurements, m => m.Name == "ruaz.orders.cancelled" && m.Value == 1);
            Assert.Contains(doubleMeasurements, m =>
                m.Name == "ruaz.orders.transaction.duration" && m.Operation == "cancel" && m.Value >= 0);
        }

        [Fact]
        public async Task OrderDispatchProcessor_RecordsBatchAndOutcomeMetrics()
        {
            using var metrics = new RuazMetrics();
            var outcomes = new List<string?>();
            var batchDurations = new List<double>();

            using var listener = CreateListener(
                (name, _, tags) =>
                {
                    if (name == "ruaz.dispatch.items_processed")
                    {
                        outcomes.Add(GetTag(tags, "outcome"));
                    }
                },
                (name, value, _) =>
                {
                    if (name == "ruaz.dispatch.batch.duration")
                    {
                        batchDurations.Add(value);
                    }
                });

            var ownerId = Guid.NewGuid();
            var product = CreateProduct(Guid.NewGuid(), ownerId, "Calça Cargo", 210m, 4);
            var now = DateTime.UtcNow;
            var order = new Order(Guid.NewGuid(), now);
            order.AddItem(product.Id, product.Sizes[0].Id, "M", product.Title, 1, product.Price, now);

            var completedItem = new OrderDispatchItem(order.Id, now);
            var skippedItem = new OrderDispatchItem(Guid.NewGuid(), now);

            var dispatchRepo = new Mock<IOrderDispatchRepository>();
            var orderRepo = new Mock<IOrderRepository>();
            var productRepo = new Mock<IProductRepository>();
            var notifRepo = new Mock<INotificationRepository>();
            var uow = new Mock<IUnitOfWork>();

            uow.Setup(u => u.ExecuteInTransactionAsync(
                    It.IsAny<Func<CancellationToken, Task<int>>>(),
                    It.IsAny<CancellationToken>()))
                .Returns((Func<CancellationToken, Task<int>> action, CancellationToken ct) => action(ct));

            dispatchRepo
                .Setup(r => r.DequeuePendingBatchAsync(10, It.IsAny<DateTime>(), It.IsAny<CancellationToken>()))
                .ReturnsAsync([completedItem, skippedItem]);

            orderRepo
                .Setup(r => r.GetByIdAsync(order.Id, It.IsAny<CancellationToken>()))
                .ReturnsAsync(order);
            orderRepo
                .Setup(r => r.GetByIdAsync(skippedItem.OrderId, It.IsAny<CancellationToken>()))
                .ReturnsAsync((Order?)null);

            productRepo
                .Setup(r => r.GetByIdsAsync(It.IsAny<IEnumerable<Guid>>(), It.IsAny<CancellationToken>()))
                .ReturnsAsync([product]);

            notifRepo
                .Setup(r => r.ExistsForOrderAndRecipientAsync(order.Id, ownerId, It.IsAny<CancellationToken>()))
                .ReturnsAsync(false);

            var processor = new OrderDispatchProcessor(
                dispatchRepo.Object,
                orderRepo.Object,
                productRepo.Object,
                notifRepo.Object,
                uow.Object,
                metrics);

            var processed = await processor.ProcessNextBatchAsync();

            Assert.Equal(2, processed);
            Assert.Contains("completed", outcomes);
            Assert.Contains("skipped", outcomes);
            Assert.Single(batchDurations);
        }

        [Fact]
        public async Task ProductService_GetById_UsesNoTrackingAndForwardsCancellationToken()
        {
            using var cts = new CancellationTokenSource();
            var productId = Guid.NewGuid();
            var product = CreateProduct(productId, Guid.NewGuid(), "Jaqueta Corta-Vento", 350m, 8);

            var productRepo = new Mock<IProductRepository>();
            productRepo
                .Setup(r => r.GetByIdAsNoTrackingAsync(productId, cts.Token))
                .ReturnsAsync(product);

            var service = new ProductService(productRepo.Object);
            var response = await service.GetByIdAsync(productId, cts.Token);

            Assert.Equal(productId, response.Id);
            productRepo.Verify(r => r.GetByIdAsNoTrackingAsync(productId, cts.Token), Times.Once);
            productRepo.Verify(r => r.GetByIdAsync(It.IsAny<Guid>(), It.IsAny<CancellationToken>()), Times.Never);
        }

        [Fact]
        public async Task ValidationActionFilter_ResolvesInheritedValidatorWithCache()
        {
            var services = new ServiceCollection();
            services.AddScoped<IValidator<CreateProductRequest>, CreateProductRequestValidator>();
            using var provider = services.BuildServiceProvider();

            var filter = new ValidationActionFilter();

            var invalidContext = CreateActionExecutingContext(provider, new CreateProductFormRequest
            {
                Title = "A",
                Price = -5m,
                Category = ProductsCategory.Camisetas,
                Sizes = []
            });

            var nextCalledOnInvalid = false;
            await filter.OnActionExecutionAsync(invalidContext, () =>
            {
                nextCalledOnInvalid = true;
                return Task.FromResult(CreateActionExecutedContext(invalidContext));
            });

            Assert.False(nextCalledOnInvalid);
            Assert.IsType<BadRequestObjectResult>(invalidContext.Result);

            var validContext = CreateActionExecutingContext(provider, new CreateProductFormRequest
            {
                Title = "Camiseta Oversized",
                Price = 120m,
                Category = ProductsCategory.Camisetas,
                Sizes = [new ProductSizeRequest { Size = "M", Stock = 10 }]
            });

            var nextCalledOnValid = false;
            await filter.OnActionExecutionAsync(validContext, () =>
            {
                nextCalledOnValid = true;
                return Task.FromResult(CreateActionExecutedContext(validContext));
            });

            Assert.True(nextCalledOnValid);
            Assert.Null(validContext.Result);
        }

        private static MeterListener CreateListener(
            Action<string, long, ReadOnlySpan<KeyValuePair<string, object?>>> onLong,
            Action<string, double, ReadOnlySpan<KeyValuePair<string, object?>>> onDouble)
        {
            var listener = new MeterListener
            {
                InstrumentPublished = (instrument, meterListener) =>
                {
                    if (instrument.Meter.Name == RuazMetrics.MeterName)
                    {
                        meterListener.EnableMeasurementEvents(instrument);
                    }
                }
            };

            listener.SetMeasurementEventCallback<long>((instrument, value, tags, _) =>
                onLong(instrument.Name, value, tags));
            listener.SetMeasurementEventCallback<double>((instrument, value, tags, _) =>
                onDouble(instrument.Name, value, tags));

            listener.Start();
            return listener;
        }

        private static string? GetTag(ReadOnlySpan<KeyValuePair<string, object?>> tags, string key)
        {
            foreach (var tag in tags)
            {
                if (tag.Key == key)
                {
                    return tag.Value?.ToString();
                }
            }

            return null;
        }

        private static Mock<IUnitOfWork> CreateOrderUnitOfWork()
        {
            var uow = new Mock<IUnitOfWork>();
            uow.Setup(u => u.ExecuteInTransactionAsync(
                    It.IsAny<Func<CancellationToken, Task<OrderResponse>>>(),
                    It.IsAny<CancellationToken>()))
                .Returns((Func<CancellationToken, Task<OrderResponse>> action, CancellationToken ct) => action(ct));
            return uow;
        }

        private static Product CreateProduct(Guid id, Guid ownerId, string title, decimal price, int stock)
        {
            var now = DateTime.UtcNow;
            var product = new Product
            {
                Id = id,
                OwnerId = ownerId,
                Title = title,
                Category = ProductsCategory.Moletons,
                CreatedAt = now
            };
            product.SetPrice(price);
            product.ReplaceSizes([("M", stock)], now);
            return product;
        }

        private static ActionExecutingContext CreateActionExecutingContext(IServiceProvider provider, object argument)
        {
            var httpContext = new DefaultHttpContext
            {
                RequestServices = provider
            };
            httpContext.Request.Path = "/api/products";

            var actionContext = new ActionContext(httpContext, new RouteData(), new ActionDescriptor());
            return new ActionExecutingContext(
                actionContext,
                [],
                new Dictionary<string, object?> { ["request"] = argument },
                new object());
        }

        private static ActionExecutedContext CreateActionExecutedContext(ActionExecutingContext context)
        {
            return new ActionExecutedContext(context, [], new object());
        }
    }
}
