# Validação — Permissões por Papel, Bloqueio de Autocompra e Denúncias de Produtos

## Critérios de Aceitação

| ID | Regra / Cenário | Verificação | Resultado Esperado |
| --- | --- | --- | --- |
| `CA-01` | Autocompra bloqueada em `OrderService.CreateAsync` (`RN-01`) | Teste unitário em `OrderTests` | Lança `ForbiddenException`, não debita estoque e não cria pedido |
| `CA-02` | `User` ou `Store` denuncia produto alheio com sucesso | Teste unitário em `ProductReportTests` | Salva `ProductReport` com `Status = Pending` e retorna `ProductReportResponse` |
| `CA-03` | Dono tenta denunciar próprio produto (`RN-02`) | Teste unitário em `ProductReportTests` | Lança `BadRequestException` |
| `CA-04` | `Admin` tenta denunciar produto (`RN-03`) | Teste unitário em `ProductReportTests` | Lança `ForbiddenException` |
| `CA-05` | Denúncia pendente duplicada do mesmo usuário (`RN-04`) | Teste unitário em `ProductReportTests` | Lança `ConflictException` |
| `CA-06` | `Admin` descarta denúncia pendente (`RN-06`) | Teste unitário em `ProductReportTests` | Atualiza `Status = Dismissed`, `ReviewedByAdminId` e `ReviewedAt` |
| `CA-07` | `Admin` resolve denúncia excluindo produto | Teste unitário em `ProductReportTests` | Marca denúncias pendentes do produto como `Resolved` e remove o produto |
| `CA-08` | Migration `AddProductReports` aplicada ao PostgreSQL | `dotnet ef database update` | Tabela `ProductReports` e índices criados sem erro |
| `CA-09` | Build e testes automatizados do backend | `dotnet build API/RUAZ.slnx` e `dotnet test API/RUAZ.slnx` | Compilação limpa e novos testes passando |
| `CA-10` | Frontend: regras de UI por papel, modal de denúncia e página `/admin/reports` | `npm run build` em `WEB/` + revisão de componentes | 0 erros de build; 3 arquivos separados por página/componente; `roleGuard(['Admin'])` ativo |
