# GLOSSARY — BC Atendimento

Contexto único neste repo: **Atendimento** (fila de atendimento). Termos consolidados de `docs/atendimento-design.md`; decisões arquiteturais em `docs/adr/`.

| Termo | Significado |
|---|---|
| senha | ticket de atendimento, identidade do cliente na fila |
| setor | área de atendimento, dono da fila |
| guichê | ponto de atendimento dentro de um setor |
| atendente | pessoa que opera o guichê |
| prioridade | Normal ou Preferencial, define a ordem na fila |
| chamada | guichê chama a próxima senha elegível |
| comparecimento | cliente se apresenta ao guichê após a chamada |
| desistência | cliente sai da fila antes de ser atendido |
| transferência | atendimento em curso migra para outro setor (senha vinculada) |
| painel | projeção pública do estado das filas |
| timeout de chamada | sem comparecimento no prazo, senha volta à fila (ADR 0004) |
| SLA de espera | teto por prioridade; estouro emite `AlertaSlaEstourado` |
| `SenhaRetornouAFila` | fato: senha voltou à fila após timeout |
| `AlertaSlaEstourado` | fato: SLA de espera estourado |
| `SenhaCancelada` | fato: senha cancelada; `Motivo` = `Desistencia` (cliente desiste de `NaFila`/`Chamada`) ou `TimeoutAutoCancel` (timeout de chamada estoura o limite de rechamadas, ADR 0004) |
| atendente | pessoa que opera o guichê; pertence a um setor |
| `AtendenteCadastrado`/`AtendenteAlocado`/`AtendenteDesalocado` | fatos do ciclo de alocação |
| MediatR | biblioteca de mediator em processo que roteia commands/queries (ADR 0003) |
