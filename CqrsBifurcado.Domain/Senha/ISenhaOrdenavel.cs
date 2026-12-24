namespace CqrsBifurcado.Domain;

/// <summary>
/// Contrato mínimo para ordenar pela política da fila: prioridade, emissão e número sequencial.
/// Vale tanto para o aggregate (<see cref="Senha"/>) quanto para projeções de leitura
/// (<c>SenhaRow</c>), para a ordem da fila ter fonte única.
/// </summary>
public interface ISenhaOrdenavel
{
    Prioridade Prioridade { get; }

    DateTime EmitidaEm { get; }

    int Numero { get; }
}
