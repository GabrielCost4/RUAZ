using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using RUAZ.API.Authorization;
using RUAZ.API.Contracts;
using RUAZ.Application.Contracts;
using RUAZ.Application.Services;
using RUAZ.Domain.Catalog;
using RUAZ.Domain.Enums;

namespace RUAZ.API.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    [Authorize(Policy = AuthPolicies.User)]
    public class ProductsController(
        ProductService productService,
        ProductReportService productReportService
    ) : SocialControllerBase
    {
        [HttpGet]
        public async Task<ActionResult<PagedResult<ProductResponse>>> GetAll(
            [FromQuery] ProductFilterRequest filter,
            CancellationToken cancellationToken)
        {
            var result = await productService.GetAllAsync(filter, cancellationToken);
            return Ok(result);
        }

        [HttpGet("categories/{category}/sizes")]
        public ActionResult<IReadOnlyList<string>> GetCategorySizes(ProductsCategory category)
        {
            if (!Enum.IsDefined(category))
            {
                return BadRequest("Categoria inválida.");
            }

            return Ok(ProductSizeCatalog.GetAllowedSizes(category));
        }

        [HttpGet("{id:guid}")]
        public async Task<ActionResult<ProductResponse>> GetById(Guid id, CancellationToken cancellationToken)
        {
            var result = await productService.GetByIdAsync(id, cancellationToken);
            return Ok(result);
        }

        [HttpPost]
        [RequestSizeLimit(5 * 1024 * 1024)]
        public async Task<ActionResult<ProductResponse>> Create(
            [FromForm] CreateProductFormRequest request,
            CancellationToken cancellationToken)
        {
            var created = await productService.CreateAsync(request, UserId, cancellationToken: cancellationToken);
            return CreatedAtAction(nameof(GetById), new { id = created.Id }, created);
        }

        [HttpPut("{id:guid}")]
        public async Task<ActionResult<ProductResponse>> Update(
            Guid id,
            UpdateProductRequest request,
            CancellationToken cancellationToken)
        {
            var updated = await productService.UpdateAsync(id, request, UserId, cancellationToken);
            return Ok(updated);
        }

        [HttpDelete("{id:guid}")]
        public async Task<IActionResult> Delete(Guid id, CancellationToken cancellationToken)
        {
            await productService.DeleteAsync(id, UserId, UserRole, cancellationToken);
            return NoContent();
        }

        [HttpPost("{id:guid}/report")]
        public async Task<ActionResult<ProductReportResponse>> Report(
            Guid id,
            CreateProductReportRequest request,
            CancellationToken cancellationToken)
        {
            var created = await productReportService.CreateAsync(
                id,
                request,
                UserId,
                UserRole,
                cancellationToken);
            return StatusCode(StatusCodes.Status201Created, created);
        }
    }
}
