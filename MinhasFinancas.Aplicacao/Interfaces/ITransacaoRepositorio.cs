using MinhasFinancas.Dominio.Entidades;

namespace MinhasFinancas.Aplicacao.Interfaces;

/// <summary>
/// Define o contrato de persistência para transações financeiras.
/// </summary>
public interface ITransacaoRepositorio
{
    /// <summary>
    /// Adiciona uma nova transação.
    /// </summary>
    Task Adicionar(Transacao transacao, CancellationToken cancellationToken = default);

    /// <summary>
    /// Atualiza uma transação existente.
    /// </summary>
    Task Atualizar(Transacao transacao, CancellationToken cancellationToken = default);

    /// <summary>
    /// Remove uma transação persistida.
    /// </summary>
    Task Remover(Transacao transacao, CancellationToken cancellationToken = default);

    /// <summary>
    /// Obtém uma transação pelo seu identificador.
    /// </summary>
    Task<Transacao?> ObterPorId(Guid id, CancellationToken cancellationToken = default);

    /// <summary>
    /// Lista as transações dentro do intervalo de datas informado.
    /// </summary>
    Task<List<Transacao>> ObterPorPeriodo(DateTime inicio, DateTime fim, CancellationToken cancellationToken = default);

    /// <summary>
    /// Lista todas as transações vinculadas a uma fatura específica.
    /// </summary>
    Task<List<Transacao>> ObterPorFaturaId(Guid faturaId, CancellationToken cancellationToken = default);

    /// <summary>
    /// Lista todas as parcelas pertencentes a um grupo de parcelamento.
    /// </summary>
    Task<List<Transacao>> ObterPorGrupoParcelamento(Guid grupoParcelamentoId, CancellationToken cancellationToken = default);

    /// <summary>
    /// Lista todas as transações vinculadas a uma despesa recorrente.
    /// </summary>
    Task<List<Transacao>> ObterPorDespesaRecorrente(Guid despesaRecorrenteId, CancellationToken cancellationToken = default);

    /// <summary>
    /// Verifica se já existe lançamento gerado por uma recorrência no mês e ano informados.
    /// </summary>
    Task<bool> ExisteRecorrenteNaCompetencia(Guid despesaRecorrenteId, int ano, int mes, CancellationToken cancellationToken = default);

    /// <summary>
    /// Lista todas as transações cadastradas.
    /// </summary>
    Task<List<Transacao>> ObterTodas(CancellationToken cancellationToken = default);
}
