namespace MinhasFinancas.Aplicacao.CasosDeUso.RegistrarGastoNoCartao;

/// <summary>
/// Retorno do lançamento no cartão de crédito com parcelas e faturas afetadas.
/// </summary>
public record RegistrarGastoNoCartaoResponse(
    Guid GrupoParcelamentoId,
    List<Guid> FaturasAfetadasIds,
    List<Guid> TransacoesIds
);
