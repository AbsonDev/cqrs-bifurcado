workspace "Fila SaaS" "Engine único de fila de atendimento multitenant" {

    model {
        fila = softwareSystem "Fila SaaS" {
            tags "sistema"
        }

        cliente = person "Cliente" "Pega senha/agendamento e acompanha o painel" {
            tags "person"
        }
        operador = person "Operador" "Atende nos guichês" {
            tags "person"
        }
        admin = person "Admin empresa" "Gerencia atendentes, unidades e escala" {
            tags "person"
        }
        dev = person "Integrador" "Consome a API via Swagger/Scalar" {
            tags "person"
        }

        browser = container "Web/Mobile" "Navegador, totem e TV do painel" "SPA/HTML" {
            tags "container"
        }
        api = container "Api host" "Endpoints minimal API + MediatR + Identity/JWT + Scalar" "ASP.NET Core 11" {
            tags "container"
        }
        dominio = container "Domínio" "Aggregates event-sourced: Senha, Setor, Atendente, Agendamento" ".NET 11" {
            tags "container"
        }
        aplicacao = container "Application" "Casos de uso CQRS via MediatR, políticas por tenant" ".NET 11" {
            tags "container"
        }
        infra = container "Infrastructure" "Event store chaveado tenant|id, repositórios, buckets por tenant" ".NET 11" {
            tags "container"
        }
        authdb = container "Auth store" "Identity EF InMemory (demo)" "EF Core InMemory" {
            tags "container"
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
        systemcontext fila "Contexto do sistema" {
            include *
            autolayout lr
        }
        container fila "Containers" {
            include *
            autolayout lr
        }
        theme default
    }
}
