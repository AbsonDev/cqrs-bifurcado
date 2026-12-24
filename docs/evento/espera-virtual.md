# BC EsperaVirtual (vertical Evento)

Linguagem: ingresso, lote, espera virtual, posição, checkout.
Política: FIFO por entrada na espera; lote liberado por vez pra checkout.
Invariantes: uma posição por comprador; lote esgota fecha a espera daquele lote; ordem de checkout preserva ordem da espera.
Commands: EntrarNaEspera, LiberarLote, Checkout.
Fatos: EntrouNaEspera, LoteLiberado, CheckoutRealizado.
