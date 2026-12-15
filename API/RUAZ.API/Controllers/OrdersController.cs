using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using RUAZ.API.Authorization;
using RUAZ.Application.Contracts;
using RUAZ.Application.Services;

namespace RUAZ.API.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    [Authorize(Policy = AuthPolicies.User)]
    public class OrdersController(
        OrderService orderService
    ) : SocialControllerBase
    {
        [HttpPost]
        public async Task<ActionResult<OrderResponse>> Create(
            CreateOrderRequest request,
            CancellationToken cancellationToken)
        {
            var created = await orderService.CreateAsync(request, UserId, cancellationToken);
            return CreatedAtAction(nameof(GetById), new { id = created.Id }, created);
        }

        [HttpGet]
        public async Task<ActionResult<PagedResult<OrderResponse>>> GetAll(
            [FromQuery] OrderFilterRequest filter,
            CancellationToken cancellationToken)
        {
            var result = await orderService.GetAllAsync(UserId, filter, cancellationToken);
            return Ok(result);
        }

        [HttpGet("{id:guid}")]
        public async Task<ActionResult<OrderResponse>> GetById(
            Guid id,
            CancellationToken cancellationToken)
        {
            var result = await orderService.GetByIdAsync(id, UserId, UserRole, cancellationToken);
            return Ok(result);
        }

        [HttpPost("{id:guid}/cancel")]
        public async Task<ActionResult<OrderResponse>> Cancel(
            Guid id,
            CancellationToken cancellationToken)
        {
            var cancelled = await orderService.CancelAsync(id, UserId, UserRole, cancellationToken);
            return Ok(cancelled);
        }
    }
}
