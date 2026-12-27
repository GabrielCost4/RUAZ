# Especificação — Observabilidade (OpenTelemetry + Métricas) e Otimizações de Memória

## 1. Objetivo

Adicionar observabilidade completa à API RUAZ (métricas de runtime/memória/GC, Npgsql, HTTP, traces SQL, métricas customizadas de domínio/aplicação, endpoint `/health` e Aspire Dashboard no Docker Compose), aplicar otimizações pontuais de memória, alocações e cancelamento no backend e coletar medições reais da API em execução.

## 2. Escopo

- **Aplicação (`RUAZ.Application`):**
  - `Observability/RuazMetrics.cs`: métricas nativas com `System.Diagnostics.Metrics.Meter` (`MeterName = "RUAZ.Application"`), registrando:
    - `ruaz.orders.transaction.duration` (`Histogram<double>`, ms, tag `operation`: `create` | `cancel`)
    - `ruaz.orders.created` (`Counter<long>`)
    - `ruaz.orders.cancelled` (`Counter<long>`)
    - `ruaz.orders.stock_conflicts` (`Counter<long>`)
    - `ruaz.dispatch.items_processed` (`Counter<long>`, tag `outcome`: `completed` | `skipped` | `failed`)
    - `ruaz.dispatch.batch.duration` (`Histogram<double>`, ms)
  - `OrderService.cs` e `OrderDispatchProcessor.cs`: instrumentação com `RuazMetrics` (`Stopwatch.GetTimestamp()` / `Stopwatch.GetElapsedTime(...)` sem alocações extras).
  - `IProductRepository.cs` e `ProductService.cs`: propagação de `CancellationToken` em todos os métodos e adição de `GetByIdAsNoTrackingAsync` para leitura pura (`GET /api/products/{id}`).
  - Registro de `RuazMetrics` como singleton em `RUAZ.Application/DependencyInjection.cs`.
- **Infraestrutura (`RUAZ.Infrastructure`):**
  - `ProductRepository.cs`: implementação de `GetByIdAsNoTrackingAsync` (`AsNoTracking()`) e propagação de `CancellationToken`.
  - `Data/PostgresHealthCheck.cs`: verificação leve de saúde do PostgreSQL via `AppDbContext.Database.CanConnectAsync`.
- **API (`RUAZ.API`):**
  - `Extensions/ObservabilityExtensions.cs`: configuração de OpenTelemetry (Metrics: `AspNetCore`, `HttpClient`, `Runtime`, `Npgsql`, `RUAZ.Application`; Tracing: `AspNetCore`, `HttpClient`, `Npgsql`; OTLP Exporter quando `OpenTelemetry:OtlpEndpoint` ou `OTEL_EXPORTER_OTLP_ENDPOINT` estiver configurado) e Health Checks (`/health`).
  - `Filters/ValidationActionFilter.cs`: alocação lazy da lista de falhas (apenas quando há erro) e cache `ConcurrentDictionary<Type, Type>` para resolução de `IValidator<T>`.
  - `Controllers/ProductsController.cs`: propagação de `CancellationToken` e `[RequestSizeLimit(5 * 1024 * 1024)]` no endpoint `Create`.
  - `Program.cs` e `appsettings.Development.json`: integração de `AddApiObservability` e `MapHealthChecks("/health")`.
- **Infraestrutura Local (`API/InfraDocker`):**
  - `docker-compose.yml`: adição do serviço `ruaz-aspire-dashboard` (`mcr.microsoft.com/dotnet/aspire-dashboard:latest`) ligado apenas em `127.0.0.1` (`18888` UI e `4317` OTLP gRPC).
- **Testes (`RUAZ.Tests`):**
  - `ObservabilityAndOptimizationTests.cs`: testes unitários determinísticos com `MeterListener` validando a emissão das métricas customizadas, o uso de `GetByIdAsNoTrackingAsync`, a propagação de `CancellationToken` e o cache/validação do `ValidationActionFilter`.
  - Adequação de `ProductTests.cs` às assinaturas com `CancellationToken` e `GetByIdAsNoTrackingAsync`.

Fora do escopo:
- Alteração de contratos HTTP existentes (`Request`/`Response` DTOs), migrations de banco ou alterações no frontend Angular (`WEB/`).

## 3. Regras e Diretrizes Arquiteturais (`validacao-arquitetura-api`)

- `RUAZ.Domain` permanece intacto e isolado.
- `RUAZ.Application` não adiciona dependência de OpenTelemetry nem de EF Core — usa apenas `System.Diagnostics.Metrics` da BCL do .NET.
- `RuazMetrics` é classe operacional (`IDisposable`), sem lógica de negócio nem acesso a banco.
- DTOs existentes permanecem inalterados (1 por arquivo, somente propriedades).
- Comentários existentes preservados; sem novos comentários, XML docs ou JSDoc.
- Formatação e indentação alinhadas ao padrão da solução.
