# Code diagrams (C4 level 4)

O DSL do Structurizr não modela classes; o nível code fica como diagramas de classe Mermaid (renderizam nativo no GitHub).

## Aggregate Senha

```mermaid
classDiagram
    class Senha {
        +Guid Id
        +Guid SetorId
        +Prioridade Prioridade
        +int Numero
        +SenhaStatus Status
        +Guid? GuicheChamada
        +Guid? GuicheAtendimento
        +DateTime EmitidaEm
        +DateTime UltimaChamadaEm
        +int ReChamadas
        +bool SlaAlertado
        +Emitir() Senha
        +Chamar(guicheId)
        +IniciarAtendimento(guicheId)
        +Encerrar()
        +Desistir()
        +Transferir(setorDestino)
        +VerificarTimeout(agora, limite)
        +VerificarSla(agora, teto)
    }
    class SenhaEmitida
    class SenhaChamada
    class AtendimentoIniciado
    class AtendimentoEncerrado
    class SenhaCancelada
    class SenhaRetornouAFila
    class AlertaSlaEstourado
    Senha "1" --> "*" SenhaEmitida : emite
    Senha "1" --> "*" SenhaChamada : emite
    Senha "1" --> "*" AtendimentoIniciado : emite
    Senha "1" --> "*" AtendimentoEncerrado : emite
    Senha "1" --> "*" SenhaCancelada : emite
    Senha "1" --> "*" SenhaRetornouAFila : emite
    Senha "1" --> "*" AlertaSlaEstourado : emite
```

Ciclo: `NaFila -> Chamada -> EmAtendimento -> Finalizada`; desistência de `NaFila`/`Chamada` cancela; timeout retorna à fila até 2 ciclos e o terceiro cancela; SLA alerta único.

## Setor e entidades

```mermaid
classDiagram
    class Setor {
        +Guid Id
        +string Nome
        +Endereco Endereco
        +Guiches
        +Criar() Setor
        +TemGuicho(id) bool
        +CodigoDoGuicho(id) string?
    }
    class Guiche {
        +Guid Id
        +string Codigo
    }
    class Endereco {
        +string Logradouro
        +string Numero
        +string Cidade
        +string Uf
        +string Cep
    }
    Setor "1" *-- "*" Guiche : entidade
    Setor "1" *-- "1" Endereco : VO
```

## Atendente e escala

```mermaid
classDiagram
    class Atendente {
        +Guid Id
        +Guid SetorId
        +string Nome
        +Guid? GuicheId
        +Turnos
        +Cadastrar() Atendente
        +Alocar(guicheId)
        +Desalocar()
        +Escalar(turno)
        +Desescalar(turno)
    }
    class Turno {
        <<enum>> Manha, Tarde, Noite
    }
    Atendente "1" --> "*" Turno : escala
```

## Agendamento

```mermaid
classDiagram
    class Agendamento {
        +Guid Id
        +Guid UnidadeId
        +string ClienteEmail
        +DateTime DataHora
        +Guid ServicoId
        +AgendamentoStatus Status
        +Marcar() Agendamento
        +Cancelar(agora)
        +Atender(agora)
    }
    class AgendamentoStatus {
        <<enum>> Marcado, Confirmado, Cancelado, NoShow, Atendido
    }
```

## Serviço (catálogo)

```mermaid
classDiagram
    class Servico {
        +Guid Id
        +Guid UnidadeId
        +string Nome
        +int DuracaoMinutos
        +Cadastrar() Servico
    }
    class ServicoCadastrado
    Servico "1" --> "*" ServicoCadastrado : emite
    Agendamento "1" --> "1" Servico : servicoId
```
