using FluentValidation;
using RUAZ.Application.Contracts;
using RUAZ.Domain.Catalog;

namespace RUAZ.Application.Validators
{
    public class UpdateProductRequestValidator : AbstractValidator<UpdateProductRequest>
    {
        public UpdateProductRequestValidator()
        {
            RuleFor(x => x.Title)
                .NotEmpty().WithMessage("O título do produto é obrigatório.")
                .Length(2, 120).WithMessage("O título do produto deve ter entre 2 e 120 caracteres.");

            RuleFor(x => x.Description)
                .MaximumLength(1000).WithMessage("A descrição do produto deve ter no máximo 1000 caracteres.");

            RuleFor(x => x.Price)
                .GreaterThanOrEqualTo(0).WithMessage("O preço do produto não pode ser negativo.");

            RuleFor(x => x.Category)
                .IsInEnum().WithMessage("A categoria do produto é inválida.");

            RuleFor(x => x.Sizes)
                .NotEmpty().WithMessage("Informe ao menos um tamanho para o produto.");

            RuleForEach(x => x.Sizes).ChildRules(size =>
            {
                size.RuleFor(s => s.Size)
                    .NotEmpty().WithMessage("O nome do tamanho é obrigatório.");

                size.RuleFor(s => s.Stock)
                    .GreaterThanOrEqualTo(0).WithMessage("O estoque do tamanho não pode ser negativo.");
            });

            RuleFor(x => x)
                .Must(x => x.Sizes.All(s => ProductSizeCatalog.IsValidSize(x.Category, s.Size)))
                .WithName("Sizes")
                .WithMessage("Um ou mais tamanhos informados não pertencem à grade da categoria selecionada.")
                .When(x => x.Sizes is { Count: > 0 } && Enum.IsDefined(x.Category));

            RuleFor(x => x.Sizes)
                .Must(sizes => sizes
                    .Select(s => s.Size?.Trim() ?? string.Empty)
                    .Distinct(StringComparer.OrdinalIgnoreCase)
                    .Count() == sizes.Count)
                .WithMessage("Não informe tamanhos duplicados no mesmo produto.")
                .When(x => x.Sizes is { Count: > 0 });

            RuleFor(x => x.ImageUrl)
                .MaximumLength(500).WithMessage("A URL da imagem deve ter no máximo 500 caracteres.")
                .When(x => x.ImageUrl is not null);
        }
    }
}
