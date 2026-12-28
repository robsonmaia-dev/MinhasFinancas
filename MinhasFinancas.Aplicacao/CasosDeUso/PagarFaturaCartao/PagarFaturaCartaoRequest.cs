namespace MinhasFinancas.Aplicacao.CasosDeUso.PagarFaturaCartao;

/// <summary>
/// Dados necessários para quitar uma fatura de cartão de crédito usando uma conta.
/// </summary>
public record PagarFaturaCartaoRequest(
    Guid FaturaId,
    Guid ContaId,
    DateTime? DataPagamento = null
);
