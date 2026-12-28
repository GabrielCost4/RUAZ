using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using RUAZ.Domain.Base;
using RUAZ.Domain.Enums;

namespace RUAZ.Domain.Entities
{
    public class User : EntityBase
    {
        public string Name { get; set; } = string.Empty;
        public string NameNormalized { get; set; } = string.Empty;
        public string Email { get; set; } = string.Empty;
        public string PasswordHash { get; set; } = string.Empty;
        public string Bio { get; set; } = string.Empty;
        public TypeActivity TypeActivity { get; set; } = TypeActivity.User;
        public List<Product>? ProductsOfSell { get; set; } = [];
        public byte[]? Avatar { get; set; } = null;

    }
}