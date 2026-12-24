# GLOSSARY-MAP

Repo multi-contexto. Um GLOSSARY.md por contexto; decisões system-wide em `docs/adr/`; decisões por contexto em `docs/adr/` local de cada contexto quando houver.

| Contexto | Onde vive | Notas |
|---|---|---|
| Atendimento | raiz (CqrsBifurcado.*) | balcão genérico: senha/guichê/atendente — template e primeiro segmento |
| EsperaVirtual | vertical Evento | fila de espera virtual pra compra de ingresso (checkout) |
| OperacaoPortaria | vertical Evento | entrada física por release de capacidade |
| Credenciamento | vertical Evento | lista fechada por pass/convite |

Decisão revisada (rollback do BC Banco): banco/varejo compartilham linguagem e invariantes de fila de balcão — **um engine só, política parametrizável**; BC novo só com divergência real de invariante (ex.: saúde, triagem inverte FIFO).
