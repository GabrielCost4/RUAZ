# Especificação — Permissões por Papel, Bloqueio de Autocompra e Denúncias de Produtos (Fase 1)

## 1. Objetivo

Estabelecer regras explícitas de permissão entre os papéis `User`, `Store` e `Admin` no RUAZ, impedindo que qualquer usuário compre os próprios produtos e introduzindo um fluxo completo de **denúncia (`ProductReport`) e moderação administrativa** de produtos alheios.

## 2. Escopo

### Incluído
- **Bloqueio de autocompra:** nenhum usuário (`User`, `Store` ou `Admin`) pode criar pedido contendo produto cujo `OwnerId == userId`.
- **Denúncia de produtos (`ProductReport`):**
  - `User` e `Store` podem denunciar produtos **de terceiros** (`POST /api/Products/{id}/report`).
  - `Admin` não denuncia produtos (pode excluí-los diretamente via `DELETE /api/Products/{id}`).
  - Um usuário não pode denunciar o próprio produto nem abrir uma segunda denúncia **pendente** para o mesmo produto.
- **Moderação administrativa (`AdminReportsController`):**
  - Endpoints exclusivos para `Admin` (`AuthPolicies.Admin`):
    - `GET /api/Admin/reports?page=1&pageSize=20&status=` — lista paginada de denúncias com dados básicos do produto.
    - `PATCH /api/Admin/reports/{id}/dismiss` — descarta denúncia (`Dismissed`).
    - `PATCH /api/Admin/reports/{id}/resolve-delete-product` — marca denúncias pendentes daquele produto como `Resolved` e exclui o produto infrator.
- **Frontend (`WEB/`):**
  - Em Catálogo (`/products`) e Detalhes (`/products/:id`):
    - Produtos do próprio usuário **não exibem** botão de comprar (exibem badge `Seu produto` e ação de excluir).
    - Produtos alheios para `User` e `Store`: exibem **Comprar** + botão **Denunciar** (modal com motivo e detalhes).
    - Produtos alheios para `Admin`: exibem **Comprar** + botão **Excluir** direto (sem botão de denunciar).
  - Nova página lazy-loaded `/admin/reports` protegida por `roleGuard(['Admin'])` e link **Moderação** visível na Navbar apenas para `Admin`.

### Fora de escopo nesta fase
- Categorias streetwear expandidas (Fase 2).
- Estoque por tamanhos (Fase 3).
- ViaCEP, simulação de pagamento e Cloudflare R2 (Fases 4–6).

## 3. Regras de Negócio

1. **Autocompra proibida (`RN-01`):** em `OrderService.CreateAsync`, se qualquer produto solicitado tiver `product.OwnerId == userId`, lançar `ForbiddenException("Você não pode comprar seu próprio produto.")` antes de debitar estoque.
2. **Dono não denuncia próprio produto (`RN-02`):** em `ProductReportService.CreateAsync`, se `product.OwnerId == reporterUserId`, lançar `BadRequestException("Você não pode denunciar seu próprio produto.")`.
3. **Admin não denuncia (`RN-03`):** se `reporterRole == TypeActivity.Admin`, lançar `ForbiddenException("Administradores devem excluir o produto diretamente em vez de denunciá-lo.")`.
4. **Sem denúncia pendente duplicada (`RN-04`):** se já existir `ProductReport` com `ProductId`, `ReporterUserId` e `Status == Pending`, lançar `ConflictException("Você já possui uma denúncia pendente para este produto.")`.
5. **Motivo válido (`RN-05`):** `Reason` deve ser um valor válido de `ProductReportReason`; `Details` opcional com máximo de 500 caracteres.
6. **Moderação exclusiva de Admin (`RN-06`):** listar, descartar ou resolver denúncias exige `AuthPolicies.Admin`. Não é permitido descartar/resolver denúncia que não esteja `Pending` (`ConflictException`).

## 4. Modelo de Dados e Contratos

### Entidade `ProductReport` (`RUAZ.Domain`)
- `Id` (`Guid`, herdado de `EntityBase`)
- `ProductId` (`Guid`)
- `ProductTitleSnapshot` (`string`, máx. 120)
- `ReporterUserId` (`Guid`)
- `Reason` (`ProductReportReason`: `InappropriateContent = 0`, `Counterfeit = 1`, `Fraud = 2`, `WrongCategory = 3`, `Other = 4`)
- `Details` (`string`, máx. 500)
- `Status` (`StatusProductReport`: `Pending = 0`, `Resolved = 1`, `Dismissed = 2`)
- `ReviewedByAdminId` (`Guid?`)
- `ReviewedAt` (`DateTime?`)
- Índices:
  - `(ProductId, ReporterUserId)` filtrado para `Status = 0` (único — garante integridade também no PostgreSQL).
  - `(Status, CreatedAt)` para listagem paginada rápida.

### Contratos HTTP (`RUAZ.Application/Contracts/`, 1 DTO por arquivo)
- `CreateProductReportRequest`: `ProductReportReason Reason`, `string? Details`
- `ProductReportFilterRequest`: `int Page = 1`, `int PageSize = 20`, `StatusProductReport? Status`
- `ProductReportResponse`: `Id`, `ProductId`, `ProductTitle`, `ReporterUserId`, `Reason`, `Details`, `Status`, `CreatedAt`, `ReviewedAt`
