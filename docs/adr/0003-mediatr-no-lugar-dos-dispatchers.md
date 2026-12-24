# ADR 0003 — MediatR no lugar dos dispatchers à mão

**Status:** Aceito e aplicado (2026-12-24) · **Contexto:** Atendimento

## Contexto

O repo roteava commands/queries com dispatchers à mão (`CommandDispatcher`/`QueryDispatcher` por reflection + `AddCqrs` escaneando assembly). Decidiu-se trocar **todos** pelo MediatR mais recente (15.0.0), conforme decisões grilladas:

- Q1 (a): commands e queries unificados em `IRequest<TResult>` + `IRequestHandler<T, TResult>`; `mediator.Send()` serve ambos. Interfaces marcadoras `ICommand`/`IQuery` e os dispatchers foram removidos.
- Q2 (b): pub/sub de eventos de domínio (`IEventSubscriber` no event store) **permanece à mão** — escopo do swap era só roteamento command/query; migrar projeção pra `INotification` não traz ganho agora.
- Q3 (c): nenhum `IPipelineBehavior` por enquanto; endpoints mantêm os catches 409/204/400 já aplicados (exceções de domínio chegam desembrulhadas pelo MediatR, verificado em teste).
- Q4 (a): handlers aceitam o lifetime **transient** padrão do MediatR; repositórios continuam singletons injetados.

## Registro

```csharp
builder.Services.AddMediatR(cfg => cfg.RegisterServicesFromAssembly(typeof(EmitirSenhaHandler).Assembly));
```

Pacote `MediatR` 15.0.0 nos projetos Application e Api. Handlers transient, `IMediator` transient por request.

## Consequências

- Roteamento por convenção (assembly scan) em vez de reflection própria; menos código de infra (`Dispatchers/` apagado).
- Endpoints injetam `IMediator` e chamam `mediator.Send(...)`; queries também passam por `Send` (MediatR não separa command/query no contrato).
- Contratos HTTP e eventos inalterados; smoke test validou 204/409/400/200 e política preferencial-FIFO após o swap.

## Emenda (OCR rodada 4)

O gate de commands (`SemaphoreSlim` serializando `Send`) vivia no dispatcher antigo e foi apagado junto com ele — regressão de concorrência (dupla-chamada, número duplicado, transferência intercalada). Fix: `GateBehavior<TRequest, TResponse>` (`IPipelineBehavior`, semáforo `static` compartilhado entre os tipos fechados) registrado como behavior aberto em `AddMediatR`. Contorna o Q3(c) original porque é gate de segurança, não behavior de log/exceção; queries também passam pelo gate (serialização inofensiva no demo).
