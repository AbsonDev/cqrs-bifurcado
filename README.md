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
CqrsBifurcado.Domain/          # núcleo: aggregate, value objects, eventos, repositório (interfaces)
CqrsBifurcado.Application/     # casos de uso CQRS: commands/queries + handlers que orquestram
CqrsBifurcado.Infrastructure/ # bancos em memória, projeção do modelo de leitura
CqrsBifurcado.Api/             # borda: endpoints finos + dispatchers + DI (composition root)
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

Quando um command executa, o application service publica um **evento de domínio** (`OrderCreatedEvent`, `OrderCancelledEvent`) e a projeção denormaliza o modelo de leitura a partir dele. Aqui é síncrono em memória; numa aplicação real os eventos iriam para fila/broker (event sourcing, outbox).

## Clean Architecture + DDD no exemplo

**Regra de dependência: tudo aponta para o centro.** O `Domain` não referencia nada; `Application` depende só do `Domain`; `Infrastructure` e `Api` dependem das camadas internas.

- **Domain** — aggregate `Order` (raiz única, invariantes no factory `Create` e na transição `Cancel`), value objects `CustomerName`/`OrderItem` (validam na criação), interface `IOrderRepository` com intenção de domínio, eventos de domínio como fatos concluídos (`OrderCreatedEvent`, `OrderCancelledEvent`).
- **Application** — os handlers CQRS são application services: traduzem o payload da borda para value objects, chamam o aggregate, persistem pelo repositório e publicam os eventos. As queries leem só o modelo de leitura (`IOrderReadModel`), sem tocar no lado da escrita.
- **Infrastructure** — implementa o repositório em memória e a projeção `OrderReadModelProjection`, que consome os eventos de domínio e denormaliza o modelo de leitura.
- **Api** — endpoints finos que delegam aos dispatchers; composition root (registro de DI) só aqui.

## Event Sourcing no exemplo

O event store append-only (`InMemoryEventStore`) virou **a fonte da verdade do lado da escrita**:

- o aggregate emite fatos (`Order.Create` emite `OrderCreatedEvent`, `Order.Cancel()` emite `OrderCancelledEvent`) em vez de só mudar propriedades;
- o repositório (`EventSourcedOrderRepository`) **reidrata o aggregate por replay do histórico** (`Rehydrate`) e "salvar" é anexar os fatos novos;
- o modelo de leitura é uma **projeção inscrita nos fatos** (`OrderReadModelProjection` como `IEventSubscriber`): se inscreve no event store e denormaliza conforme os eventos chegam — por isso os handlers de command não chamam mais a projeção diretamente;
- bônus do padrão: auditoria natural (todo fato ficou gravado), replay pra debugging/temporal queries e rebuild do read model do zero.

Numa aplicação real: event store num banco de verdade (ou broker), snapshots pra não replayar o histórico inteiro sempre, e versão/stream por aggregate id. Aqui é memória pra manter o exemplo enxuto.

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

