namespace MinhasFinancas.Aplicacao.CasosDeUso.ConfirmarEfetivacaoTransacao;

/// <summary>
/// Dados necessários para efetivar uma receita ou despesa pendente em conta.
/// </summary>
public record ConfirmarEfetivacaoTransacaoRequest(
    Guid TransacaoId,
    DateTime? DataEfetivacao = null
);
