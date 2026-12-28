using FluentValidation;
using RUAZ.Application.Contracts;

namespace RUAZ.Application.Validators
{
    public class CreateProductReportRequestValidator : AbstractValidator<CreateProductReportRequest>
    {
        public CreateProductReportRequestValidator()
        {
            RuleFor(x => x.Reason)
                .IsInEnum().WithMessage("O motivo da denúncia é inválido.");

            RuleFor(x => x.Details)
                .MaximumLength(500).WithMessage("Os detalhes da denúncia devem ter no máximo 500 caracteres.")
                .When(x => x.Details is not null);
        }
    }
}
