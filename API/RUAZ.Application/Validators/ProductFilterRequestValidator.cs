using FluentValidation;
using RUAZ.Application.Contracts;

namespace RUAZ.Application.Validators
{
    public class ProductFilterRequestValidator : AbstractValidator<ProductFilterRequest>
    {
        public ProductFilterRequestValidator()
        {
            RuleFor(x => x.Category)
                .IsInEnum().WithMessage("A categoria informada no filtro é inválida.")
                .When(x => x.Category.HasValue);

            RuleFor(x => x.Status)
                .IsInEnum().WithMessage("O status informado no filtro é inválido.")
                .When(x => x.Status.HasValue);

            RuleFor(x => x.Search)
                .MaximumLength(120).WithMessage("O termo de pesquisa deve ter no máximo 120 caracteres.")
                .When(x => !string.IsNullOrWhiteSpace(x.Search));
        }
    }
}
