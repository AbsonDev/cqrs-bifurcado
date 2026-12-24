# CODING STANDARDS

Lido pelo agente revisor durante revisão (não pelo implementador). Regras de julgamento que nenhum guardrail automatizado substitui.

1. **RootNamespace vs aggregate/classe principal**: o nome raiz do projeto (csproj `RootNamespace`/pasta) não deve igualar o nome de uma classe/aggregate principal do BC — colisão `namespace X` vs `class X` dentro dele força qualificações (`Domain.X`) e confunde revisores. Prefixo de BC em host monolito multi-BC é aceitável e esperado; o nome da DLL não precisa carregar o nome do aggregate.
2. **Uma declaração namespace por arquivo**: file-scoped, sem blocos aninhados; o guardrail de CI já falha >1, mas revisor confirma se a separação esconde acoplamento.
3. **Exceções de domínio**: `Regra*Exception` herda de `InvalidOperationException` só quando a borda já trata `InvalidOperationException` como 400; catches derivado-primeiro obrigatórios (Regra antes de Invalid) — padrão repetido em endpoints, revisor verifica ordem.
4. **Mensagens de regra de negócio no aggregate**: invariante rejeitada antes do emit; mensagem do `409` deve nomear a regra, não o efeito (ex.: "Guichê ocupado com a senha N.", não "Operação inválida").
