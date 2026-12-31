using MinhasFinancas.Dominio.Entidades;

namespace MinhasFinancas.Aplicacao.Interfaces;

/// <summary>
/// Define o contrato de persistência para investimentos e seu histórico de movimentações.
/// </summary>
public interface IInvestimentoRepositorio
{
    /// <summary>
    /// Salva um novo investimento.
    /// </summary>
    Task Salvar(Investimento entidade, CancellationToken cancellationToken = default);

    /// <summary>
    /// Atualiza um investimento existente.
    /// </summary>
    Task Atualizar(Investimento entidade, CancellationToken cancellationToken = default);

    /// <summary>
    /// Remove um investimento e suas movimentações vinculadas.
    /// </summary>
    Task Remover(Investimento entidade, CancellationToken cancellationToken = default);

    /// <summary>
    /// Obtém um investimento pelo seu identificador.
    /// </summary>
    Task<Investimento?> ObterPorId(Guid id, CancellationToken cancellationToken = default);

    /// <summary>
    /// Lista todos os investimentos cadastrados.
    /// </summary>
    Task<List<Investimento>> ObterTodos(CancellationToken cancellationToken = default);

    /// <summary>
    /// Registra uma movimentação histórica do investimento.
    /// </summary>
    Task SalvarMovimentacao(AporteInvestimento movimentacao, CancellationToken cancellationToken = default);

    /// <summary>
    /// Lista as movimentações históricas de um investimento.
    /// </summary>
    Task<List<AporteInvestimento>> ObterMovimentacoesPorInvestimento(Guid investimentoId, CancellationToken cancellationToken = default);
}
