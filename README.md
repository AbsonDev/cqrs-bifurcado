# cqrs-bifurcado

Engine único e genérico de **fila de atendimento** em **.NET 11** — SaaS multiempresa: CQRS + Clean Architecture + DDD + Event Sourcing, com política customizável por tenant sem DLL por vertical.

O design completo (linguagem ubígua, aggregates, invariantes, estados) está em [`docs/atendimento-design.md`](docs/atendimento-design.md); decisões arquiteturais em [`docs/adr/`](docs/adr/); regras de julgamento para revisão em [`CODING_STANDARDS.md`](CODING_STANDARDS.md).

## Como rodar

```bash
cd CqrsBifurcado.Api
dotnet run --urls http://localhost:5099
```

Requer o SDK .NET 11 (`net11.0`) e **`Jwt:Key`** (appsettings/ambiente) para o auth JWT. Empresas seedadas na startup: `default` e `acme` — setores Caixa (P1/P2) e Suporte (S1) por tenant, streams isoladas por `tenant|id`.

Ciclo da senha do usuário: `/auth/register`, `/auth/login` (JWT), `/auth/change-password` (autenticado, header `X-Tenant` incluso), `/auth/forgot-password` + `/auth/reset-password` (token na resposta do demo; em produção vai por email). ConfirmEmail/lockout desligados no demo.

Admin demo (**Development/Demo apenas, nunca produção**): rotas admin (`/atendentes*`, `/empresas/{tenant}/unidades`, `/servicos*`) exigem `Admin@{tenant}`, e nenhum usuário real existe com esse papel. Para testes/demo a startup seeda `admin@acme.com` / senha `AdminPass123!`, tenant `acme`, papel `Admin@acme` — credencial pública de teste, documentada aqui; em produção não existe seed e o admin deve vir de provisionamento real. A senha chega pela config do ambiente `DemoAdmin:Password` (ex.: env `DemoAdmin__Password=AdminPass123!`, user-secrets ou appsettings local), nunca literal na fonte; sem config o seed pula com warning em Development/Demo.

Pra postmortem sem re-run, teie o log do servidor:

```bash
dotnet run --urls http://localhost:5099 2>&1 | tee /tmp/api.log
```

Todo request leva o tenant no header **`X-Tenant`** (padrão `default`); token JWT exige o mesmo tenant do header (`403` em divergência).

## Endpoints

| Método | Rota | Lado |
|---|---|---|
| POST | `/senhas` `{setorId, prioridade}` | Command — emite senha (número sequencial por setor) |
| POST | `/guiches/{guicheId}/chamar` `{setorId}` | Command — chama próxima; agendado devido na janela `Fila:PrecedenciaAgendadoMinutos` (padrão 15min) tem precedência (`409 Aguardar agendado…`) |
| POST | `/senhas/{id}/comparecer` `{guicheId}` | Command — inicia atendimento (só no guichê que chamou) |
| POST | `/senhas/{id}/encerrar` | Command — finaliza atendimento |
| POST | `/senhas/{id}/desistir` | Command — desistência (só NaFila/Chamada) |
| POST | `/senhas/{id}/transferir` `{setorDestino}` | Command — transfere atendimento p/ outro setor (senha vinculada, limite 2 saltos) |
| POST | `/atendentes` / alocar / desalocar / escalar / desescalar | Command — gestão de atendentes (**admin do tenant**) |
| POST | `/agendamentos` (+ `/cancelar`, `/atender`, `/no-show`) | Command — agendamento: cancelamento 2h de antecedência, capacidade `Fila:TetoAgendamentosPorHorario` (padrão 5/horário); no-show manual do operador, varredura automática além da grace `Fila:NoShowGraceMinutos` (padrão 15min) |
| POST | `/empresas` | Command — onboarding de empresa (tenant dinâmico, público) |
| POST | `/empresas/{tenantId}/unidades` | Command — unidade extra (**admin do tenant**) |
| POST | `/clientes` `{nome, email, telefone?}` | Command — onboarding público: autocadastro do cliente no tenant (AllowAnonymous, header `X-Tenant`) |
| GET | `/setores`, `/painel/{setorId}` | Query — públicos (TV/quiosque) |
| GET | `/atendentes?setorId=` | Query — atendentes por setor (**admin**) |
| POST | `/auth/*` | Identity — register/login/change/forgot/reset (AllowAnonymous) |

**Breaking** `/agendamentos`: body `clienteEmail` -> `clienteId` (Guid do cliente). O cliente deve estar cadastrado no tenant do header (`POST /clientes`); id inexistente devolve `400` `Cliente não encontrado.` O fato `AgendamentoMarcado` referencia o cliente por identidade (`ClienteId`).

Prioridade: `0` = Normal, `1` = Preferencial; ordem e tetos SLA por tenant em `Fila.CategoriaOrdem` / `Fila.SlaPorCategoria` + `Tenants:{tenant}` (chaves de config mantidas).

## Arquitetura

```
CqrsBifurcado.Domain/          # aggregates Senha/Setor/Atendente/Agendamento, value objects, policies, repositórios (interfaces)
CqrsBifurcado.Application/     # casos de uso CQRS via MediatR; política por tenant (TenantPolicyResolver)
CqrsBifurcado.Infrastructure/ # event store append-only chaveado tenant|id, repositórios event-sourced, buckets por tenant
CqrsBifurcado.Api/             # endpoints finos + MediatR + Identity/JWT + composition root; host monolito multi-BC didático
```

Regra de dependência: tudo aponta pro centro. A fila de negócio **não é fila de broker** — é estado event-sourced; mensageria (RabbitMQ/MassTransit) entraria depois nas bordas, com outbox, quando multi-serviço de verdade. Projeções (painel, atendentes) **reidratam por tenant no escopo da request** — sem subscribers ao vivo, isolamento cross-tenant por construção. Guardrails: CI (`.github/workflows/ci.yml`) roda build, format, banned async-blocking, namespace duplo e `dotnet test` — incluindo o teste de isolamento multitenant.

## Ciclo testado

emitir → chamar (política configurada) → comparecer no guichê errado nega → atender → encerrar; desistir de senha cancelada nega; transferir só de `EmAtendimento` gera vinculada no destino (limite 2 saltos); timeout de chamada retorna à fila até 2 ciclos, terceiro cancela; SLA por prioridade alerta único no painel; guichê ocupado desde a chamada; agendado devido na janela precede senha até atendido; tenant A não vê dados de B (teste no CI).


## Breaking: rename `Categoria` → `Prioridade` (senha)

Wire (quebra contratos existentes):
- `POST /senhas` body: campo `categoria` → `prioridade` (enum `0` Normal / `1` Preferencial, mesmo encoding).
- `GET /painel/{setorId}` payload: campo `categoria` (string) → `prioridade` em cada item da fila.
- Fato `SenhaEmitida` / `AlertaSlaEstourado`: propriedade `Categoria` → `Prioridade` (event sourcing em memória; replay precisa do código atual).

Mantido (não quebra): chaves de config `Fila.CategoriaOrdem`, `Fila.SlaPorCategoria`, `Tenants:{tenant}:CategoriaOrdem`/`SlaPorCategoria` e valores `Normal`/`Preferencial`; campo `categoria` do catálogo de **serviços** (`/servicos*`) continua sendo string `categoria`, sem relação com a senha.
