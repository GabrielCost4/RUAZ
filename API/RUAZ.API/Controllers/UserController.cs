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
    public class UserController(
        UserService userService
    ) : SocialControllerBase
    {
        [HttpGet]
        public async Task<ActionResult<UserProfileResponse>> GetProfileAsync(CancellationToken cancellationToken)
        {
            var result = await userService.GetProfileAsync(UserId, cancellationToken);
            return Ok(result);
        }

        [HttpGet("products")]
        public async Task<ActionResult<PagedResult<ProductResponse>>> GetMyProductsAsync(
            [FromQuery] int page = 1,
            [FromQuery] int pageSize = 8,
            CancellationToken cancellationToken = default)
        {
            var result = await userService.GetMyProductsAsync(UserId, page, pageSize, cancellationToken);
            return Ok(result);
        }

        [HttpPut]
        public async Task<UpdateProfileResponse> UpdateProfileAsync(UpdateProfileRequest request)
        {
            var result = await userService.UpdateProfileAsync(request, UserId);

            return result;
        }
    }
}