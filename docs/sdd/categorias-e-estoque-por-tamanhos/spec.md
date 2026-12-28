# Especificação — Categorias Streetwear e Estoque por Tamanhos (Fases 2 e 3)

## 1. Objetivo

Substituir as 3 categorias genéricas iniciais por 8 categorias reais de streetwear e migrar o controle de estoque de `Products.Stock` para a tabela normalizada `ProductSizes` como **fonte única da verdade**, com grade de tamanhos pré-definida por categoria e lock atômico por variante no PostgreSQL.

## 2. Regras de Negócio

1. **Categorias Streetwear (`RN-01`):** enum `ProductsCategory` com `Camisetas = 0`, `Moletons = 1`, `Calcas = 2`, `Jaquetas = 3`, `Tenis = 4`, `Bones = 5`, `Correntes = 6`, `Acessorios = 7`.
2. **Grade pré-definida por categoria (`RN-02`):** `ProductSizeCatalog` no domínio define os tamanhos aceitos para cada categoria (sem texto livre):
   - `Camisetas`, `Moletons`, `Jaquetas`: `PP`, `P`, `M`, `G`, `GG`, `XG`
   - `Calcas`: `P`, `M`, `G`, `GG`, `36`, `38`, `40`, `42`, `44`, `46`
   - `Tenis`: `36`, `37`, `38`, `39`, `40`, `41`, `42`, `43`, `44`
   - `Bones`, `Correntes`, `Acessorios`: `Único`
3. **Fonte única da verdade (`RN-03`):** o estoque existe apenas em `ProductSizes (Id, ProductId, Size, Stock)` com índice único `(ProductId, Size)`. O estoque total do produto (`Product.Stock`) é computado por `Sizes.Sum(s => s.Stock)`. `Product.Status` é `Available` quando existe ao menos um tamanho com `Stock > 0`, e `Exhausted` caso contrário.
4. **Concorrência atômica por tamanho (`RN-04`):** `OrderService.CreateAsync` exige `ProductSizeId`, consolida itens por `(ProductId, ProductSizeId)` ordenados para evitar deadlock, e debita estoque exclusivamente na linha de `ProductSizes` (`TryDecreaseSizeStockAsync`). Dois pedidos de tamanhos distintos do mesmo produto executam sem conflito de lock; dois pedidos disputando a última unidade do mesmo tamanho resultam em `409 Conflict` para o segundo.
5. **Snapshot no pedido e devolução no cancelamento (`RN-05`):** `OrderItem` armazena `ProductSizeId` e `Size`. Ao cancelar o pedido, o estoque é devolvido à linha exata de `ProductSizes` (`IncreaseSizeStockAsync`).
6. **Preservação de dados existentes (`RN-06`):** a migration migra estoques legados de `Products` para um registro inicial em `ProductSizes` antes de remover a coluna `Products.Stock`.
