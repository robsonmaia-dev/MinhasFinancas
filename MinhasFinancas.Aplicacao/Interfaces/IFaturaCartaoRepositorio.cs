using MinhasFinancas.Dominio.Entidades;

namespace MinhasFinancas.Aplicacao.Interfaces;

/// <summary>
/// Define o contrato de persistência para faturas de cartão de crédito.
/// </summary>
public interface IFaturaCartaoRepositorio
{
    /// <summary>
    /// Salva uma nova fatura de cartão.
    /// </summary>
    Task Salvar(FaturaCartao fatura, CancellationToken cancellationToken = default);

    /// <summary>
    /// Atualiza uma fatura existente.
    /// </summary>
    Task Atualizar(FaturaCartao fatura, CancellationToken cancellationToken = default);

    /// <summary>
    /// Obtém uma fatura pelo seu identificador.
    /// </summary>
    Task<FaturaCartao?> ObterPorId(Guid id, CancellationToken cancellationToken = default);

    /// <summary>
    /// Obtém a fatura de um cartão para uma competência de vencimento específica.
    /// </summary>
    Task<FaturaCartao?> ObterPorCompetencia(Guid cartaoId, int ano, int mes, CancellationToken cancellationToken = default);

    /// <summary>
    /// Lista todas as faturas ainda não pagas de um cartão.
    /// </summary>
    Task<List<FaturaCartao>> ObterEmAbertoPorCartao(Guid cartaoId, CancellationToken cancellationToken = default);

    /// <summary>
    /// Lista todas as faturas de um cartão específico.
    /// </summary>
    Task<List<FaturaCartao>> ObterPorCartao(Guid cartaoId, CancellationToken cancellationToken = default);

    /// <summary>
    /// Lista todas as faturas com vencimento no mês e ano informados.
    /// </summary>
    Task<List<FaturaCartao>> ObterPorVencimentoNoMes(int ano, int mes, CancellationToken cancellationToken = default);

    /// <summary>
    /// Lista todas as faturas cadastradas.
    /// </summary>
    Task<List<FaturaCartao>> ObterTodas(CancellationToken cancellationToken = default);
}
