using FluentValidation;
using RUAZ.Application.Contracts;

namespace RUAZ.Application.Validators
{
    public class CreateOrderItemRequestValidator : AbstractValidator<CreateOrderItemRequest>
    {
        public CreateOrderItemRequestValidator()
        {
            RuleFor(x => x.ProductId)
                .NotEmpty().WithMessage("Identificador do produto inválido.");

            RuleFor(x => x.ProductSizeId)
                .NotEmpty().WithMessage("Selecione um tamanho válido para o produto.");

            RuleFor(x => x.Quantity)
                .InclusiveBetween(1, 1000).WithMessage("A quantidade de cada item deve estar entre 1 e 1000.");
        }
    }
}
