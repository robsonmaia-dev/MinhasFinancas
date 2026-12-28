using MinhasFinancas.Dominio.Entidades;

namespace MinhasFinancas.Aplicacao.Interfaces;

/// <summary>
/// Define o contrato de persistência para dívidas e suas parcelas.
/// </summary>
public interface IDividaRepositorio
{
    /// <summary>
    /// Salva uma nova dívida com suas parcelas.
    /// </summary>
    Task Salvar(Divida entidade, CancellationToken cancellationToken = default);

    /// <summary>
    /// Atualiza uma dívida e suas parcelas.
    /// </summary>
    Task Atualizar(Divida entidade, CancellationToken cancellationToken = default);

    /// <summary>
    /// Obtém uma dívida pelo identificador carregando suas parcelas.
    /// </summary>
    Task<Divida?> ObterPorId(Guid id, CancellationToken cancellationToken = default);

    /// <summary>
    /// Lista todas as dívidas cadastradas carregando suas parcelas.
    /// </summary>
    Task<List<Divida>> ObterTodos(CancellationToken cancellationToken = default);
}
