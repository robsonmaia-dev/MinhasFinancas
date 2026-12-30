using MinhasFinancas.Dominio.Entidades;

namespace MinhasFinancas.Aplicacao.Interfaces;

/// <summary>
/// Define o contrato de persistência para transferências entre contas.
/// </summary>
public interface ITransferenciaRepositorio
{
    /// <summary>
    /// Salva uma nova transferência.
    /// </summary>
    Task Salvar(Transferencia entidade, CancellationToken cancellationToken = default);

    /// <summary>
    /// Obtém uma transferência pelo seu identificador.
    /// </summary>
    Task<Transferencia?> ObterPorId(Guid id, CancellationToken cancellationToken = default);

    /// <summary>
    /// Remove uma transferência persistida.
    /// </summary>
    Task Remover(Transferencia entidade, CancellationToken cancellationToken = default);

    /// <summary>
    /// Lista todas as transferências cadastradas.
    /// </summary>
    Task<List<Transferencia>> ObterTodos(CancellationToken cancellationToken = default);
}
