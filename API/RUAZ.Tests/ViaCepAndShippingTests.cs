using System.Net;
using System.Text;
using Microsoft.Extensions.Caching.Memory;
using Moq;
using RUAZ.Application.Contracts;
using RUAZ.Application.ExceptionsAPI;
using RUAZ.Application.Interfaces;
using RUAZ.Application.Services;
using RUAZ.Domain.Entities;
using RUAZ.Domain.Enums;
using RUAZ.Infrastructure.ExternalServices;

namespace RUAZ.Tests
{
    public class ViaCepAndShippingTests
    {
        [Fact]
        public async Task ViaCep_ValidCep_ReturnsAddressAndCachesSubsequentLookups()
        {
            var calls = 0;
            var handler = new StubHttpMessageHandler(_ =>
            {
                calls++;
                const string json = """
                {
                  "cep": "01001-000",
                  "logradouro": "Praça da Sé",
                  "bairro": "Sé",
                  "localidade": "São Paulo",
                  "uf": "SP"
                }
                """;
                return new HttpResponseMessage(HttpStatusCode.OK)
                {
                    Content = new StringContent(json, Encoding.UTF8, "application/json")
                };
            });

            using var client = new HttpClient(handler) { BaseAddress = new Uri("https://viacep.com.br/") };
            using var cache = new MemoryCache(new MemoryCacheOptions());
            var sut = new ViaCepService(client, cache);

            var first = await sut.GetByCepAsync("01001-000");
            var second = await sut.GetByCepAsync("01001000");

            Assert.NotNull(first);
            Assert.NotNull(second);
            Assert.Equal("01001000", first.Cep);
            Assert.Equal("Praça da Sé", first.Street);
            Assert.Equal("Sé", first.Neighborhood);
            Assert.Equal("São Paulo", first.City);
            Assert.Equal("SP", first.State);
            Assert.Equal(1, calls);
        }

        [Theory]
        [InlineData("")]
        [InlineData("1234")]
        [InlineData("abcdefgh")]
        public async Task ViaCep_InvalidCepFormat_ThrowsBadRequestWithoutCallingHttp(string cep)
        {
            var calls = 0;
            var handler = new StubHttpMessageHandler(_ =>
            {
                calls++;
                return new HttpResponseMessage(HttpStatusCode.OK);
            });

            using var client = new HttpClient(handler) { BaseAddress = new Uri("https://viacep.com.br/") };
            using var cache = new MemoryCache(new MemoryCacheOptions());
            var sut = new ViaCepService(client, cache);

            await Assert.ThrowsAsync<BadRequestException>(() => sut.GetByCepAsync(cep));
            Assert.Equal(0, calls);
        }

        [Fact]
        public async Task ViaCep_NonExistentCep_ReturnsNull()
        {
            var handler = new StubHttpMessageHandler(_ => new HttpResponseMessage(HttpStatusCode.OK)
            {
                Content = new StringContent("{\"erro\": true}", Encoding.UTF8, "application/json")
            });

            using var client = new HttpClient(handler) { BaseAddress = new Uri("https://viacep.com.br/") };
            using var cache = new MemoryCache(new MemoryCacheOptions());
            var sut = new ViaCepService(client, cache);

            var result = await sut.GetByCepAsync("99999999");

            Assert.Null(result);
        }

        [Fact]
        public async Task OrderService_CreateWithShippingAddress_PersistsAndReturnsAddress()
        {
            var orderRepo = new Mock<IOrderRepository>();
            var productRepo = new Mock<IProductRepository>();
            var dispatchRepo = new Mock<IOrderDispatchRepository>();
            var signal = new Mock<IOrderDispatchSignal>();
            var uow = new Mock<IUnitOfWork>();

            uow.Setup(u => u.ExecuteInTransactionAsync(
                    It.IsAny<Func<CancellationToken, Task<OrderResponse>>>(),
                    It.IsAny<CancellationToken>()))
                .Returns((Func<CancellationToken, Task<OrderResponse>> action, CancellationToken ct) => action(ct));

            var now = DateTime.UtcNow;
            var product = new Product
            {
                Id = Guid.NewGuid(),
                OwnerId = Guid.NewGuid(),
                Title = "Moletom RUAZ",
                Category = ProductsCategory.Moletons,
                CreatedAt = now
            };
            product.SetPrice(280m);
            product.ReplaceSizes([("G", 5)], now);
            var sizeId = product.Sizes[0].Id;

            Order? savedOrder = null;

            productRepo
                .Setup(r => r.GetByIdsAsync(It.IsAny<IEnumerable<Guid>>(), It.IsAny<CancellationToken>()))
                .ReturnsAsync([product]);
            productRepo
                .Setup(r => r.TryDecreaseSizeStockAsync(product.Id, sizeId, 1, It.IsAny<CancellationToken>()))
                .ReturnsAsync(true);
            orderRepo
                .Setup(r => r.AddAsync(It.IsAny<Order>(), It.IsAny<CancellationToken>()))
                .Callback<Order, CancellationToken>((o, _) => savedOrder = o)
                .Returns(Task.CompletedTask);

            var sut = new OrderService(
                orderRepo.Object,
                productRepo.Object,
                dispatchRepo.Object,
                signal.Object,
                uow.Object);

            var result = await sut.CreateAsync(new CreateOrderRequest
            {
                Items = [new CreateOrderItemRequest { ProductId = product.Id, ProductSizeId = sizeId, Quantity = 1 }],
                ShippingAddress = new ShippingAddressRequest
                {
                    ZipCode = "01001-000",
                    Street = "Praça da Sé",
                    Number = "100",
                    Complement = "Apto 12",
                    Neighborhood = "Sé",
                    City = "São Paulo",
                    State = "sp"
                }
            }, Guid.NewGuid());

            Assert.NotNull(savedOrder?.ShippingAddress);
            Assert.Equal("01001000", savedOrder.ShippingAddress.ZipCode);
            Assert.Equal("SP", savedOrder.ShippingAddress.State);
            Assert.NotNull(result.ShippingAddress);
            Assert.Equal("Praça da Sé", result.ShippingAddress.Street);
            Assert.Equal("100", result.ShippingAddress.Number);
        }

        private sealed class StubHttpMessageHandler(Func<HttpRequestMessage, HttpResponseMessage> responder) : HttpMessageHandler
        {
            protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
            {
                return Task.FromResult(responder(request));
            }
        }
    }
}
