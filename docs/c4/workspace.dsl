workspace "Fila SaaS" "Engine único de fila de atendimento multitenant" {

    model {
        cliente = person "Cliente" "Pega senha/agendamento e acompanha o painel"
        operador = person "Operador" "Atende nos guichês"
        admin = person "Admin empresa" "Gerencia atendentes, unidades e escala"
        dev = person "Integrador" "Consome a API via Swagger/Scalar"

        fila = softwareSystem "Fila SaaS" "Engine único de fila multitenant" {
            browser = container "Web/Mobile" "Navegador, totem e TV do painel" "SPA/HTML"
            api = container "Api host" "Endpoints minimal API + MediatR + Identity/JWT + Scalar" "ASP.NET Core 11"
            dominio = container "Domínio" "Aggregates event-sourced: Senha, Setor, Atendente, Agendamento" ".NET 11" {
                senha = component "Senha" "Aggregate root event-sourced da senha" "Aggregate"
                setor = component "Setor" "Aggregate root: unidades e guichês" "Aggregate"
                atendente = component "Atendente" "Aggregate root: atendentes e escala" "Aggregate"
                agendamento = component "Agendamento" "Aggregate root do agendamento" "Aggregate"
                servico = component "Servico" "Aggregate root do catálogo (exame/consulta)" "Aggregate"
                empresa = component "Empresa" "Aggregate root da empresa (tenant)" "Aggregate"
                filaPolicy = component "FilaDeAtendimento" "Domain service: política da fila" "DomainService"
                repositorios = component "Repositórios" "Interfaces por aggregate" "Repository"

                agendamento -> servico "referencia ServicoId"
                setor -> empresa "pertence ao tenant"
            }
            aplicacao = container "Application" "Casos de uso CQRS via MediatR, políticas por tenant" ".NET 11"
            infra = container "Infrastructure" "Event store chaveado tenant|id, repositórios, buckets" ".NET 11"
            authdb = container "Auth store" "Identity EF InMemory (demo)" "EF Core InMemory"
        }

        cliente -> browser "Acompanha painel"
        browser -> api "HTTP/JSON, X-Tenant"
        operador -> api "Opera fila"
        admin -> api "Gestão"
        dev -> api "OpenAPI/Scalar"
        api -> dominio "Commands/queries"
        dominio -> aplicacao "Handlers"
        aplicacao -> infra "Eventos"
        api -> authdb "Identity"
    }

    views {
        systemcontext fila {
            include *
        }
        container fila {
            include *
        }
        component dominio {
            include *
        }
    }
}
