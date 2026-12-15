using FluentValidation;
using RUAZ.Application.Contracts;
using RUAZ.Domain.Enums;

namespace RUAZ.Application.Validators
{
    public class RegisterRequestValidator : AbstractValidator<RegisterRequest>
    {
        public RegisterRequestValidator()
        {
            RuleFor(x => x.Name)
                .NotEmpty().WithMessage("O nome é obrigatório.")
                .Length(2, 100).WithMessage("O nome deve ter entre 2 e 100 caracteres.");

            RuleFor(x => x.Email)
                .NotEmpty().WithMessage("O e-mail é obrigatório.")
                .EmailAddress().WithMessage("O e-mail informado é inválido.")
                .MaximumLength(254).WithMessage("O e-mail deve ter no máximo 254 caracteres.");

            RuleFor(x => x.Password)
                .NotEmpty().WithMessage("A senha é obrigatória.")
                .Length(8, 128).WithMessage("A senha deve ter entre 8 e 128 caracteres.")
                .Must(HasLetter).WithMessage("A senha deve conter ao menos uma letra.")
                .Must(HasDigit).WithMessage("A senha deve conter ao menos um número.")
                .Must(HasSpecialCharacter).WithMessage("A senha deve conter ao menos um caractere especial.");

            RuleFor(x => x.TypeActivity)
                .Must(type => type is TypeActivity.User or TypeActivity.Store)
                .WithMessage("Tipo de atividade inválido para cadastro.");
        }

        private static bool HasLetter(string? password) =>
            !string.IsNullOrEmpty(password) && password.Any(char.IsLetter);

        private static bool HasDigit(string? password) =>
            !string.IsNullOrEmpty(password) && password.Any(char.IsDigit);

        private static bool HasSpecialCharacter(string? password) =>
            !string.IsNullOrEmpty(password) && password.Any(c => char.IsSymbol(c) || char.IsPunctuation(c));
    }
}
