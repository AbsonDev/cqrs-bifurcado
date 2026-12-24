# cqrs-bifurcado

Exemplo prático de **CQRS** (Command Query Responsibility Segregation) em **.NET 11**, com o domínio de pedidos usado na explicação do padrão.

A ideia: **um modelo para escrever (Commands), outro para ler (Queries)** — cada lado com suas próprias regras, seu próprio modelo de dados e seu próprio ritmo.

## Como rodar

```bash
cd CqrsBifurcado.Api
dotnet run --urls http://localhost:5099
```

Requer o SDK .NET 11 (`net11.0`).

## Endpoints

| Método | Rota | Lado | O que faz |
|---|---|---|---|
| POST | `/orders` | Command | cria pedido (valida itens, calcula total) |
| POST | `/orders/{id}/cancel` | Command | cancela pedido (regra: só Draft/Confirmed) |
| GET | `/orders?status=Draft` | Query | lista pedidos via modelo de leitura |
| GET | `/orders/{id}` | Query | detalhe do pedido |
| GET | `/orders/dashboard` | Query | painel denormalizado (totais por status) |

## Estrutura

```
CqrsBifurcado.Api/
├── Commands/          # intenções de escrita + handlers + regras de negócio
│   ├── CreateOrder.cs
│   └── CancelOrder.cs
├── Queries/           # leituras puras + handlers + DTOs prontos pra tela
│   ├── ListOrders.cs
│   ├── GetOrderById.cs
│   └── Dashboard.cs
├── Dispatchers/       # roteia command/query até o handler (sem MediatR)
├── Domain/            # entidade do lado da escrita (normalizada)
└── Persistence/      # banco de escrita (normalizado) + modelo de leitura (denormalizado)
```

## O que o exemplo mostra

**Lado da escrita (Commands)** — validação, regras de negócio e mudança de estado:

- criar pedido exige cliente, ao menos um item, quantidade > 0 e preço >= 0
- cancelar só funciona em pedidos `Draft` ou `Confirmed`; qualquer outro status devolve `409` com o motivo
- o handler devolve **pouco** (`orderId` + total), nunca dados de consulta

**Lado da leitura (Queries)** — sem efeitos colaterais, devolve DTOs achatados:

- `OrderSummaryDto` / `OrderDetailDto` / `DashboardDto` prontos para a tela, sem joins e sem entidades de domínio expostas
- o `GET /orders/dashboard` calcula agregados direto do modelo denormalizado

**Dois modelos de dados:**

- `InMemoryOrderStore` guarda entidades normalizadas (lado da escrita)
- `OrderReadModel` mantém linhas denormalizadas por tela (lado da leitura)

Quando um command executa, projeta o novo estado no modelo de leitura (`readModel.Apply(order)`). Numa aplicação real essa sincronia viria de eventos (Event Sourcing, fila, broker) — aqui é síncrona em memória só para manter o exemplo enxuto.

## Testando com curl

```bash
# cria pedido
curl -X POST localhost:5099/orders -H 'Content-Type: application/json' \
  -d '{"customer":"Abson","items":[{"sku":"NOTE-1","quantity":2,"unitPrice":1500}]}'

# cancela
curl -X POST localhost:5099/orders/{orderId}/cancel

# painel
curl localhost:5099/orders/dashboard
```

