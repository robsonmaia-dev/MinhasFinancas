using MinhasFinancas.Dominio.Entidades;

namespace MinhasFinancas.Aplicacao.Interfaces;

/// <summary>
/// Define o contrato de persistência para despesas recorrentes.
/// </summary>
public interface IDespesaRecorrenteRepositorio
{
    /// <summary>
    /// Salva uma nova despesa recorrente.
    /// </summary>
    Task Salvar(DespesaRecorrente entidade, CancellationToken cancellationToken = default);

    /// <summary>
    /// Atualiza uma despesa recorrente existente.
    /// </summary>
    Task Atualizar(DespesaRecorrente entidade, CancellationToken cancellationToken = default);

    /// <summary>
    /// Obtém uma despesa recorrente pelo seu identificador.
    /// </summary>
    Task<DespesaRecorrente?> ObterPorId(Guid id, CancellationToken cancellationToken = default);

    /// <summary>
    /// Lista somente as despesas recorrentes ativas.
    /// </summary>
    Task<List<DespesaRecorrente>> ObterAtivas(CancellationToken cancellationToken = default);

    /// <summary>
    /// Lista todas as despesas recorrentes cadastradas.
    /// </summary>
    Task<List<DespesaRecorrente>> ObterTodos(CancellationToken cancellationToken = default);
}
