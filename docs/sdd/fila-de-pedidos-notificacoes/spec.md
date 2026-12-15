# Especificação — Fila de Pedidos (Worker + PostgreSQL) e Notificações In-App

## 1. Objetivo

Implementar o processamento assíncrono pós-pedido usando **Transactional Outbox no PostgreSQL** (`OrderDispatchQueue`) + **`BackgroundService`** acordado por sinal em memória (com fallback de 30 segundos), gerando notificações dentro da aplicação para o proprietário (`OwnerId`) de cada produto vendido, com endpoints de leitura e marcação como lida, seguindo Clean Architecture e `validacao-arquitetura`.

## 2. Escopo

- **Domínio (`RUAZ.Domain`):**
  - Enum `StatusOrderDispatch` (`Pending = 0`, `Completed = 1`, `Failed = 2`).
  - Entidade `OrderDispatchItem` (herda `EntityBase`): `OrderId`, `Status`, `Attempts`, `NextAttemptAt`, `ProcessedAt`, `LastError`, com métodos de invariante (`MarkCompleted`, `RegisterFailure`).
  - Entidade `Notification` (herda `EntityBase`): `RecipientUserId`, `OrderId`, `Title`, `Message`, `IsRead`, `ReadAt`, com método de invariante (`MarkAsRead`).
- **Aplicação (`RUAZ.Application`):**
  - Contratos (1 DTO por arquivo, somente propriedades, sem métodos):
    - `NotificationResponse.cs`
    - `NotificationFilterRequest.cs`
  - Interfaces:
    - `IOrderDispatchRepository.cs` (`AddAsync`, `DequeuePendingBatchAsync`, `UpdateAsync`)
    - `IOrderDispatchSignal.cs` (`Notify`, `WaitAsync`)
    - `INotificationRepository.cs` (`AddRangeAsync`, `ExistsForOrderAndRecipientAsync`, `GetByIdAsync`, `GetPagedByUserAsync`, `UpdateAsync`, `MarkAllAsReadAsync`)
  - Serviços:
    - `OrderService.cs` (alteração): enfileira `OrderDispatchItem` dentro da mesma transação de `CreateAsync` e chama `IOrderDispatchSignal.Notify()` após o `COMMIT`.
    - `OrderDispatchProcessor.cs`: processa lotes pendentes da fila dentro de transação, agrupa itens por `Product.OwnerId`, cria notificações de forma idempotente e aplica política de retry com backoff (até 5 tentativas).
    - `NotificationService.cs`: listagem paginada por usuário (`onlyUnread`), marcar 1 notificação como lida (validando posse) e marcar todas como lidas.
  - Registro no `API/RUAZ.Application/DependencyInjection.cs`.
- **Infraestrutura (`RUAZ.Infrastructure`):**
  - `OrderDispatchSignal.cs` (sinal thread-safe em memória com `SemaphoreSlim(0, 1)`).
  - `OrderDispatchWorker.cs` (`BackgroundService` com sinal + fallback de 30s e escopo por ciclo).
  - `OrderDispatchRepository.cs` (`DequeuePendingBatchAsync` com `SELECT ... FOR UPDATE SKIP LOCKED`).
  - `NotificationRepository.cs`.
  - Mapeamento EF Core em `AppDbContext.cs` (índice parcial `WHERE "Status" = 0` em `OrderDispatchQueue`; índice único `(OrderId, RecipientUserId)` e índice `(RecipientUserId, IsRead, CreatedAt)` em `Notifications`) + migration `AddOrderDispatchQueueAndNotifications`.
  - Registro no `API/RUAZ.Infrastructure/DependencyInjection.cs`.
- **API (`RUAZ.API`):**
  - `NotificationsController.cs` (`/api/notifications`), protegido com `[Authorize(Policy = AuthPolicies.User)]`.
- **Testes (`RUAZ.Tests`):**
  - `OrderDispatchAndNotificationTests.cs` + atualização de `OrderTests.cs` cobrindo todos os cenários com xUnit e Moq.

Fora do escopo:
- RabbitMQ, e-mail externo (SMTP), push mobile ou SignalR em tempo real.
- Telas no frontend Angular (`WEB/`).

