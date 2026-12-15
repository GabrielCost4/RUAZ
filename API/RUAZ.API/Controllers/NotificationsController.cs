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
    public class NotificationsController(
        NotificationService notificationService
    ) : SocialControllerBase
    {
        [HttpGet]
        public async Task<ActionResult<PagedResult<NotificationResponse>>> GetAll(
            [FromQuery] NotificationFilterRequest filter,
            CancellationToken cancellationToken)
        {
            var result = await notificationService.GetAllAsync(UserId, filter, cancellationToken);
            return Ok(result);
        }

        [HttpPatch("{id:guid}/read")]
        public async Task<IActionResult> MarkAsRead(
            Guid id,
            CancellationToken cancellationToken)
        {
            await notificationService.MarkAsReadAsync(id, UserId, cancellationToken);
            return NoContent();
        }

        [HttpPatch("read-all")]
        public async Task<IActionResult> MarkAllAsRead(CancellationToken cancellationToken)
        {
            await notificationService.MarkAllAsReadAsync(UserId, cancellationToken);
            return NoContent();
        }
    }
}
