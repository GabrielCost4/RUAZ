using FluentValidation;
using RUAZ.Application.Contracts;

namespace RUAZ.Application.Validators
{
    public class CreateOrderRequestValidator : AbstractValidator<CreateOrderRequest>
    {
        public CreateOrderRequestValidator()
        {
            RuleFor(x => x.Items)
                .NotEmpty().WithMessage("O pedido deve conter ao menos um item.")
                .Must(items => items is null || items.Count <= 50)
                .WithMessage("O pedido pode conter no máximo 50 itens.");

            RuleForEach(x => x.Items)
                .SetValidator(new CreateOrderItemRequestValidator());
        }
    }
}
