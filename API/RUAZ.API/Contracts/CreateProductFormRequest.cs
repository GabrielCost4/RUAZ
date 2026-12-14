using RUAZ.Application.Contracts;

namespace RUAZ.API.Contracts
{
    public class CreateProductFormRequest : CreateProductRequest
    {
        public IFormFile? Image { get; set; }
    }
}