# ADR 0004 — SLA e timeout de chamada

**Status:** Aceito e aplicado (2026-12-24) · **Contexto:** Atendimento

Decisões grilladas (rodada 1, skill grill-with-docs), todas confirmadas:

- Q1 (b): varredura por **HostedService/BackgroundService** embutido (`FilaJob`, tick 1s) enviando `VerificarFilaCommand` pelo MediatR — sem Hangfire/Quartz; estado continua no event store, job só coordena.
- Q2 (c): senha chamada sem comparecimento após `TimeoutChamadaSegundos` volta `NaFila` **mantendo categoria e ordem de emissão**, contador `ReChamadas`; limite `CiclosMaximosRechamadas = 2`; ao estourar, **desistência automática** (`SenhaCancelada`).
- Q3 (a): SLA por categoria emite **fato** `AlertaSlaEstourado` uma única vez por senha (`SlaAlertado` no aggregate) — projeção do painel destaca (`slaEstourado` no DTO); sem reordenação automática da fila.
- Q4 (a): limiares em `appsettings.json` seção `Fila` (`TimeoutChamadaSegundos`, `SlaNormalSegundos`, `SlaPreferencialSegundos`, `TickSegundos`), options pattern (`FilaOptions`).
- Q5: fato `SenhaRetornouAFila`; Apply incrementa `ReChamadas` por replay.

Fatos novos: `SenhaRetornouAFila`, `AlertaSlaEstourado`. Repositório ganhou `SenhasEmStatus` (varredura global, índice por setor reusado).

## Observação (gate)

O `IDisposable` do `GateBehavior` (ADR 0003 emenda r5) **dispunha o semáforo estático na primeira requisição** — o container descarta behaviors por request e o gate morria (`ObjectDisposedException` na varredura seguinte). Corrigido para `Dispose()` no-op documentado: semáforo estático vive a vida do processo, OS reclaim no exit; interface mantida só pra satisfazer a regra de Resource Lifetime sem destruir o gate em runtime.
