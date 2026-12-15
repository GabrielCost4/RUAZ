using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using Microsoft.AspNetCore.Mvc;
using RUAZ.Application.ExceptionsAPI;
using RUAZ.Domain.Enums;

namespace RUAZ.API.Controllers
{
    public abstract class SocialControllerBase : ControllerBase
    {
        protected Guid UserId
        {
            get
            {
                var rawId = User.FindFirstValue(ClaimTypes.NameIdentifier)
                    ?? User.FindFirstValue(JwtRegisteredClaimNames.Sub);

                if (!Guid.TryParse(rawId, out var userId))
                {
                    throw new UnauthorizedException("Identificador do usuário ausente ou inválido no token.");
                }

                return userId;
            }
        }

        protected TypeActivity UserRole
        {
            get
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
}
