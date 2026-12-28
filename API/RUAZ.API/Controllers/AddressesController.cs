using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using RUAZ.API.Authorization;
using RUAZ.Application.Contracts;
using RUAZ.Application.ExceptionsAPI;
using RUAZ.Application.Interfaces;

namespace RUAZ.API.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    [Authorize(Policy = AuthPolicies.User)]
    public class AddressesController(
        ICepLookupService cepLookupService
    ) : SocialControllerBase
    {
        [HttpGet("cep/{cep}")]
        public async Task<ActionResult<CepAddressResponse>> GetByCep(
            string cep,
            CancellationToken cancellationToken)
        {
            var address = await cepLookupService.GetByCepAsync(cep, cancellationToken)
                ?? throw new NotFoundException("CEP não encontrado.");

            return Ok(address);
        }
    }
}
