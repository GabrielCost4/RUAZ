using FluentValidation;
using RUAZ.Application.Contracts;

namespace RUAZ.Application.Validators
{
    public class CreateProductRequestValidator : AbstractValidator<CreateProductRequest>
    {
        public CreateProductRequestValidator()
        {
            RuleFor(x => x.Title)
                .NotEmpty().WithMessage("O título do produto é obrigatório.")
                .Length(2, 120).WithMessage("O título do produto deve ter entre 2 e 120 caracteres.");

            RuleFor(x => x.Description)
                .MaximumLength(1000).WithMessage("A descrição do produto deve ter no máximo 1000 caracteres.");

            RuleFor(x => x.Price)
                .GreaterThanOrEqualTo(0).WithMessage("O preço do produto não pode ser negativo.");

            RuleFor(x => x.Stock)
                .GreaterThanOrEqualTo(0).WithMessage("O estoque do produto não pode ser negativo.");

            RuleFor(x => x.Category)
                .IsInEnum().WithMessage("A categoria do produto é inválida.");
        }
    }
}
