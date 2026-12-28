using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

namespace RUAZ.Application.Contracts
{
    public record UpdateProfileRequest(string? Name, string? Bio, string? Email );

}