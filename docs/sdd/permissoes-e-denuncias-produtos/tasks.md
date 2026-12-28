# Tarefas — Permissões por Papel, Bloqueio de Autocompra e Denúncias de Produtos

- [x] **Etapa 1 — Domínio e Application (`CA-01` a `CA-07`)**
  - Criados enums `ProductReportReason` e `StatusProductReport`, entidade `ProductReport`, bloqueio de autocompra em `OrderService.CreateAsync`, DTOs (`CreateProductReportRequest`, `ProductReportFilterRequest`, `ProductReportResponse`), `IProductReportRepository`, `CreateProductReportRequestValidator`, `ProductReportService` e registro no `DependencyInjection.cs`.
  - Evidência: `dotnet test API/RUAZ.slnx --filter "FullyQualifiedName~OrderTests|FullyQualifiedName~ProductReportTests"` → 25/25 aprovados.

- [x] **Etapa 2 — Infraestrutura, API e Migration (`CA-08`, `CA-09`)**
  - Implementado `ProductReportRepository`, configurado `AppDbContext` (tabela `ProductReports`, índice parcial único `IX_ProductReports_ProductId_ReporterUserId WHERE "Status" = 0`, `IX_ProductReports_Status_CreatedAt` e `IX_Products_OwnerId_CreatedAt`), `POST /api/Products/{id}/report` e `AdminReportsController` (`AuthPolicies.Admin`).
  - Evidência: `dotnet ef migrations add AddProductReportsAndOwnerIndex` + `dotnet ef database update` → migration `20261228052352_AddProductReportsAndOwnerIndex` aplicada com sucesso no PostgreSQL.

- [x] **Etapa 3 — Testes Unitários (`CA-01` a `CA-07`, `CA-09`)**
  - Adicionado `Create_OwnProduct_ThrowsForbiddenExceptionWithoutDebitingStock` em `OrderTests.cs` e criado `ProductReportTests.cs` (7 cenários cobrindo `User`, `Store`, dono, `Admin`, duplicata, descarte e resolução com exclusão).
  - Evidência: `dotnet test API/RUAZ.slnx --filter "FullyQualifiedName~OrderTests|FullyQualifiedName~ProductReportTests"` → 25 aprovados, 0 falhas.

- [x] **Etapa 4 — Frontend Angular (`CA-10`)**
  - Atualizados Catálogo (`/products`) e Detalhes (`/products/:id`) com bloqueio de compra para itens próprios (`Seu item`/`Seu produto`), modal de denúncia para `User`/`Store` e exclusão direta para `Admin`; criada feature `admin` com rota lazy `/admin/reports` protegida por `roleGuard(['Admin'])` e link **Moderação** na Navbar para `Admin`.
  - Evidência: `npm run build` em `WEB/` → concluído com 0 erros (chunk lazy `reports-moderation-page` gerado).

- [x] **Etapa 5 — Revisão Final (`CA-01` a `CA-10`)**
  - Verificadas regras de arquitetura API (1 DTO por arquivo, responsabilidades por camada, sem comentários extras) e WEB (3 arquivos separados por página, HttpClient apenas nos services, `roleGuard` e lazy loading), com todas as evidências registradas.
