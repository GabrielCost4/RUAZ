using System.Diagnostics;
using RUAZ.Application.Contracts;
using RUAZ.Application.ExceptionsAPI;
using RUAZ.Application.Interfaces;
using RUAZ.Application.Observability;
using RUAZ.Domain.Entities;
using RUAZ.Domain.Enums;

namespace RUAZ.Application.Services
{
    public class OrderService(
        IOrderRepository orderRepository,
        IProductRepository productRepository,
        IOrderDispatchRepository orderDispatchRepository,
        IOrderDispatchSignal orderDispatchSignal,
        IUnitOfWork unitOfWork,
        RuazMetrics? metrics = null
    )
    {
        public async Task<OrderResponse> CreateAsync(
            CreateOrderRequest request,
            Guid userId,
            CancellationToken cancellationToken = default)
        {
            if (request is null || request.Items is null || request.Items.Count == 0)
            {
                throw new BadRequestException("O pedido deve conter ao menos um item.");
            }

            foreach (var item in request.Items)
            {
                if (item.ProductId == Guid.Empty)
                {
                    throw new BadRequestException("Identificador do produto inválido.");
                }

                if (item.ProductSizeId == Guid.Empty)
                {
                    throw new BadRequestException("Selecione um tamanho válido para o produto.");
                }

                if (item.Quantity <= 0)
                {
                    throw new BadRequestException("A quantidade de cada item deve ser maior que zero.");
                }
            }

            var consolidatedItems = request.Items
                .GroupBy(i => new { i.ProductId, i.ProductSizeId })
                .OrderBy(g => g.Key.ProductId)
                .ThenBy(g => g.Key.ProductSizeId)
                .Select(g => new
                {
                    g.Key.ProductId,
                    g.Key.ProductSizeId,
                    Quantity = g.Sum(i => i.Quantity)
                })
                .ToList();

            var productIds = consolidatedItems.Select(i => i.ProductId).Distinct().ToList();
            var startedAt = Stopwatch.GetTimestamp();

            OrderResponse response;
            try
            {
                response = await unitOfWork.ExecuteInTransactionAsync(async ct =>
                {
                    var products = await productRepository.GetByIdsAsync(productIds, ct);
                    var productsById = products.ToDictionary(p => p.Id);

                    foreach (var productId in productIds)
                    {
                        if (!productsById.TryGetValue(productId, out var existingProduct))
                        {
                            throw new NotFoundException($"Produto {productId} não encontrado.");
                        }

                        if (existingProduct.OwnerId == userId)
                        {
                            throw new ForbiddenException("Você não pode comprar seu próprio produto.");
                        }
                    }

                    var now = DateTime.UtcNow;
                    var order = new Order(userId, now);

                    if (request.ShippingAddress is not null)
                    {
                        try
                        {
                            order.SetShippingAddress(new ShippingAddress(
                                request.ShippingAddress.ZipCode,
                                request.ShippingAddress.Street,
                                request.ShippingAddress.Number,
                                request.ShippingAddress.Complement,
                                request.ShippingAddress.Neighborhood,
                                request.ShippingAddress.City,
                                request.ShippingAddress.State));
                        }
                        catch (ArgumentException ex)
                        {
                            throw new BadRequestException(ex.Message);
                        }
                    }

                    foreach (var item in consolidatedItems)
                    {
                        var product = productsById[item.ProductId];
                        var productSize = product.Sizes.FirstOrDefault(s => s.Id == item.ProductSizeId)
                            ?? throw new NotFoundException($"Tamanho não encontrado para o produto '{product.Title}'.");

                        var debited = await productRepository.TryDecreaseSizeStockAsync(
                            item.ProductId,
                            item.ProductSizeId,
                            item.Quantity,
                            ct);

                        if (!debited)
                        {
                            metrics?.RecordStockConflict();
                            throw new ConflictException(
                                $"Estoque insuficiente para o produto '{product.Title}' no tamanho '{productSize.Size}'.");
                        }

                        order.AddItem(
                            product.Id,
                            productSize.Id,
                            productSize.Size,
                            product.Title,
                            item.Quantity,
                            product.Price,
                            now);
                    }

                    await orderRepository.AddAsync(order, ct);
                    await orderDispatchRepository.AddAsync(new OrderDispatchItem(order.Id, now), ct);
                    return ToResponse(order);
                }, cancellationToken);
            }
            finally
            {
                metrics?.RecordOrderTransactionDuration("create", Stopwatch.GetElapsedTime(startedAt).TotalMilliseconds);
            }

            metrics?.RecordOrderCreated();
            orderDispatchSignal.Notify();
            return response;
        }

        public async Task<PagedResult<OrderResponse>> GetAllAsync(
            Guid userId,
            OrderFilterRequest filter,
            CancellationToken cancellationToken = default)
        {
            var page = filter.Page < 1 ? 1 : filter.Page;
            var pageSize = filter.PageSize switch
            {
                < 1 => 10,
                > 100 => 100,
                _ => filter.PageSize
            };

            var (items, totalCount) = await orderRepository.GetPagedByUserAsync(
                userId,
                page,
                pageSize,
                filter.Status,
                cancellationToken);

            return new PagedResult<OrderResponse>
            {
                Items = items.Select(ToResponse).ToList(),
                Page = page,
                PageSize = pageSize,
                TotalCount = totalCount
            };
        }

        public async Task<OrderResponse> GetByIdAsync(
            Guid id,
            Guid currentUserId,
            TypeActivity currentUserRole,
            CancellationToken cancellationToken = default)
        {
            var order = await orderRepository.GetByIdAsync(id, cancellationToken)
                ?? throw new NotFoundException("Pedido não encontrado.");

            EnsureAccess(order, currentUserId, currentUserRole, "Você não tem permissão para acessar este pedido.");
            return ToResponse(order);
        }

        public async Task<OrderResponse> CancelAsync(
            Guid id,
            Guid currentUserId,
            TypeActivity currentUserRole,
            CancellationToken cancellationToken = default)
        {
            var startedAt = Stopwatch.GetTimestamp();

            OrderResponse response;
            try
            {
                response = await unitOfWork.ExecuteInTransactionAsync(async ct =>
                {
                    var order = await orderRepository.GetByIdForUpdateAsync(id, ct)
                        ?? throw new NotFoundException("Pedido não encontrado.");

                    EnsureAccess(order, currentUserId, currentUserRole, "Você não tem permissão para cancelar este pedido.");

                    if (order.Status == StatusOrder.Cancelled)
                    {
                        throw new ConflictException("Este pedido já foi cancelado.");
                    }

                    order.Cancel(DateTime.UtcNow);

                    foreach (var item in order.Items.OrderBy(i => i.ProductId).ThenBy(i => i.ProductSizeId))
                    {
                        if (item.ProductSizeId.HasValue)
                        {
                            await productRepository.IncreaseSizeStockAsync(
                                item.ProductId,
                                item.ProductSizeId.Value,
                                item.Quantity,
                                ct);
                        }
                    }

                    await orderRepository.UpdateAsync(order, ct);
                    return ToResponse(order);
                }, cancellationToken);
            }
            finally
            {
                metrics?.RecordOrderTransactionDuration("cancel", Stopwatch.GetElapsedTime(startedAt).TotalMilliseconds);
            }

            metrics?.RecordOrderCancelled();
            return response;
        }

        private static void EnsureAccess(Order order, Guid currentUserId, TypeActivity currentUserRole, string errorMessage)
        {
            var isOwner = order.UserId == currentUserId;
            var isAdmin = currentUserRole == TypeActivity.Admin;

            if (!isOwner && !isAdmin)
            {
                throw new ForbiddenException(errorMessage);
            }
        }

        private static OrderResponse ToResponse(Order order)
        {
            return new OrderResponse
            {
                Id = order.Id,
                UserId = order.UserId,
                Status = order.Status,
                TotalAmount = order.TotalAmount,
                CreatedAt = order.CreatedAt,
                UpdatedAt = order.UpdatedAt,
                CancelledAt = order.CancelledAt,
                ShippingAddress = order.ShippingAddress is null
                    ? null
                    : new ShippingAddressResponse
                    {
                        ZipCode = order.ShippingAddress.ZipCode,
                        Street = order.ShippingAddress.Street,
                        Number = order.ShippingAddress.Number,
                        Complement = order.ShippingAddress.Complement,
                        Neighborhood = order.ShippingAddress.Neighborhood,
                        City = order.ShippingAddress.City,
                        State = order.ShippingAddress.State
                    },
                Items = order.Items.Select(item => new OrderItemResponse
                {
                    Id = item.Id,
                    ProductId = item.ProductId,
                    ProductSizeId = item.ProductSizeId,
                    Size = item.Size,
                    ProductTitle = item.ProductTitle,
                    Quantity = item.Quantity,
                    UnitPrice = item.UnitPrice,
                    Subtotal = item.Subtotal
                }).ToList()
            };
        }
    }
}
