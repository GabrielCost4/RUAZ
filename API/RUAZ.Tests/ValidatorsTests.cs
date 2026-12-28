using FluentValidation;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Abstractions;
using Microsoft.AspNetCore.Mvc.Filters;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.DependencyInjection;
using RUAZ.API.Contracts;
using RUAZ.API.Filters;
using RUAZ.Application.Contracts;
using RUAZ.Application.Validators;
using RUAZ.Domain.Enums;

namespace RUAZ.Tests
{
    public class ValidatorsTests
    {
        [Fact]
        public void RegisterValidator_ValidRequest_Passes()
        {
            var validator = new RegisterRequestValidator();
            var request = new RegisterRequest
            {
                Name = "Gabriel Costa",
                Email = "gabriel@ruaz.dev",
                Password = "Senha@123",
                TypeActivity = TypeActivity.User
            };

            var result = validator.Validate(request);

            Assert.True(result.IsValid);
        }

        [Fact]
        public void RegisterValidator_InvalidFields_Fails()
        {
            var validator = new RegisterRequestValidator();
            var request = new RegisterRequest
            {
                Name = "A",
                Email = "email-invalido",
                Password = "fraca",
                TypeActivity = TypeActivity.Admin
            };

            var result = validator.Validate(request);

            Assert.False(result.IsValid);
            Assert.Contains(result.Errors, e => e.PropertyName == nameof(RegisterRequest.Name));
            Assert.Contains(result.Errors, e => e.PropertyName == nameof(RegisterRequest.Email));
            Assert.Contains(result.Errors, e => e.PropertyName == nameof(RegisterRequest.Password));
            Assert.Contains(result.Errors, e => e.PropertyName == nameof(RegisterRequest.TypeActivity));
        }

        [Fact]
        public void RegisterValidator_StringLengthsAboveLimit_Fails()
        {
            var validator = new RegisterRequestValidator();
            var request = new RegisterRequest
            {
                Name = new string('a', 101),
                Email = new string('a', 250) + "@a.com",
                Password = new string('A', 127) + "1!",
                TypeActivity = TypeActivity.Store
            };

            var result = validator.Validate(request);

            Assert.False(result.IsValid);
            Assert.Contains(result.Errors, e => e.PropertyName == nameof(RegisterRequest.Name));
            Assert.Contains(result.Errors, e => e.PropertyName == nameof(RegisterRequest.Email));
            Assert.Contains(result.Errors, e => e.PropertyName == nameof(RegisterRequest.Password));
        }

        [Fact]
        public void LoginValidator_ValidRequest_Passes()
        {
            var validator = new LoginRequestValidator();
            var result = validator.Validate(new LoginRequest
            {
                Email = "user@ruaz.dev",
                Password = "Password@1"
            });

            Assert.True(result.IsValid);
        }

        [Fact]
        public void LoginValidator_InvalidEmailAndEmptyPassword_Fails()
        {
            var validator = new LoginRequestValidator();
            var result = validator.Validate(new LoginRequest
            {
                Email = "sem-arroba",
                Password = ""
            });

            Assert.False(result.IsValid);
            Assert.Contains(result.Errors, e => e.PropertyName == nameof(LoginRequest.Email));
            Assert.Contains(result.Errors, e => e.PropertyName == nameof(LoginRequest.Password));
        }

        [Fact]
        public void CreateProductValidator_ValidRequest_Passes()
        {
            var validator = new CreateProductRequestValidator();
            var result = validator.Validate(new CreateProductRequest
            {
                Title = "Tênis Street",
                Description = "Edição limitada",
                Price = 299.90m,
                Category = ProductsCategory.Tenis,
                Sizes = [new ProductSizeRequest { Size = "40", Stock = 10 }]
            });

            Assert.True(result.IsValid);
        }

        [Fact]
        public void CreateProductValidator_InvalidValuesAndLimits_Fails()
        {
            var validator = new CreateProductRequestValidator();
            var result = validator.Validate(new CreateProductRequest
            {
                Title = "A",
                Description = new string('x', 1001),
                Price = -1m,
                Category = (ProductsCategory)999,
                Sizes = []
            });

            Assert.False(result.IsValid);
            Assert.Contains(result.Errors, e => e.PropertyName == nameof(CreateProductRequest.Title));
            Assert.Contains(result.Errors, e => e.PropertyName == nameof(CreateProductRequest.Description));
            Assert.Contains(result.Errors, e => e.PropertyName == nameof(CreateProductRequest.Price));
            Assert.Contains(result.Errors, e => e.PropertyName == nameof(CreateProductRequest.Sizes));
            Assert.Contains(result.Errors, e => e.PropertyName == nameof(CreateProductRequest.Category));
        }

        [Fact]
        public void UpdateProductValidator_ImageUrlExceedingLimit_Fails()
        {
            var validator = new UpdateProductRequestValidator();
            var result = validator.Validate(new UpdateProductRequest
            {
                Title = "Camiseta",
                Description = "Algodão",
                Price = 99m,
                Category = ProductsCategory.Camisetas,
                Sizes = [new ProductSizeRequest { Size = "M", Stock = 5 }],
                ImageUrl = new string('u', 501)
            });

            Assert.False(result.IsValid);
            Assert.Contains(result.Errors, e => e.PropertyName == nameof(UpdateProductRequest.ImageUrl));
        }

