# Especificação — Pedidos com Controle de Concorrência (Transações PostgreSQL)

## 1. Objetivo

Implementar o fluxo completo de pedidos (`Order` e `OrderItem`) na API RUAZ seguindo Clean Architecture e a skill `validacao-arquitetura`, garantindo consistência de estoque sob concorrência diretamente no PostgreSQL por meio de transações, atualização atômica condicional (`WHERE Stock >= qty`) e lock de linha (`FOR UPDATE`) no cancelamento — sem *overselling*, sem *deadlock* e sem devolução duplicada de estoque.

## 2. Escopo

- **Domínio (`RUAZ.Domain`):**
  - Enum `StatusOrder`: `Confirmed`, `Cancelled`.
  - Entidade `Order` (herda `EntityBase`): `UserId`, `Status`, `TotalAmount`, `CancelledAt`, coleção `Items` (`List<OrderItem>`) e métodos de invariante (`AddItem`, `Cancel`).
  - Entidade `OrderItem` (herda `EntityBase`): `OrderId`, `ProductId`, `ProductTitle`, `Quantity`, `UnitPrice`, `Subtotal` (calculado ou mantido por invariante na criação do item).
- **Aplicação (`RUAZ.Application`):**
  - Contratos (1 DTO por arquivo, somente propriedades, sem métodos):
    - `CreateOrderRequest.cs`
    - `CreateOrderItemRequest.cs`
    - `OrderResponse.cs`
    - `OrderItemResponse.cs`
    - `OrderFilterRequest.cs`
    - Reuso de `PagedResult<T>`.
  - Interfaces:
    - `IUnitOfWork.cs` (execução transacional sem expor `DbContext` à camada de aplicação).
    - `IOrderRepository.cs` (persistência, consulta paginada e leitura com lock `FOR UPDATE` para cancelamento).
    - Extensão de `IProductRepository.cs` com busca por lista de IDs (`GetByIdsAsync`), baixa atômica condicional (`TryDecreaseStockAsync`) e devolução atômica (`IncreaseStockAsync`).
  - Caso de uso: `OrderService.cs` com construção explícita das entidades de domínio e mapeamento simples para DTOs (Mapster apenas onde reduzir repetição sem obscurecer o fluxo).
  - Remoção do rascunho não utilizado `API/RUAZ.Application/Contracts/OrderRequest.cs` ao substituir pelos contratos definitivos.
- **Infraestrutura (`RUAZ.Infrastructure`):**
  - `EfUnitOfWork.cs` (transação EF Core / PostgreSQL com `CommitAsync` e `RollbackAsync` automático em exceção).
  - `OrderRepository.cs` (incluindo `GetByIdForUpdateAsync` usando `SELECT ... FOR UPDATE` no PostgreSQL).
  - Extensão de `ProductRepository.cs` com `TryDecreaseStockAsync` (`ExecuteUpdateAsync` com `WHERE Id = @id AND Stock >= @qty` e atualização automática de `StatusProduct`) e `IncreaseStockAsync`.
  - Mapeamento EF Core em `AppDbContext.cs` (`DbSet<Order>`, `DbSet<OrderItem>`, relacionamentos e precisão decimal) + migration correspondente.
- **API (`RUAZ.API`):**
  - `OrdersController.cs` (substituindo/evoluindo o rascunho `OrderController.cs`), rota `/api/orders`, protegido com `[Authorize(Policy = AuthPolicies.User)]`.
  - Registro das novas dependências (`IUnitOfWork`, `IOrderRepository`, `OrderService`) no `Program.cs`.
- **Testes (`RUAZ.Tests`):**
  - `OrderTests.cs` com testes unitários determinísticos (xUnit + Moq, sem PostgreSQL/rede) cobrindo regras de domínio, casos de uso, falhas e limites.

Fora do escopo nesta entrega:
- Integração com RabbitMQ / processamento assíncrono em fila (será avaliada em fase futura quando houver fluxo assíncrono dedicado).
- Gateway de pagamento, frete, cupons ou frontend Angular (`WEB/`).
- Armazenamento de imagens no Cloudflare R2 (escopo separado).

## 3. Regras de Negócio

1. **Autenticação e Autorização:**
   - Todos os endpoints de `/api/orders` exigem usuário autenticado com a policy `AuthPolicies.User` (`User`, `Store` ou `Admin`).
   - `UserId` e `TypeActivity` são extraídos exclusivamente das claims do JWT (`ClaimTypes.NameIdentifier`/`sub` e `type_activity`/`ClaimTypes.Role`), nunca do corpo da requisição.

