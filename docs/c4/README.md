# C4 docs

DSL: `workspace.dsl` (valida com o MCP Structurizr em http://127.0.0.1:3000/mcp ou `java -jar structurizr.war validate -w workspace.dsl`).
Diagramas de classe nível code: `code-diagrams.md`.
Export local (não comitar `site/`): `docker run --rm -v $(pwd)/../..:/repo ... export -w /repo/docs/c4/workspace.dsl -f static -o /repo/docs/c4/site`.
Postmortem do MCP server: `docker logs -f structurizr-mcp | tee /tmp/structurizr-mcp.log`.
