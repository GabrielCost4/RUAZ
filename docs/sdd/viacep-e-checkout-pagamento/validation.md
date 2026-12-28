# Validação — ViaCEP, Endereço de Entrega e Simulação de Pagamento

| ID | Cenário | Verificação | Resultado Esperado |
| --- | --- | --- | --- |
| `CA-01` | CEP válido retorna endereço e popula cache em memória | Teste unitário em `ViaCepAndShippingTests` | 1ª chamada consulta HTTP mockado; 2ª chamada responde do cache sem nova requisição HTTP |
| `CA-02` | CEP inválido (< 8 dígitos ou letras) | Teste unitário em `ViaCepAndShippingTests` | Lança `BadRequestException` sem chamar HTTP |
| `CA-03` | CEP inexistente (`{"erro": true}`) | Teste unitário em `ViaCepAndShippingTests` | Retorna `null` (controller responde `404 Not Found`) |
| `CA-04` | `OrderService.CreateAsync` persiste `ShippingAddress` no pedido | Teste unitário em `ViaCepAndShippingTests` | `Order.ShippingAddress` salvo e retornado em `OrderResponse` |
| `CA-05` | Migration `AddOrderShippingAddress` aplicada | `dotnet ef database update` | Colunas `ShippingAddress_*` adicionadas à tabela `Orders` |
| `CA-06` | Frontend: busca ViaCEP, `localStorage` e animação de pagamento concluído | `npm run build` em `WEB/` | 0 erros de build |
