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
    /// Lista todas as transferências cadastradas.
    /// </summary>
    Task<List<Transferencia>> ObterTodos(CancellationToken cancellationToken = default);
}
