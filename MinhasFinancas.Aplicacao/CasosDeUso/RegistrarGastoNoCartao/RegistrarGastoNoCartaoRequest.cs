namespace MinhasFinancas.Aplicacao.CasosDeUso.RegistrarGastoNoCartao;

/// <summary>
/// Dados necessários para lançar uma compra à vista ou parcelada no cartão de crédito.
/// </summary>
public record RegistrarGastoNoCartaoRequest(
    string Descricao,
    decimal Valor,
    Guid CartaoId,
    Guid CategoriaId,
    DateTime Data,
    int Parcelas = 1,
    int? MesFatura = null,
    int? AnoFatura = null
);
