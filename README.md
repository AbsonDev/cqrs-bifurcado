# cqrs-bifurcado

Exemplo prático de **CQRS + Clean Architecture + DDD + Event Sourcing** em **.NET 11**, agora no domínio **Sistema de Fila de Atendimento** (bounded context "Atendimento").

O design completo (linguagem ubígua, aggregates, invariantes, estados) está em [`docs/atendimento-design.md`](docs/atendimento-design.md).

## Como rodar

```bash
cd CqrsBifurcado.Api
dotnet run --urls http://localhost:5099
```

Ciclo da senha do usuário: `/auth/register`, `/auth/login` (JWT), `/auth/change-password` (autenticado, header `X-Tenant` incluso), `/auth/forgot-password` + `/auth/reset-password` (token na resposta do demo; em produção vai por email). ConfirmEmail/lockout desligados no demo.

Pra postmortem sem re-run, teie o log do servidor:

```bash
dotnet run --urls http://localhost:5099 2>&1 | tee /tmp/api.log
```

Requer o SDK .NET 11 (`net11.0`). Setores e guichês são seedados na startup (`Caixa` com 2 guichês, `Suporte` com 1).

## Endpoints

| Método | Rota | Lado |
|---|---|---|
| POST | `/senhas` `{setorId, categoria}` | Command — emite senha (número sequencial por setor) |
| POST | `/guiches/{guicheId}/chamar` `{setorId}` | Command — chama próxima (política: preferencial antes de normal, FIFO por emissão) |
| POST | `/senhas/{id}/comparecer` `{guicheId}` | Command — inicia atendimento (só no guichê que chamou) |
| POST | `/senhas/{id}/encerrar` | Command — finaliza atendimento |
| POST | `/senhas/{id}/desistir` | Command — desistência (só NaFila/Chamada) |
| POST | `/senhas/{id}/transferir` `{setorDestino}` | Command — transfere atendimento p/ outro setor (gera senha vinculada) |
| GET | `/setores` | Query — setores seedados |
| GET | `/painel/{setorId}` | Query — painel denormalizado inscrito nos fatos |

Categoria: `0` = Normal, `1` = Preferencial.

## Arquitetura

```
CqrsBifurcado.Domain/          # aggregates Senha/Setor, value objects, policy (FilaDeAtendimento), repositórios (interfaces)
CqrsBifurcado.Application/     # casos de uso CQRS: commands/queries da fila
CqrsBifurcado.Infrastructure/ # event store append-only, repositórios event-sourced, projeção do painel inscrita nos fatos
CqrsBifurcado.Api/             # endpoints finos + MediatR (mediator.Send) + composition root
```

Regra de dependência: tudo aponta pro centro. A fila de negócio **não é fila de broker** — é estado event-sourced; mensageria (RabbitMQ/MassTransit) entraria depois nas bordas, com outbox.

## Ciclo testado

emitir → chamar (preferencial sai primeiro) → comparecer no guichê errado nega → atender → encerrar; desistir de senha cancelada nega; transferir só de `EmAtendimento` e gera senha vinculada no destino.
