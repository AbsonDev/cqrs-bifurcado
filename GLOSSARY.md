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
| `AtendenteCadastrado`/`AtendenteAlocado`/`AtendenteDesalocado` | fatos do ciclo de alocação |
| cliente | pessoa atendida; cadastro público no quiosco/TV (`POST /clientes`), aggregate `ClienteId`; `Agendamento` referencia por identidade |
| agendamento | reserva de horário de um serviço por cliente numa unidade (`Marcado`); cancelamento exige antecedência configurável; sem comparecimento além da grace vira `NoShow` |
| serviço | procedimento do catálogo por unidade (`ServicoId`), com duração, categoria/especialidade/sala e ciclo ativo/desativado |
| empresa | organização tenant do SaaS; onboarding cria tenant, unidade inicial e aggregate `EmpresaId` |
| unidade | filial/facility da empresa; hoje representada pelo setor inicial/extra da onboarding (`UnidadeId` = id do setor) |
| quiosco | terminal físico público de autosserviço: cadastra cliente e agenda sem credenciais (`POST /quiosque/agendamentos`) |
| no-show | cliente agendado não compareceu além da grace (`Fila:NoShowGraceMinutos`, 15min): varredura automática 5s ou manual operador `/agendamentos/{id}/no-show`; fato `AgendamentoNoShow`, estado terminal |
| `chamadaAtual` | campo do painel: senha em `Chamada` no momento + código do guichê (`guicheCodigo`) |
| lifecycle da senha | `NaFila` → `Chamada` → `EmAtendimento` → `Finalizada`; cancelada em `NaFila`/`Chamada`; timeout de chamada volta à fila até limite de rechamadas |
| tenant | isolamento SaaS: streams `tenant|id`, header `X-Tenant`, roles por tenant (`Admin@{tenant}`/`Operador@{tenant}`) |
| turno | escala do atendente (`Manha`/`Tarde`/`Noite`); um por turno, duplicata ou desescalar não-escalado é regra (`409`) |
| totem | código único do guichê dentro do setor (ex.: P1/U1/M1) |
| policy da fila | `FilaDeAtendimento`: ordem `CategoriaOrdem`, SLA `SlaPorCategoria`, limites configuráveis por tenant (`Tenants:{tenant}`) |
| value objects | `Endereco` (logradouro/numero/cidade/UF/CEP), `Cnpj`, `ClienteEmail` (local@domínio), `Guiche`, `Turno` — regras neles, aggregate guarda identidades |
| MediatR | biblioteca de mediator em processo que roteia commands/queries (ADR 0003) |

## Fatos principais (`*Events.cs`)

| Fato | Significado |
|---|---|
| `SenhaEmitida` | senha nasce `NaFila` com número sequencial por setor e prioridade |
| `SenhaChamada` | guichê chama; senha vai a `Chamada`, guichê ocupado até liberar |
| `AtendimentoIniciado`/`AtendimentoEncerrado` | comparecimento confirma chamada no mesmo guichê; ciclo `Chamada`→`EmAtendimento`→`Finalizada` |
| `SenhaTransferida` | atendimento migra para outro setor (senha vinculada, limite 2 saltos) |
| `SenhaCancelada` | desistência ou timeout (`Motivo`) |
| `ServicoCadastrado`/`ServicoEditado`/`ServicoDesativado`/`ServicoReativado` | ciclo do catálogo |
| `ClienteCadastrado` | cadastro público do cliente |
| `EmpresaCriada` | onboarding da empresa/tenant |
| `SetorCriado` | setor/unidade nasce com guichês e endereço |
| `AtendenteCadastrado`/`AtendenteAlocado`/`AtendenteDesalocado`/`AtendenteEscalado`/`AtendenteDesescalado` | ciclo de alocação e escala |
| `AgendamentoMarcado`/`AgendamentoCancelado`/`AgendamentoNoShow`/`AgendamentoAtendido` | ciclo do agendamento (`Marcado`/`Cancelado`/`NoShow`/`Atendido`) |
