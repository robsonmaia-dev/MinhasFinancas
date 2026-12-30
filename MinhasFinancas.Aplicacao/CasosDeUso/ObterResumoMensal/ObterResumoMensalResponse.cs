namespace MinhasFinancas.Aplicacao.CasosDeUso.ObterResumoMensal;

/// <summary>
/// Resumo de saldo de uma conta bancária ou reserva.
/// </summary>
public record SaldoContaResumoDto(
    Guid ContaId,
    string Nome,
    decimal Saldo,
    bool PermiteSaldoNegativo
);

/// <summary>
/// Resumo de fatura e limite disponível de um cartão no mês consultado.
/// </summary>
public record ResumoCartaoDto(
    Guid CartaoId,
    string Nome,
    decimal LimiteTotal,
    decimal LimiteDisponivel,
    decimal ValorFaturaNoMes,
    string StatusFaturaNoMes
);

/// <summary>
/// Acompanhamento de gasto realizado versus meta mensal de uma categoria.
/// </summary>
public record MetaCategoriaResumoDto(
    Guid CategoriaId,
    string CategoriaNome,
    decimal MetaMensal,
    decimal GastoNoMes,
    decimal Restante
);

/// <summary>
/// Resposta consolidada do dashboard mensal e visão patrimonial.
/// </summary>
public record ObterResumoMensalResponse(
    decimal TotalReceitas,
    decimal TotalDespesas,
    decimal Superavit,
    decimal SaldoDisponivelReal,
    decimal ReceitasRecebidas,
    decimal ReceitasPendentes,
    decimal DespesasPagasEmConta,
    decimal DespesasPendentesEmConta,
    decimal FaturasCartaoNoMes,
    decimal FaturasCartaoPagasNoMes,
    decimal FaturasCartaoPendentesNoMes,
    decimal SaldoTotalContas,
    decimal SaldoFimDoMesProjetado,
    decimal SaldoFimDoMesComMetas,
    decimal TotalInvestidoReserva,
    decimal PatrimonioTotal,
    List<SaldoContaResumoDto> SaldosPorConta,
    List<ResumoCartaoDto> ResumoCartoes,
    List<MetaCategoriaResumoDto> MetasCategorias,
    decimal ContasPendentesProximoMes = 0m,
    decimal FaturasCartaoProximoMes = 0m
);
