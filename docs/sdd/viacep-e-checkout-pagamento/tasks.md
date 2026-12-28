# Tarefas — ViaCEP, Endereço de Entrega e Simulação de Pagamento

- [x] **Etapa 1 — Backend ViaCEP e `ShippingAddress` (`CA-01` a `CA-05`)**
  - Criados `ShippingAddress` (Owned Entity em `Order`), DTOs (`CepAddressResponse`, `ShippingAddressRequest`, `ShippingAddressResponse`), `ICepLookupService`, `ViaCepService` (`IHttpClientFactory` + `IMemoryCache` TTL 24h), `AddressesController` (`GET /api/Addresses/cep/{cep}`), e migration `20261228054530_AddOrderShippingAddress`.
  - Evidência: `dotnet ef database update` aplicado com sucesso no PostgreSQL.

- [x] **Etapa 2 — Testes Unitários (`CA-01` a `CA-04`)**
  - Criado `ViaCepAndShippingTests.cs` cobrindo cache hit ViaCEP, CEP inválido, CEP inexistente e persistência de `ShippingAddress` no `OrderService`.
  - Evidência: `dotnet test API/RUAZ.slnx` → 91/91 aprovados, 0 falhas.

- [x] **Etapa 3 — Frontend Checkout ViaCEP + `localStorage` + Animação de Pagamento (`CA-06`)**
  - Criado `AddressesApiService`, contratos de CEP/endereço, autopreenchimento via ViaCEP e `localStorage` (`ruaz.shipping_address.v1`) em `orders-list.page.{ts,html,scss}`, além da animação de cartão/POS (inspirada em `Pawelitto/rare-otter-49`) no botão **Finalizar e pagar** e no modal de pagamento concluído.
  - Evidência: validado com `npm run build` em `WEB/`.

- [x] **Etapa 4 — Revisão Final (`CA-01` a `CA-06`)**
  - Arquitetura, contratos, acessibilidade (`prefers-reduced-motion`) e evidências verificados.
