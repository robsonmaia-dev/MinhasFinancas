using MinhasFinancas.Dominio.Entidades;

namespace MinhasFinancas.Aplicacao.Interfaces;

/// <summary>
/// Define o contrato de persistência para contas financeiras.
/// </summary>
public interface IContaRepositorio
{
    /// <summary>
    /// Salva uma nova conta.
    /// </summary>
    Task Salvar(Conta conta, CancellationToken cancellationToken = default);

    /// <summary>
    /// Atualiza os dados de uma conta existente.
    /// </summary>
    Task Atualizar(Conta conta, CancellationToken cancellationToken = default);

    /// <summary>
    /// Obtém uma conta pelo seu identificador.
    /// </summary>
    Task<Conta?> ObterPorId(Guid id, CancellationToken cancellationToken = default);

    /// <summary>
    /// Lista todas as contas cadastradas.
    /// </summary>
    Task<List<Conta>> ObterTodas(CancellationToken cancellationToken = default);
}
