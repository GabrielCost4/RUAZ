# Validação — Categorias Streetwear e Estoque por Tamanhos

## Critérios de Aceitação

| ID | Cenário | Verificação | Resultado Esperado |
| --- | --- | --- | --- |
| `CA-01` | Grade pré-definida valida tamanhos por categoria | Testes em `ProductTests` | Aceita tamanhos válidos normalizados e rejeita tamanho incompatível com a categoria ou duplicado |
| `CA-02` | `Product.Stock` e `Product.Status` derivados de `ProductSizes` | Testes em `ProductTests` | `Stock` = soma dos tamanhos; `Status = Exhausted` quando todos zerados |
| `CA-03` | Compra debita estoque por `(ProductId, ProductSizeId)` e grava `Size` no `OrderItem` | Testes em `OrderTests` | Chama `TryDecreaseSizeStockAsync` em ordem determinística e retorna `Size` em `OrderItemResponse` |
| `CA-04` | Conflito de estoque insuficiente em um tamanho específico | Testes em `OrderTests` | Lança `ConflictException` sem salvar pedido |
| `CA-05` | Cancelamento devolve estoque ao `ProductSizeId` exato | Testes em `OrderTests` | Chama `IncreaseSizeStockAsync` com `ProductId`, `ProductSizeId` e `Quantity` |
| `CA-06` | Migration `AddProductSizesAndStreetwearCategories` aplicada | `dotnet ef database update` | Tabela `ProductSizes`, índice único `(ProductId, Size)`, colunas em `OrderItems` e remoção de `Products.Stock` aplicados sem erro |
| `CA-07` | Build e suíte de testes backend | `dotnet build API/RUAZ.slnx` e `dotnet test API/RUAZ.slnx` | Compilação limpa e testes de domínio/aplicação passando |
| `CA-08` | Frontend: filtros das 8 categorias, seletor de tamanho em `/products/:id`, modal de novo produto com grade por categoria e checkout exibindo tamanho | `npm run build` em `WEB/` | 0 erros de build |
