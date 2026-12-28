using Mapster;
using RUAZ.Application.Contracts;
using RUAZ.Application.ExceptionsAPI;
using RUAZ.Application.Interfaces;
using RUAZ.Domain.Entities;
using RUAZ.Domain.Enums;

namespace RUAZ.Application.Services
{
    public class ProductService(
        IProductRepository productRepository
    )
    {
        public async Task<ProductResponse> CreateAsync(
            CreateProductRequest request,
            Guid ownerId,
            string? imageUrl = null,
            CancellationToken cancellationToken = default)
        {
            var now = DateTime.UtcNow;
            var product = new Product
            {
                Id = Guid.NewGuid(),
                Title = request.Title.Trim(),
                Description = request.Description?.Trim() ?? string.Empty,
                Category = request.Category,
                ImageUrl = imageUrl,
                OwnerId = ownerId,
                CreatedAt = now
            };

            product.SetPrice(request.Price);

            try
            {
                product.ReplaceSizes(
                    request.Sizes.Select(s => (s.Size, s.Stock)),
                    now);
            }
            catch (ArgumentException ex)
            {
                throw new BadRequestException(ex.Message);
            }

            await productRepository.AddAsync(product, cancellationToken);
            return product.Adapt<ProductResponse>();
        }

        public async Task<PagedResult<ProductResponse>> GetAllAsync(
            ProductFilterRequest filter,
            CancellationToken cancellationToken = default)
        {
            var page = filter.Page < 1 ? 1 : filter.Page;
            var pageSize = filter.PageSize switch
            {
                < 1 => 10,
                > 100 => 100,
                _ => filter.PageSize
            };

            var search = string.IsNullOrWhiteSpace(filter.Search) ? null : filter.Search.Trim();

            var (items, totalCount) = await productRepository.GetPagedAsync(
                page,
                pageSize,
                filter.Category,
                filter.Status,
                search,
                cancellationToken);

            return new PagedResult<ProductResponse>
            {
                Items = items.Adapt<List<ProductResponse>>(),
                Page = page,
                PageSize = pageSize,
                TotalCount = totalCount
            };
        }

        public async Task<ProductResponse> GetByIdAsync(Guid id, CancellationToken cancellationToken = default)
        {
            var product = await productRepository.GetByIdAsNoTrackingAsync(id, cancellationToken);

            if (product is null)
            {
                throw new NotFoundException("Produto não encontrado!");
            }

            return product.Adapt<ProductResponse>();
        }

        public async Task<ProductResponse> UpdateAsync(
            Guid id,
            UpdateProductRequest request,
            Guid currentUserId,
            CancellationToken cancellationToken = default)
        {
            var product = await GetExistingProductAsync(id, cancellationToken);

            if (product.OwnerId != currentUserId)
            {
                throw new ForbiddenException("Apenas o criador do produto pode editá-lo.");
            }

            var now = DateTime.UtcNow;
            product.Title = request.Title.Trim();
            product.Description = request.Description?.Trim() ?? string.Empty;
            product.Category = request.Category;
            if (request.ImageUrl is not null)
            {
                product.ImageUrl = request.ImageUrl;
            }
            product.SetPrice(request.Price);

            try
            {
                product.ReplaceSizes(
                    request.Sizes.Select(s => (s.Size, s.Stock)),
                    now);
            }
            catch (ArgumentException ex)
            {
                throw new BadRequestException(ex.Message);
            }

            product.UpdatedAt = now;

            await productRepository.UpdateAsync(product, cancellationToken);
            return product.Adapt<ProductResponse>();
        }

        public async Task DeleteAsync(
            Guid id,
            Guid currentUserId,
            TypeActivity currentUserRole,
            CancellationToken cancellationToken = default)
        {
            var product = await GetExistingProductAsync(id, cancellationToken);

            var isOwner = product.OwnerId == currentUserId;
            var isAdmin = currentUserRole == TypeActivity.Admin;

            if (!isOwner && !isAdmin)
            {
                throw new ForbiddenException("Você não tem permissão para excluir este produto.");
            }

            await productRepository.DeleteAsync(product, cancellationToken);
        }

        private async Task<Product> GetExistingProductAsync(Guid id, CancellationToken cancellationToken)
        {
            var product = await productRepository.GetByIdAsync(id, cancellationToken);

            if (product is null)
            {
                throw new NotFoundException("Produto não encontrado!");
            }

            return product;
        }
    }
}
