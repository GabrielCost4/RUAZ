# Especificação — Validação de Entrada com FluentValidation

## 1. Objetivo

Introduzir validação declarativa e centralizada de entrada para os contratos HTTP da API RUAZ utilizando **FluentValidation**, garantindo validação de formato de e-mail (`EmailAddress`), limites de tamanho de strings, faixas numéricas, enums válidos e coleções de itens antes da execução dos casos de uso, mantendo os DTOs puros (somente propriedades) conforme Clean Architecture e a skill `validacao-arquitetura`.

## 2. Escopo

- **Aplicação (`RUAZ.Application`):**
  - Referência aos pacotes `FluentValidation` e `FluentValidation.DependencyInjectionExtensions`.
  - Validadores dedicados em `API/RUAZ.Application/Validators/` (1 classe por Request DTO):
    - `RegisterRequestValidator.cs`
    - `LoginRequestValidator.cs`
    - `CreateProductRequestValidator.cs`
    - `UpdateProductRequestValidator.cs`
    - `CreateOrderItemRequestValidator.cs`
    - `CreateOrderRequestValidator.cs`
    - `ProductFilterRequestValidator.cs`
    - `OrderFilterRequestValidator.cs`
- **API (`RUAZ.API`):**
  - Filtro global `ValidationActionFilter.cs` em `API/RUAZ.API/Filters/` (implementando `IAsyncActionFilter`) que valida automaticamente todos os argumentos de entrada das actions (incluindo herança como `CreateProductFormRequest : CreateProductRequest`) e devolve `400 Bad Request` no formato `ValidationProblemDetails`.
  - Registro automático dos validadores (`AddValidatorsFromAssemblyContaining<RegisterRequestValidator>()`) e do filtro global no `Program.cs`.
- **Testes (`RUAZ.Tests`):**
  - `ValidatorsTests.cs` cobrindo cenários válidos, inválidos e de limite de cada validador e do `ValidationActionFilter`.

Fora do escopo:
- Remoção das validações de invariantes de domínio (`Product.SetPrice`, `Product.SetStock`, `Order`, `OrderItem`) ou regras de negócio dependentes de banco (como e-mail duplicado ou estoque disponível).
- Alteração de contratos HTTP existentes ou frontend Angular (`WEB/`).

## 3. Regras de Validação por Contrato

1. **`RegisterRequest` (`RegisterRequestValidator`):**
   - `Name`: obrigatório (`NotEmpty`), entre `2` e `100` caracteres.
   - `Email`: obrigatório (`NotEmpty`), formato válido (`EmailAddress`), máximo `254` caracteres.
   - `Password`: obrigatória (`NotEmpty`), entre `8` e `128` caracteres, contendo ao menos 1 letra, 1 dígito e 1 caractere especial (alinhado à regra vigente em `RegisterService`).
   - `TypeActivity`: deve ser `TypeActivity.User` ou `TypeActivity.Store` (cadastro direto como `Admin` não permitido).

2. **`LoginRequest` (`LoginRequestValidator`):**
   - `Email`: obrigatório (`NotEmpty`), formato válido (`EmailAddress`), máximo `254` caracteres.
   - `Password`: obrigatória (`NotEmpty`), máximo `128` caracteres.

3. **`CreateProductRequest` (`CreateProductRequestValidator` — cobre também `CreateProductFormRequest`):**
   - `Title`: obrigatório (`NotEmpty`), entre `2` e `120` caracteres.
   - `Description`: máximo `1000` caracteres (opcional).
   - `Price`: `>= 0`.
   - `Stock`: `>= 0`.
   - `Category`: valor válido do enum `ProductsCategory` (`IsInEnum`).

4. **`UpdateProductRequest` (`UpdateProductRequestValidator`):**
   - `Title`: obrigatório (`NotEmpty`), entre `2` e `120` caracteres.
   - `Description`: máximo `1000` caracteres (opcional).
   - `Price`: `>= 0`.
   - `Stock`: `>= 0`.
   - `Category`: valor válido do enum `ProductsCategory` (`IsInEnum`).
   - `ImageUrl`: quando não nula, máximo `500` caracteres.

5. **`CreateOrderRequest` e `CreateOrderItemRequest` (`CreateOrderRequestValidator` / `CreateOrderItemRequestValidator`):**
   - `Items`: obrigatório e não vazio (`NotEmpty`), máximo `50` itens por pedido.
   - Cada item (`RuleForEach`):
     - `ProductId`: obrigatório (`NotEmpty`, diferente de `Guid.Empty`).
     - `Quantity`: maior que `0` e no máximo `1000`.

6. **Filtros paginados (`ProductFilterRequestValidator` e `OrderFilterRequestValidator`):**
   - `Category` (quando informada): valor válido de `ProductsCategory` (`IsInEnum`).
   - `Status` (quando informado): valor válido de `StatusProduct` / `StatusOrder` (`IsInEnum`).
   - *(Mantém a normalização existente de `Page` e `PageSize` nos services para preservar compatibilidade com os testes e contratos atuais.)*

## 4. Comportamento HTTP na API

- Quando um request falha na validação do `ValidationActionFilter`:
  - A execução da action é interrompida antes de chamar o controller/service.
  - A API retorna `400 Bad Request` com `ValidationProblemDetails` (contendo `title`, `status = 400`, `errors` agrupados por propriedade).
- Quando válido, o fluxo segue normalmente para o controller.

## 5. Diretrizes de Arquitetura (`validacao-arquitetura`)

- DTOs permanecem puros (apenas propriedades, 1 DTO por arquivo).
- Validadores ficam em `RUAZ.Application/Validators/`, sem acesso a banco ou serviços externos.
- O filtro HTTP fica em `RUAZ.API/Filters/`, respeitando a direção das dependências.
- Sem comentários novos, XML docs ou JSDoc.