        [Fact]
        public void CreateOrderValidator_ValidItems_Passes()
        {
            var validator = new CreateOrderRequestValidator();
            var result = validator.Validate(new CreateOrderRequest
            {
                Items =
                [
                    new CreateOrderItemRequest { ProductId = Guid.NewGuid(), ProductSizeId = Guid.NewGuid(), Quantity = 2 }
                ]
            });

            Assert.True(result.IsValid);
        }

        [Fact]
        public void CreateOrderValidator_EmptyOrInvalidItemOrOverLimit_Fails()
        {
            var validator = new CreateOrderRequestValidator();

            var emptyResult = validator.Validate(new CreateOrderRequest { Items = [] });
            Assert.False(emptyResult.IsValid);

            var invalidItemResult = validator.Validate(new CreateOrderRequest
            {
                Items = [new CreateOrderItemRequest { ProductId = Guid.Empty, ProductSizeId = Guid.Empty, Quantity = 0 }]
            });
            Assert.False(invalidItemResult.IsValid);
            Assert.Contains(invalidItemResult.Errors, e => e.PropertyName.Contains(nameof(CreateOrderItemRequest.ProductId)));
            Assert.Contains(invalidItemResult.Errors, e => e.PropertyName.Contains(nameof(CreateOrderItemRequest.ProductSizeId)));
            Assert.Contains(invalidItemResult.Errors, e => e.PropertyName.Contains(nameof(CreateOrderItemRequest.Quantity)));

            var overLimitItems = Enumerable.Range(0, 51)
                .Select(_ => new CreateOrderItemRequest { ProductId = Guid.NewGuid(), ProductSizeId = Guid.NewGuid(), Quantity = 1 })
                .ToList();
            var overLimitResult = validator.Validate(new CreateOrderRequest { Items = overLimitItems });
            Assert.False(overLimitResult.IsValid);
        }

        [Fact]
        public void FilterValidators_InvalidEnums_Fail()
        {
            var productFilterValidator = new ProductFilterRequestValidator();
            var orderFilterValidator = new OrderFilterRequestValidator();

            Assert.True(productFilterValidator.Validate(new ProductFilterRequest()).IsValid);
            Assert.True(orderFilterValidator.Validate(new OrderFilterRequest()).IsValid);

            var invalidProductFilter = productFilterValidator.Validate(new ProductFilterRequest
            {
                Category = (ProductsCategory)999,
                Status = (StatusProduct)999
            });
            Assert.False(invalidProductFilter.IsValid);

            var invalidOrderFilter = orderFilterValidator.Validate(new OrderFilterRequest
            {
                Status = (StatusOrder)999
            });
            Assert.False(invalidOrderFilter.IsValid);
        }

        [Fact]
        public async Task ValidationActionFilter_InvalidInheritedFormRequest_ReturnsBadRequestAndSkipsAction()
        {
            var services = new ServiceCollection();
            services.AddValidatorsFromAssemblyContaining<RegisterRequestValidator>();
            var provider = services.BuildServiceProvider();

            var httpContext = new DefaultHttpContext { RequestServices = provider };
            httpContext.Request.Path = "/api/Products";

            var actionContext = new ActionContext(httpContext, new RouteData(), new ActionDescriptor());
            var formRequest = new CreateProductFormRequest
            {
                Title = "",
                Price = -10m,
                Category = ProductsCategory.Camisetas,
                Sizes = []
            };

            var executingContext = new ActionExecutingContext(
                actionContext,
                [],
                new Dictionary<string, object?> { ["request"] = formRequest },
                controller: new object());

            var nextCalled = false;
            var filter = new ValidationActionFilter();

            await filter.OnActionExecutionAsync(executingContext, () =>
            {
                nextCalled = true;
                return Task.FromResult(new ActionExecutedContext(actionContext, [], new object()));
            });

            Assert.False(nextCalled);
            var badRequest = Assert.IsType<BadRequestObjectResult>(executingContext.Result);
            var problem = Assert.IsType<ValidationProblemDetails>(badRequest.Value);
            Assert.Equal(StatusCodes.Status400BadRequest, problem.Status);
            Assert.True(problem.Errors.ContainsKey(nameof(CreateProductRequest.Title)));
            Assert.True(problem.Errors.ContainsKey(nameof(CreateProductRequest.Price)));
            Assert.True(problem.Errors.ContainsKey(nameof(CreateProductRequest.Sizes)));
        }

        [Fact]
        public async Task ValidationActionFilter_ValidRequest_CallsNext()
        {
            var services = new ServiceCollection();
            services.AddValidatorsFromAssemblyContaining<RegisterRequestValidator>();
            var provider = services.BuildServiceProvider();

            var httpContext = new DefaultHttpContext { RequestServices = provider };
            var actionContext = new ActionContext(httpContext, new RouteData(), new ActionDescriptor());
            var loginRequest = new LoginRequest
            {
                Email = "user@ruaz.dev",
                Password = "Password@1"
            };

            var executingContext = new ActionExecutingContext(
                actionContext,
                [],
                new Dictionary<string, object?> { ["request"] = loginRequest },
                controller: new object());

            var nextCalled = false;
            var filter = new ValidationActionFilter();

            await filter.OnActionExecutionAsync(executingContext, () =>
            {
                nextCalled = true;
                return Task.FromResult(new ActionExecutedContext(actionContext, [], new object()));
            });

            Assert.True(nextCalled);
            Assert.Null(executingContext.Result);
        }
    }
}