## 3. Regras de Negócio

1. **Enfileiramento Atômico na Criação do Pedido:**
   - Dentro da mesma transação de `OrderService.CreateAsync`, após persistir o `Order`, é inserido um `OrderDispatchItem` com `Status = Pending`, `Attempts = 0` e `NextAttemptAt = now`.
   - Somente após o `COMMIT` da transação, o `OrderService` chama `IOrderDispatchSignal.Notify()`. Se a transação falhar (ex.: estoque insuficiente), o item da fila sofre rollback junto e o sinal não é disparado.

2. **Processamento Assíncrono (`OrderDispatchProcessor` / `OrderDispatchWorker`):**
   - O Worker aguarda `IOrderDispatchSignal.WaitAsync(TimeSpan.FromSeconds(30), stoppingToken)`.
   - Quando acorda, processa lotes (ex.: até 10 itens por ciclo) usando `SELECT ... FOR UPDATE SKIP LOCKED` dentro de transação, evitando que múltiplas instâncias processem o mesmo item simultaneamente.
   - Se o pedido não existir ou já estiver com `StatusOrder.Cancelled`, o item da fila é marcado como `Completed` sem gerar notificação.
   - Para pedidos `Confirmed`, busca os produtos envolvidos para obter o `OwnerId` de cada item, agrupa os itens por `OwnerId` e cria **1 notificação consolidada por proprietário** contendo o resumo dos itens e quantidades vendidas.
   - **Idempotência:** antes de inserir a notificação, verifica `ExistsForOrderAndRecipientAsync(order.Id, ownerId)` (além de índice único no banco), garantindo que retries nunca criem notificações duplicadas.
   - Em caso de sucesso, marca o `OrderDispatchItem` como `Completed` com `ProcessedAt = DateTime.UtcNow`.
   - Em caso de falha durante o processamento de um item, incrementa `Attempts`, registra `LastError` e agenda `NextAttemptAt` com backoff progressivo (`10s`, `30s`, `2m`, `10m`, `30m`). Ao atingir `5` tentativas, marca o item como `Failed`.

3. **Consulta e Leitura de Notificações (`/api/notifications`):**
   - Todos os endpoints exigem `[Authorize(Policy = AuthPolicies.User)]` e extraem `userId` das claims do JWT.
   - `GET /api/notifications?page=1&pageSize=10&onlyUnread=false`: retorna `PagedResult<NotificationResponse>` apenas do usuário autenticado, ordenado da mais recente para a mais antiga, normalizando `page >= 1` e `pageSize` entre `1` e `100`.
   - `PATCH /api/notifications/{id}/read`: se não existir, lança `NotFoundException` (`404`); se pertencer a outro usuário, lança `ForbiddenException` (`403`); caso contrário, marca como lida (`IsRead = true`, `ReadAt = DateTime.UtcNow`) de forma idempotente e retorna `204 No Content`.
   - `PATCH /api/notifications/read-all`: marca todas as notificações não lidas do usuário autenticado como lidas e retorna `204 No Content`.

## 4. Contratos HTTP

- `GET /api/notifications?page=1&pageSize=10&onlyUnread=false` -> `200 OK` (`PagedResult<NotificationResponse>`) | `401 Unauthorized`
- `PATCH /api/notifications/{id}/read` -> `204 No Content` | `401 Unauthorized` | `403 Forbidden` | `404 Not Found`
- `PATCH /api/notifications/read-all` -> `204 No Content` | `401 Unauthorized`

## 5. Diretrizes de Arquitetura (`validacao-arquitetura`)

- Dependências sempre apontando para dentro (`Domain` isolado, `Application` sem EF Core/ASP.NET Core, `Infrastructure` implementa `BackgroundService` e repositórios, `API` expõe endpoints).
- 1 DTO por arquivo, somente propriedades, sem métodos.
- Entidades de domínio com métodos apenas para invariantes legítimos (`MarkCompleted`, `RegisterFailure`, `MarkAsRead`).
- Mapeamentos explícitos e legíveis (sem Mapster desnecessário).
- Sem comentários novos, XML docs ou JSDoc.
