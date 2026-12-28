# Especificação — ViaCEP, Endereço de Entrega e Simulação de Pagamento (Fases 4 e 5)

## 1. Objetivo

Integrar consulta de CEP via **ViaCEP** com cache em memória e `IHttpClientFactory`, persistir snapshot do endereço de entrega no pedido (`Order.ShippingAddress`) + `localStorage` no frontend para autopreenchimento, e exibir uma **animação de pagamento concluído** ao finalizar o pedido no checkout.

## 2. Regras de Negócio

1. **Consulta ViaCEP (`RN-01`):** `GET /api/Addresses/cep/{cep}` aceita CEP com ou sem hífen, normaliza para 8 dígitos numéricos (lançando `BadRequestException` se formato inválido), consulta cache em memória (`IMemoryCache`, TTL 24h) antes de acionar `https://viacep.com.br/ws/{cep}/json/` via `IHttpClientFactory` (timeout 5s). Retorna `404 Not Found` quando o ViaCEP responder `erro: true`.
2. **Snapshot de endereço no pedido (`RN-02`):** `Order` possui `ShippingAddress?` (Owned Entity no EF Core) gravando `ZipCode`, `Street`, `Number`, `Complement`, `Neighborhood`, `City`, `State` no momento da compra. Pedidos históricos sem endereço permanecem compatíveis.
3. **Persistência local (`RN-03`):** o frontend salva o endereço preenchido em `localStorage` (`ruaz.shipping_address.v1`) para pré-preencher compras futuras.
4. **Simulação de pagamento (`RN-04`):** após `POST /api/Orders` retornar `201 Created`, o checkout exibe um modal com animação de confirmação de pagamento (check SVG animado respeitando `prefers-reduced-motion`), código do pedido, item/tamanho, endereço e valor total.