2. **Criação de Pedido (`POST /api/orders`):**
   - Um pedido deve conter pelo menos 1 item (`Items` não pode ser nulo nem vazio); cada item deve ter `ProductId != Guid.Empty` e `Quantity > 0`. Caso contrário, lança `BadRequestException` (`400`).
   - Se o payload trouxer o mesmo `ProductId` repetido em mais de um item, as quantidades são consolidadas (somadas) antes da validação e baixa de estoque.
   - Os itens consolidados são **ordenados por `ProductId` (crescente)** antes de qualquer `UPDATE` no banco, prevenindo *deadlocks* quando transações concorrentes disputam múltiplos produtos em ordens inversas.
   - Toda a operação executa dentro de **uma única transação** (`IUnitOfWork`):
     1. Busca os produtos informados (`GetByIdsAsync`). Se algum `ProductId` não existir, lança `NotFoundException` (`404`) e faz rollback.
     2. Para cada item (na ordem de `ProductId`), executa `TryDecreaseStockAsync(productId, quantity)`.
     3. Se `TryDecreaseStockAsync` retornar `false` (0 linhas afetadas porque `Stock < quantity` sob concorrência), lança `ConflictException` (`409`) e a transação faz **rollback automático**, desfazendo qualquer baixa já executada nos itens anteriores do mesmo pedido.
     4. Cria a entidade `Order` com `UserId` do token, `Status = StatusOrder.Confirmed`, `CreatedAt = DateTime.UtcNow`, e adiciona cada `OrderItem` congelando o `UnitPrice` (`product.Price`) e `ProductTitle` (`product.Title`) do momento da compra.
     5. Calcula `TotalAmount` pela soma dos subtotais (`Quantity * UnitPrice`) no domínio.
     6. Persiste o pedido (`IOrderRepository.AddAsync`) e confirma a transação (`COMMIT`).
   - Retorna `201 Created` com `OrderResponse`.

3. **Consulta de Pedidos (`GET /api/orders` e `GET /api/orders/{id}`):**
   - `GET /api/orders` retorna os pedidos **do próprio usuário autenticado**, paginados no banco (`page >= 1`, padrão `1`; `pageSize` entre `1` e `100`, padrão `10`) com filtro opcional por `status` (`StatusOrder?`).
   - `GET /api/orders/{id}` retorna o pedido se `order.UserId == currentUserId` ou se o usuário for `Admin` (`TypeActivity.Admin`).
   - Se o pedido não existir, lança `NotFoundException` (`404`). Se existir mas pertencer a outro usuário (e o chamador não for `Admin`), lança `ForbiddenException` (`403`).

4. **Cancelamento de Pedido (`POST /api/orders/{id}/cancel`):**
   - Pedidos **não são deletados** do banco; o cancelamento altera o status para `StatusOrder.Cancelled` e registra `CancelledAt = DateTime.UtcNow` e `UpdatedAt = DateTime.UtcNow`.
   - Apenas o dono do pedido (`order.UserId == currentUserId`) ou `Admin` pode cancelar. Outro usuário recebe `ForbiddenException` (`403`).
   - Toda a operação executa dentro de **uma nova transação compensatória** (`IUnitOfWork`):
     1. Carrega o pedido com lock de linha (`GetByIdForUpdateAsync` — `FOR UPDATE` no PostgreSQL), impedindo que dois cancelamentos simultâneos do mesmo pedido processem em paralelo.
     2. Se o pedido não existir, lança `NotFoundException` (`404`).
     3. Verifica posse/permissão (`ForbiddenException` -> `403`).
     4. Chama `order.Cancel()`: se o pedido já estiver `StatusOrder.Cancelled`, lança `ConflictException` (`409`) (garantindo idempotência e impedindo devolução duplicada de estoque).
     5. Ordena os `OrderItems` do pedido por `ProductId` e executa `IncreaseStockAsync(item.ProductId, item.Quantity)` para cada item (somando o estoque de volta e restaurando `StatusProduct.Available`).
     6. Atualiza o pedido (`IOrderRepository.UpdateAsync`) e confirma a transação (`COMMIT`).
   - Retorna `200 OK` com o `OrderResponse` atualizado (`Status = Cancelled`).

## 4. Contratos HTTP

- `POST /api/orders` -> `201 Created` (`OrderResponse` com header `Location`) | `400 Bad Request` | `401 Unauthorized` | `404 Not Found` | `409 Conflict`
- `GET /api/orders?page=1&pageSize=10&status=` -> `200 OK` (`PagedResult<OrderResponse>`) | `401 Unauthorized`
- `GET /api/orders/{id}` -> `200 OK` (`OrderResponse`) | `401 Unauthorized` | `403 Forbidden` | `404 Not Found`
- `POST /api/orders/{id}/cancel` -> `200 OK` (`OrderResponse`) | `401 Unauthorized` | `403 Forbidden` | `404 Not Found` | `409 Conflict`

## 5. Diretrizes de Arquitetura (`validacao-arquitetura`)

- Dependências sempre apontando para dentro (`API` -> `Application`/`Infrastructure`, `Infrastructure` -> `Application`/`Domain`, `Application` -> `Domain`, `Domain` isolado).
- Um arquivo `.cs` por DTO (`CreateOrderRequest`, `CreateOrderItemRequest`, `OrderResponse`, `OrderItemResponse`, `OrderFilterRequest`), contendo apenas propriedades.
- Entidades de domínio (`Order`, `OrderItem`) com métodos apenas para encapsular invariantes reais (`AddItem`, `Cancel`).
- Mapeamentos entre entidades e DTOs: usar construção direta/explícita quando ficar mais legível, e Mapster apenas quando realmente simplificar o código sem esconder comportamento.
- Nenhum comentário novo, XML doc ou JSDoc salvo solicitação explícita; formatação alinhada ao `dotnet format` nos arquivos alterados.
- Referência didática do fluxo transacional registrada em `DIAGRAMA_TRANSACOES_PEDIDOS.md`.
