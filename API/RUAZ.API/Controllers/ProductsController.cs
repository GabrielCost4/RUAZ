using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using RUAZ.API.Authorization;
using RUAZ.API.Contracts;
using RUAZ.Application.Contracts;
using RUAZ.Application.Services;

namespace RUAZ.API.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    [Authorize(Policy = AuthPolicies.User)]
    public class ProductsController(
        ProductService productService
    ) : SocialControllerBase
    {
        [HttpGet]
        public async Task<ActionResult<PagedResult<ProductResponse>>> GetAll([FromQuery] ProductFilterRequest filter)
        {
            var result = await productService.GetAllAsync(filter);
            return Ok(result);
        }

        [HttpGet("{id:guid}")]
        public async Task<ActionResult<ProductResponse>> GetById(Guid id)
        {
            var result = await productService.GetByIdAsync(id);
            return Ok(result);
        }

        [HttpPost]
        public async Task<ActionResult<ProductResponse>> Create([FromForm] CreateProductFormRequest request)
        {
            var created = await productService.CreateAsync(request, UserId);
            return CreatedAtAction(nameof(GetById), new { id = created.Id }, created);
        }

        [HttpPut("{id:guid}")]
        public async Task<ActionResult<ProductResponse>> Update(Guid id, UpdateProductRequest request)
        {
            var updated = await productService.UpdateAsync(id, request, UserId);
            return Ok(updated);
        }

        [HttpDelete("{id:guid}")]
        public async Task<IActionResult> Delete(Guid id)
        {
            await productService.DeleteAsync(id, UserId, UserRole);
            return NoContent();
        }
    }
}
