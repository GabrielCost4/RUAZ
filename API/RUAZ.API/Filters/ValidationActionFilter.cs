using System.Collections.Concurrent;
using FluentValidation;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;

namespace RUAZ.API.Filters
{
    public class ValidationActionFilter : IAsyncActionFilter
    {
        private static readonly ConcurrentDictionary<Type, Type> ValidatorTypeCache = new();

        public async Task OnActionExecutionAsync(
            ActionExecutingContext context,
            ActionExecutionDelegate next)
        {
            List<(string PropertyName, string ErrorMessage)>? failures = null;

            foreach (var argument in context.ActionArguments.Values)
            {
                if (argument is null)
                {
                    continue;
                }

                var validator = ResolveValidator(context.HttpContext.RequestServices, argument.GetType());
                if (validator is null)
                {
                    continue;
                }

                var validationContext = new ValidationContext<object>(argument);
                var result = await validator.ValidateAsync(validationContext, context.HttpContext.RequestAborted);

                if (!result.IsValid)
                {
                    failures ??= [];

                    foreach (var error in result.Errors)
                    {
                        failures.Add((error.PropertyName, error.ErrorMessage));
                    }
                }
            }

            if (failures is { Count: > 0 })
            {
                var errors = failures
                    .GroupBy(f => f.PropertyName)
                    .ToDictionary(
                        g => g.Key,
                        g => g.Select(x => x.ErrorMessage).Distinct().ToArray());

                var problem = new ValidationProblemDetails(errors)
                {
                    Title = "Erro de validação",
                    Status = StatusCodes.Status400BadRequest,
                    Instance = context.HttpContext.Request.Path
                };

                context.Result = new BadRequestObjectResult(problem);
                return;
            }

            await next();
        }

        private static IValidator? ResolveValidator(IServiceProvider services, Type argumentType)
        {
            var currentType = argumentType;

            while (currentType is not null && currentType != typeof(object))
            {
                var validatorType = ValidatorTypeCache.GetOrAdd(
                    currentType,
                    static type => typeof(IValidator<>).MakeGenericType(type));

                if (services.GetService(validatorType) is IValidator validator)
                {
                    return validator;
                }

                currentType = currentType.BaseType;
            }

            return null;
        }
    }
}
