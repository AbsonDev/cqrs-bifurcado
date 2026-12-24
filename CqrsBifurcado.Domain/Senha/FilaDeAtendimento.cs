namespace CqrsBifurcado.Domain;

/// <summary>
/// Domain Service: operação que envolve várias senhas (política da fila)
/// e não pertence naturalmente a uma única entidade.
/// </summary>
public sealed class FilaDeAtendimento(ISenhaRepository senhas, IAgendamentoRepository agenda, IEnumerable<Prioridade> ordemPrioridades, int precedenciaAgendadoMinutos) : IFilaDeAtendimento
{
    /// <summary>inv10: saltos máximos da cadeia de vinculadas (terceiro salto é regra de negócio).</summary>
    public const int LimiteSaltosVinculadas = 2;

    /// <summary>
    /// Política customizável: ordem das prioridades vem da configuração (chave CategoriaOrdem);
    /// FIFO por emissão dentro da prioridade. Extensão futura: strategy por regra.
    /// </summary>
    public async Task<Senha?> ProximaDaFila(Guid setorId, CancellationToken ct = default)
    {
        var todas = await senhas.SenhasDoSetor(setorId, ct);
        var elegiveis = todas.Where(s => s.Status == SenhaStatus.NaFila).ToList();

        return OrdenarElegiveis(elegiveis).FirstOrDefault();
    }

    /// <summary>
    /// Política da fila num método só: elegíveis ordenados por <c>CategoriaOrdem</c> (tenant),
    /// FIFO por emissão, número sequencial como critério final. Fonte única da ordem:
    /// domínio (chamada) e leitura (painel) consomem o mesmo método.
    /// </summary>
    public IReadOnlyList<TSenha> OrdenarElegiveis<TSenha>(IEnumerable<TSenha> elegiveis) where TSenha : ISenhaOrdenavel
    {
        var ordem = ordemPrioridades.ToList();

        return elegiveis
            .OrderBy(s =>
            {
                var idx = ordem.IndexOf(s.Prioridade);
                return idx >= 0 ? idx : int.MaxValue;
            })
            .ThenBy(s => s.EmitidaEm)
            .ThenBy(s => s.Numero)
            .ToList();
    }

    /// <summary>
    /// Número sequencial do setor: fonte única do Max+1 que EmitirSenha e TransferirSenha duplicavam.
    /// </summary>
    public async Task<int> ProximoNumero(Guid setorId, CancellationToken ct = default)
    {
        var todas = await senhas.SenhasDoSetor(setorId, ct);
        return todas.Count == 0 ? 1 : todas.Max(s => s.Numero) + 1;
    }

    /// <summary>
    /// inv9: guichê ocupado desde a chamada — uma senha por guichê no ciclo chamada→atendimento;
    /// estado derivado das senhas (SenhasPorGuiche), sem fatos extras. Guard antes do emit.
    /// </summary>
    public async Task GarantirGuicheLivre(Guid guicheId, CancellationToken ct = default)
    {
        var vivas = await senhas.SenhasPorGuiche(guicheId, ct);
        if (vivas.Count > 0)
            throw new RegraDeNegocioException($"Guichê ocupado com a senha {vivas[0].Numero}.");
    }

    /// <summary>
    /// inv10: limite de transferências — cadeia de vinculadas com no máximo
    /// <see cref="LimiteSaltosVinculadas"/> saltos; o salto excedente (ou ciclo) é regra de negócio.
    /// Replayável: derivado da cadeia de VinculadaA reidratada.
    /// </summary>
    public async Task GarantirLimiteTransferencias(Guid senhaId, CancellationToken ct = default)
    {
        var profundidade = await ProfundidadeCadeia(senhaId, ct);
        if (profundidade + 1 > LimiteSaltosVinculadas)
            throw new RegraDeNegocioException("Limite de transferências excedido.");
    }

    /// <summary>
    /// Precedência de agendado devido: janela (config Fila:PrecedenciaAgendadoMinutos) em volta de agora;
    /// guard antes do emit da chamada.
    /// </summary>
    public async Task GarantirSemAgendadoDevido(Guid setorId, DateTime agora, CancellationToken ct = default)
    {
        var janela = TimeSpan.FromMinutes(precedenciaAgendadoMinutos);
        var devidos = await agenda.AgendamentosDevidos(setorId, agora, janela, ct);
        if (devidos.Count > 0)
            throw new RegraDeNegocioException($"Aguardar agendado das {devidos[0].DataHora:HH:mm}.");
    }

    /// <summary>Saltos de transferência até a raiz da cadeia de vinculadas (replayável).</summary>
    public async Task<int> ProfundidadeCadeia(Guid senhaId, CancellationToken ct = default)
    {
        var profundidade = 0;
        var atual = senhaId;
        var visitados = new HashSet<Guid>();

        while (true)
        {
            if (!visitados.Add(atual)) break;
            if (profundidade > 10) break;

            var senha = await senhas.GetAsync(atual, ct);
            if (senha is null || senha.VinculadaA is null) break;

            atual = senha.VinculadaA.Value;
            profundidade++;
        }

        return profundidade;
    }
}
