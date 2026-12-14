# Diagrama de Transações e Concorrência de Pedidos no PostgreSQL

Este documento explica, de forma didática, como o PostgreSQL garante que o estoque de produtos nunca fique negativo (*overselling*) quando vários clientes compram ao mesmo tempo, e como funciona o cancelamento de pedidos.

---

## 1. Concorrência: 2 clientes comprando o último item (`Stock = 1`) no mesmo milissegundo

Quando duas requisições chegam ao mesmo tempo tentando comprar o mesmo produto, o PostgreSQL aplica um **lock de linha** (*row-level lock*) apenas na linha daquele produto durante o `UPDATE`.

```mermaid
sequenceDiagram
    participant A as Cliente A (Req 1)
    participant B as Cliente B (Req 2)
    participant PG as PostgreSQL (Linha do Produto X)

    A->>PG: BEGIN (Inicia Transação A)
    B->>PG: BEGIN (Inicia Transação B)

    A->>PG: UPDATE Products SET Stock = Stock - 1 WHERE Id = X AND Stock >= 1
    Note over PG: PostgreSQL trava SÓ a linha do Produto X (row lock)
    PG-->>A: 1 linha afetada (Stock = 0, ainda não visível fora da Tx A)

    B->>PG: UPDATE Products SET Stock = Stock - 1 WHERE Id = X AND Stock >= 1
    Note over B,PG: Req B aguarda na fila da linha X (poucos ms)

    A->>PG: INSERT INTO Orders + OrderItems
    A->>PG: COMMIT (Confirma e destrava a linha X)
    PG-->>A: 201 Created (Pedido confirmado)

    Note over PG: Linha X destravada com Stock = 0. Req B reavalia WHERE Stock >= 1
    PG-->>B: 0 linhas afetadas (Stock insuficiente)
    B->>PG: ROLLBACK (Desfaz a Transação B)
    PG-->>B: 409 Conflict (Estoque insuficiente)
```

### Por que isso não trava o e-commerce inteiro?
- **Produtos diferentes:** se o Cliente A compra o *Produto 1* e o Cliente B compra o *Produto 2*, as duas transações rodam **100% em paralelo**, sem espera.
- **Mesmo produto:** apenas a linha daquele produto específico fica travada por alguns milissegundos até o `COMMIT` ou `ROLLBACK`.
- **Leituras (`GET /api/products`):** quem está apenas navegando no catálogo (`SELECT` normal) **nunca fica bloqueado** por transações de escrita (modelo MVCC do PostgreSQL).

---

## 2. Pedido com vários itens: "tudo ou nada" (`COMMIT` vs `ROLLBACK`)

Quando um pedido contém mais de um produto (por exemplo, Produto 1 e Produto 2), ordenamos os itens por `ProductId` antes dos `UPDATE`s para evitar *deadlock* (uma transação travando o Produto 1 esperando o 2, enquanto outra trava o 2 esperando o 1).

Se qualquer item não tiver estoque suficiente, o `ROLLBACK` desfaz automaticamente todas as alterações daquela transação.

```mermaid
flowchart TD
    Start["POST /api/orders (Itens: Produto 1 e Produto 2)"] --> Begin["BEGIN TRANSACTION"]
    Begin --> Sort["Ordena itens por ProductId (evita deadlock)"]
    Sort --> Up1["UPDATE Produto 1 WHERE Stock >= qty1"]
    Up1 --> Check1{"Afetou 1 linha?"}
    Check1 -- "Não (0 linhas)" --> Rollback["ROLLBACK (nada é salvo no banco)"]
    Check1 -- "Sim (1 linha)" --> Up2["UPDATE Produto 2 WHERE Stock >= qty2"]
    Up2 --> Check2{"Afetou 1 linha?"}
    Check2 -- "Não (0 linhas)" --> Rollback2["ROLLBACK (desfaz também a baixa do Produto 1)"]
    Check2 -- "Sim (1 linha)" --> Insert["INSERT Order + OrderItems"]
    Insert --> Commit["COMMIT (grava pedido e baixas de estoque juntos)"]
    Commit --> Ok["201 Created"]
    Rollback --> Conflict["409 Conflict (Estoque insuficiente)"]
    Rollback2 --> Conflict
```

---

## 3. Cancelamento depois de criado (Nova Transação Compensatória)

O `ROLLBACK` do banco só existe enquanto a transação de criação ainda está aberta (antes do `COMMIT`).
Quando um usuário cancela um pedido já confirmado, abrimos uma **nova transação** que:
1. Trava a linha do pedido específico (`orderId`) para impedir cancelamento duplo simultâneo.
2. Verifica se o pedido ainda está `Confirmed` (se já estiver `Cancelled`, não devolve o estoque novamente).
3. Marca apenas aquele pedido como `Cancelled` (sem apagar histórico e sem afetar pedidos de outros clientes).
4. Soma de volta as quantidades dos itens daquele pedido no `Stock` de cada produto (voltando o status do produto para `Available` se estava `Exhausted`).

```mermaid
sequenceDiagram
    participant U as Usuário
    participant API as OrderService
    participant PG as PostgreSQL

    U->>API: POST /api/orders/{orderId}/cancel
    API->>PG: BEGIN (Nova Transação)
    API->>PG: Busca o Order com trava na linha (FOR UPDATE)
    PG-->>API: Order (Status = Confirmed, Itens = [Produto X: 10 un])

    alt Pedido já está Cancelled
        API->>PG: ROLLBACK
        API-->>U: 409 Conflict (Pedido já cancelado - não devolve estoque 2x)
    else Pedido está Confirmed
        API->>PG: UPDATE Orders SET Status = Cancelled WHERE Id = orderId
        API->>PG: UPDATE Products SET Stock = Stock + 10, Status = Available WHERE Id = X
        API->>PG: COMMIT
        API-->>U: 200 OK (Pedido cancelado e estoque devolvido)
    end
```

---

## Resumo Rápido

| Operação | Estratégia no PostgreSQL | Garantia |
| --- | --- | --- |
| **Criar pedido** | `BEGIN` + `UPDATE ... WHERE Stock >= qty` (ordenado por `ProductId`) + `INSERT Order/Items` + `COMMIT` | Zero *overselling*, zero *deadlock* e "tudo ou nada" em caso de falta de estoque. |
| **Cancelar pedido** | Nova transação + lock na linha do `Order` (`FOR UPDATE`) + `Status = Cancelled` + `Stock = Stock + qty` + `COMMIT` | Só cancela o pedido específico e nunca devolve o estoque duas vezes. |
| **Navegar catálogo** | `SELECT` normal (MVCC do PostgreSQL) | Leituras nunca travam durante compras simultâneas. |
