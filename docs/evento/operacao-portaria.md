# BC OperacaoPortaria (vertical Evento)

Linguagem: portaria, sala, setor, lote de entrada, capacidade, reentrada.
Política: release por capacidade — libera lotes conforme sala esvazia; não é FIFO puro.
Invariantes: sala por setor nunca acima da capacidade; reentrada só com pulseira/selo do setor; lote atual só liberado quando o anterior abaixo do teto.
Commands: AbrirPortaria, LiberarLoteEntrada, RegistrarEntrada, RegistrarSaida.
Fatos: PortariaAberta, LoteEntradaLiberado, EntradaRegistrada, SaidaRegistrada.
