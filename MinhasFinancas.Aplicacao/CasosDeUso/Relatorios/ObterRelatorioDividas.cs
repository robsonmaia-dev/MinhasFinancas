using MinhasFinancas.Aplicacao.Interfaces;
using MinhasFinancas.Dominio.Entidades;
using MinhasFinancas.Dominio.Servicos;

namespace MinhasFinancas.Aplicacao.CasosDeUso.Relatorios;

/// <summary>
/// Projeção de parcelas de dívidas pendentes agrupadas por competência mensal.
/// </summary>
public record ProjecaoMensalDividaDto(
    int Ano,
    int Mes,
    int QuantidadeParcelas,
    decimal ValorTotalPrevisto
);

/// <summary>
/// Resumo individual de uma dívida no relatório consolidado.
/// </summary>
public record ItemRelatorioDividaDto(
    Guid DividaId,
    string Nome,
    decimal ValorTotalComJuros,
    decimal ValorRealSemJuros,
    decimal JurosPrevistos,
    decimal TotalJaPago,
    decimal TotalEconomizadoEmDescontos,
    decimal SaldoDevedorContratualRestante,
    decimal? SaldoDevedorRealAtual,
    int ParcelasPagas,
    int TotalParcelas
);

/// <summary>
/// Resposta consolidada do relatório de dívidas, economia por amortizações e projeção dos próximos 12 meses.
/// </summary>
public record RelatorioDividasResponse(
    int QuantidadeDividas,
    decimal TotalComJuros,
    decimal TotalSemJuros,
    decimal TotalJurosPrevistos,
    decimal TotalJaPago,
    decimal TotalEconomizadoEmDescontos,
    decimal SaldoDevedorContratualTotal,
    decimal SaldoDevedorRealInformadoTotal,
    List<ItemRelatorioDividaDto> Dividas,
    List<ProjecaoMensalDividaDto> ProjecaoProximos12Meses
);

/// <summary>
/// Caso de uso responsável por gerar o relatório consolidado de dívidas e economia por amortizações.
/// </summary>
public class ObterRelatorioDividas(IDividaRepositorio dividaRepositorio)
{
    private readonly IDividaRepositorio _dividaRepositorio = dividaRepositorio;

    /// <summary>
    /// Executa a consolidação das dívidas e projeção das parcelas dos próximos 12 meses.
    /// </summary>
    public async Task<RelatorioDividasResponse> Executar(
        DateTime? dataReferencia = null,
        CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();

        var dividas = await _dividaRepositorio.ObterTodos(cancellationToken).ConfigureAwait(false);
        var refUtc = NormalizadorData.ParaUtc(dataReferencia ?? DateTime.UtcNow);
        var inicioProjecao = new DateTime(refUtc.Year, refUtc.Month, 1, 0, 0, 0, DateTimeKind.Utc);

        var itens = dividas.Select(d => new ItemRelatorioDividaDto(
            DividaId: d.Id,
            Nome: d.Nome.Valor,
            ValorTotalComJuros: d.ValorTotalOriginal.Valor,
            ValorRealSemJuros: d.ValorRealSemJuros.Valor,
            JurosPrevistos: d.CalcularJurosTotaisPrevistos(),
            TotalJaPago: d.CalcularTotalJaPago(),
            TotalEconomizadoEmDescontos: d.CalcularTotalEconomizadoEmDescontos(),
            SaldoDevedorContratualRestante: d.CalcularSaldoDevedor(),
            SaldoDevedorRealAtual: d.SaldoDevedorRealAtual?.Valor,
            ParcelasPagas: d.ParcelasPagas,
            TotalParcelas: d.TotalParcelas
        )).ToList();

        var parcelasPendentes = dividas
            .SelectMany(d => d.Parcelas)
            .Where(p => p.Status == StatusParcelaDivida.Pendente)
            .ToList();

        var projecao = new List<ProjecaoMensalDividaDto>();
        for (int offset = 0; offset < 12; offset++)
        {
            var mesProjecao = inicioProjecao.AddMonths(offset);
            var doMes = parcelasPendentes
                .Where(p => p.DataVencimentoOriginal.Year == mesProjecao.Year
                         && p.DataVencimentoOriginal.Month == mesProjecao.Month)
                .ToList();

            projecao.Add(new ProjecaoMensalDividaDto(
                Ano: mesProjecao.Year,
                Mes: mesProjecao.Month,
                QuantidadeParcelas: doMes.Count,
                ValorTotalPrevisto: doMes.Sum(p => p.ValorOriginal.Valor)
            ));
        }

        return new RelatorioDividasResponse(
            QuantidadeDividas: itens.Count,
            TotalComJuros: itens.Sum(i => i.ValorTotalComJuros),
            TotalSemJuros: itens.Sum(i => i.ValorRealSemJuros),
            TotalJurosPrevistos: itens.Sum(i => i.JurosPrevistos),
            TotalJaPago: itens.Sum(i => i.TotalJaPago),
            TotalEconomizadoEmDescontos: itens.Sum(i => i.TotalEconomizadoEmDescontos),
            SaldoDevedorContratualTotal: itens.Sum(i => i.SaldoDevedorContratualRestante),
            SaldoDevedorRealInformadoTotal: itens.Sum(i => i.SaldoDevedorRealAtual ?? i.SaldoDevedorContratualRestante),
            Dividas: itens,
            ProjecaoProximos12Meses: projecao
        );
    }
}
