using MinhasFinancas.Dominio.Entidades;

namespace MinhasFinancas.Aplicacao.Interfaces;

/// <summary>
/// Define o contrato de persistência para cartões de crédito.
/// </summary>
public interface ICartaoRepositorio
{
    /// <summary>
    /// Salva um novo cartão de crédito.
    /// </summary>
    Task Salvar(CartaoCredito cartao, CancellationToken cancellationToken = default);

    /// <summary>
    /// Obtém um cartão pelo seu identificador.
    /// </summary>
    Task<CartaoCredito?> ObterPorId(Guid id, CancellationToken cancellationToken = default);

    /// <summary>
    /// Lista todos os cartões cadastrados.
    /// </summary>
    Task<List<CartaoCredito>> ObterTodos(CancellationToken cancellationToken = default);

    /// <summary>
    /// Atualiza os dados de um cartão existente.
    /// </summary>
    Task Atualizar(CartaoCredito cartao, CancellationToken cancellationToken = default);
}
