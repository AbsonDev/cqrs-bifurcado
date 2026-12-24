# Design: Sistema de Fila de Atendimento (bounded context "Atendimento")

## 1. Bounded Context

**Atendimento** — triagem, emissão, chamada e ciclo de vida das senhas de atendimento.
Um único BC por enquanto; setores são parte do mesmo contexto (transferência entre setores
continua dentro dele; cruzaria fronteiras só num futuro multi-serviço).

## 2. Linguagem ubíqua

| Termo | Significado |
|---|---|
| senha | ticket de atendimento, identidade do cliente na fila |
| setor | área de atendimento (ex.: caixa, suporte) — dono da fila |
| guichê | ponto de atendimento físico/lógico dentro de um setor |
| atendente | pessoa que opera o guichê |
| prioridade | Normal ou Preferencial, define a ordem na fila |
| chamada | guichê chama a próxima senha elegível |
| comparecimento | cliente se apresenta ao guichê após a chamada |
| desistência | cliente sai da fila antes de ser atendido |
| transferência | atendimento em curso migra para outro setor |
| painel | projeção pública do estado das filas (TV/quiosque) |

## 3. Aggregates e entidades

- **Senha** (aggregate root) — ciclo de vida do ticket. Stream por senha.
- **Setor** (aggregate root) — registro de guichês (entidades) do setor.
- Guichê: entidade dentro de Setor (id, código, atendente atual opcional).
- Value objects: NumeroDeSenha?, Prioridade (enum protegido por policy), SetorId ref por identidade.

## 4. Invariantes

1. Senha emitida nasce `NaFila` do setor destino, com prioridade e número sequencial por setor.
2. Chamada só de senha `NaFila`; uma senha chamada por no máximo um guichê por vez.
3. Comparecimento só confirma chamada **no mesmo guichê** que chamou.
4. Atendimento só inicia de `Chamada`; encerra só de `EmAtendimento`.
5. Desistência só de `NaFila` ou `Chamada`.
6. Política da fila: preferenciais antes de normais; FIFO por ordem de emissão dentro da prioridade.
7. Guichê só chama senhas do seu próprio setor.
8. Transferência só de `EmAtendimento`; encerra o atendimento origem e gera senha vinculada no destino.
9. **Guichê ocupado desde a chamada**: uma senha por guichê no ciclo chamada→atendimento; chama, comparece, atende ou encerra libera; timeout/retorno/cancelamento também liberam. Estado derivado das senhas (`SenhasPorGuiche`), sem fatos extras.
10. **Limite de transferências**: cadeia de vinculadas com no máximo 2 saltos; terceiro salto (ou ciclo) é regra de negócio (`409`).
11. **Atendente pertence a um setor** e só aloca guichê do próprio setor (`409`).
12. **Guichê com no máximo um atendente**; atendente com no máximo um guichê por vez (`AtendenteAlocado`/`AtendenteDesalocado`).
13. **Guichê é entidade do Setor** (id + código de totem único por setor, ex.: P1/P2/S1); `SetorCriado` carrega as entidades.
14. **Escala por turnos**: atendente escalado uma vez por turno (`Manha`/`Tarde`/`Noite`); duplicata ou desescalar turno não-escalado são regra de negócio (`409`).

## 5. Ciclo de estados da Senha

```
NaFila ──chamar──▶ Chamada ──comparecer──▶ EmAtendimento ──encerrar──▶ Finalizada
   │                  │                        │
   └──desistir──▶ Cancelada    (de Chamada também desiste)
```

## 6. Commands e fatos (Event Sourcing)

Commands: `EmitirSenha`, `ChamarProxima`, `RegistrarComparecimento`, `EncerrarAtendimento`, `DesistirDaFila`, `TransferirSenha`.
Fatos: `SenhaEmitida`, `SenhaChamada`, `AtendimentoIniciado`, `AtendimentoEncerrado`, `SenhaCancelada`, `SenhaTransferida`.

## 7. Camadas (Clean Architecture, igual ao repo)

- Domain: aggregates acima, policy da fila em domain service `FilaDeAtendimento`, interfaces de repositório com intenção.
- Application: handlers CQRS coordenam; domain service decide a próxima senha.
- Infrastructure: event store, repositórios, projeção do painel inscrita nos fatos.
- Api: endpoints finos `/senhas`, `/guiches/{id}/chamar-proxima`, `/painel/{setor}`.

RabbitMQ/MassTransit entra depois, nas bordas (integration events); por ora o event store em memória continua sendo a fonte da verdade.
