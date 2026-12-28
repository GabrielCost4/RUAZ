using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using RUAZ.API.Authorization;
using RUAZ.Application.Contracts;
using RUAZ.Application.Services;

namespace RUAZ.API.Controllers
{
    [ApiController]
    [Route("api/admin/reports")]
    [Authorize(Policy = AuthPolicies.Admin)]
    public class AdminReportsController(
        ProductReportService productReportService
    ) : SocialControllerBase
    {
        [HttpGet]
        public async Task<ActionResult<PagedResult<ProductReportResponse>>> GetAll(
            [FromQuery] ProductReportFilterRequest filter,
            CancellationToken cancellationToken)
        {
            var result = await productReportService.GetAllAsync(filter, cancellationToken);
            return Ok(result);
        }

        [HttpPatch("{id:guid}/dismiss")]
        public async Task<ActionResult<ProductReportResponse>> Dismiss(
            Guid id,
            CancellationToken cancellationToken)
        {
            var result = await productReportService.DismissAsync(id, UserId, cancellationToken);
            return Ok(result);
        }

        [HttpPatch("{id:guid}/resolve-delete-product")]
        public async Task<ActionResult<ProductReportResponse>> ResolveAndDeleteProduct(
            Guid id,
            CancellationToken cancellationToken)
        {
            var result = await productReportService.ResolveAndDeleteProductAsync(id, UserId, cancellationToken);
            return Ok(result);
        }
    }
}
