# Tarefas — Categorias Streetwear e Estoque por Tamanhos

- [x] **Etapa 1 — Domínio e Application (`CA-01` a `CA-05`)**
  - Expandido `ProductsCategory` para 8 categorias streetwear, criado `ProductSizeCatalog` e entidade `ProductSize`, atualizado `Product` (fonte única da verdade em `Sizes`, `[NotMapped] Stock`), `Order` e `OrderItem` (`ProductSizeId` + `Size`), DTOs, validators, `IProductRepository`, `ProductService` e `OrderService`.
  - Evidência: `dotnet test API/RUAZ.slnx` → 85/85 aprovados.

- [x] **Etapa 2 — Infraestrutura, API e Migration (`CA-06`, `CA-07`)**
  - Configurados `ProductSizes` e `OrderItems` em `AppDbContext`, atualizado `ProductRepository` (`Include(p => p.Sizes)`, `TryDecreaseSizeStockAsync`, `IncreaseSizeStockAsync`), adicionado `GET /api/Products/categories/{category}/sizes` em `ProductsController`, gerada e aplicada migration `20261228053517_AddProductSizesAndStreetwearCategories` com migração de estoques existentes.
  - Evidência: `dotnet ef database update` aplicado sem erros no PostgreSQL.

- [x] **Etapa 3 — Testes Unitários (`CA-01` a `CA-05`, `CA-07`)**
  - Atualizados `ProductTests`, `OrderTests`, `ValidatorsTests`, `ObservabilityAndOptimizationTests`, `OrderDispatchAndNotificationTests` e `ProductReportTests`.
  - Evidência: `dotnet test API/RUAZ.slnx` → 85 aprovados, 0 falhas.

- [x] **Etapa 4 — Frontend Angular (`CA-08`)**
  - Atualizados enum/grade de tamanhos, Catálogo (filtros das 8 categorias + chips de tamanho), Detalhes `/products/:id` (seletor de tamanhos), Pedidos (tamanho no item/checkout) e Perfil (modal **Novo produto** com grade pré-definida por categoria).
  - Evidência: `npm run build` em `WEB/` → 0 erros.

- [x] **Etapa 5 — Revisão Final (`CA-01` a `CA-08`)**
  - Contratos full-stack, regras de arquitetura e evidências conferidos.
