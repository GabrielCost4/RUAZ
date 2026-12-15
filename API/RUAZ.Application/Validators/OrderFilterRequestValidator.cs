using FluentValidation;
using RUAZ.Application.Contracts;

namespace RUAZ.Application.Validators
{
    public class OrderFilterRequestValidator : AbstractValidator<OrderFilterRequest>
    {
        public OrderFilterRequestValidator()
        {
            RuleFor(x => x.Status)
                .IsInEnum().WithMessage("O status informado no filtro é inválido.")
                .When(x => x.Status.HasValue);
        }
    }
}
