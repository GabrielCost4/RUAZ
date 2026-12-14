using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using RUAZ.API.Authorization;
using RUAZ.Application.Contracts;
using RUAZ.Application.ExceptionsAPI;
using RUAZ.Application.Services;
using RUAZ.Domain.Enums;

namespace RUAZ.API.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    [Authorize(Policy = AuthPolicies.User)]
    public class OrdersController(
        OrderService orderService
    ) : ControllerBase
    {
        [HttpPost]
        public async Task<ActionResult<OrderResponse>> Create(
            CreateOrderRequest request,
            CancellationToken cancellationToken)
        {
            var userId = GetCurrentUserId();
            var created = await orderService.CreateAsync(request, userId, cancellationToken);
            return CreatedAtAction(nameof(GetById), new { id = created.Id }, created);
        }

        [HttpGet]
        public async Task<ActionResult<PagedResult<OrderResponse>>> GetAll(
            [FromQuery] OrderFilterRequest filter,
            CancellationToken cancellationToken)
        {
            var userId = GetCurrentUserId();
            var result = await orderService.GetAllAsync(userId, filter, cancellationToken);
            return Ok(result);
        }

        [HttpGet("{id:guid}")]
        public async Task<ActionResult<OrderResponse>> GetById(
            Guid id,
            CancellationToken cancellationToken)
        {
            var userId = GetCurrentUserId();
            var userRole = GetCurrentUserTypeActivity();
            var result = await orderService.GetByIdAsync(id, userId, userRole, cancellationToken);
            return Ok(result);
        }

        [HttpPost("{id:guid}/cancel")]
        public async Task<ActionResult<OrderResponse>> Cancel(
            Guid id,
            CancellationToken cancellationToken)
        {
            var userId = GetCurrentUserId();
            var userRole = GetCurrentUserTypeActivity();
            var cancelled = await orderService.CancelAsync(id, userId, userRole, cancellationToken);
            return Ok(cancelled);
        }

        private Guid GetCurrentUserId()
        {
            var rawId = User.FindFirstValue(ClaimTypes.NameIdentifier)
                ?? User.FindFirstValue(JwtRegisteredClaimNames.Sub);

            if (!Guid.TryParse(rawId, out var userId))
            {
                throw new UnauthorizedException("Identificador do usuário ausente ou inválido no token.");
            }

            return userId;
        }

        private TypeActivity GetCurrentUserTypeActivity()
        {
            var rawRole = User.FindFirstValue("type_activity")
                ?? User.FindFirstValue(ClaimTypes.Role);

            if (!Enum.TryParse<TypeActivity>(rawRole, out var typeActivity))
            {
                throw new UnauthorizedException("Tipo de atividade ausente ou inválido no token.");
            }

            return typeActivity;
        }
    }
}
