using MinhasFinancas.Aplicacao.Interfaces;
using MinhasFinancas.Dominio.Entidades;

namespace MinhasFinancas.Aplicacao.CasosDeUso.ListarFaturasCartao;

/// <summary>
/// Dados de filtro para listar faturas de um cartão de crédito, com projeção futura opcional.
/// </summary>
public record ListarFaturasCartaoRequest(
    Guid CartaoId,
    int? Ano = null,
    int? Mes = null,
    bool IncluirFuturasVazias = false,
    int MesesFuturos = 12
);

/// <summary>
/// Item detalhado de lançamento dentro de uma fatura de cartão.
/// </summary>
public record LancamentoFaturaDto(
    Guid TransacaoId,
    string Descricao,
    decimal Valor,
    DateTime DataCompra,
    bool EstaPago,
    int? NumeroParcela,
    int? TotalParcelas,
    string CategoriaNome
);

/// <summary>
/// Representação consolidada de uma fatura de cartão com seus lançamentos.
/// </summary>
public record FaturaCartaoDto(
    Guid Id,
    Guid CartaoId,
    int Ano,
    int Mes,
    DateTime DataFechamento,
    DateTime DataVencimento,
    string Status,
    decimal ValorTotal,
    decimal? ValorPago,
    DateTime? DataPagamento,
    List<LancamentoFaturaDto> Lancamentos
);

/// <summary>
/// Caso de uso responsável por consultar as faturas de um cartão, inclusive futuras em aberto ou projetadas.
/// </summary>
public class ListarFaturasCartao(
    ICartaoRepositorio cartaoRepositorio,
    IFaturaCartaoRepositorio faturaCartaoRepositorio,
    ITransacaoRepositorio transacaoRepositorio,
    ICategoriaRepositorio categoriaRepositorio)
{
    private readonly ICartaoRepositorio _cartaoRepositorio = cartaoRepositorio;
    private readonly IFaturaCartaoRepositorio _faturaCartaoRepositorio = faturaCartaoRepositorio;
    private readonly ITransacaoRepositorio _transacaoRepositorio = transacaoRepositorio;
    private readonly ICategoriaRepositorio _categoriaRepositorio = categoriaRepositorio;

    /// <summary>
    /// Executa a listagem de faturas do cartão filtrando opcionalmente por ano e mês.
    /// </summary>
    public async Task<List<FaturaCartaoDto>> Executar(ListarFaturasCartaoRequest request, CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();

        var cartao = await _cartaoRepositorio.ObterPorId(request.CartaoId, cancellationToken).ConfigureAwait(false)
                     ?? throw new KeyNotFoundException("Cartão não encontrado!");

        var faturas = await _faturaCartaoRepositorio.ObterPorCartao(request.CartaoId, cancellationToken).ConfigureAwait(false);
        var categorias = await _categoriaRepositorio.ObterTodos(cancellationToken).ConfigureAwait(false);

        var faturasFiltradas = faturas
            .Where(f => (!request.Ano.HasValue || f.Ano == request.Ano.Value)
                     && (!request.Mes.HasValue || f.Mes == request.Mes.Value))
            .OrderBy(f => f.Ano)
            .ThenBy(f => f.Mes)
            .ToList();

        var resultado = new List<FaturaCartaoDto>();
        foreach (var fatura in faturasFiltradas)
        {
            var transacoes = await _transacaoRepositorio.ObterPorFaturaId(fatura.Id, cancellationToken).ConfigureAwait(false);
            var lancamentos = transacoes
                .OrderBy(t => t.DataCompraOriginal ?? t.Data)
                .Select(t => new LancamentoFaturaDto(
                    TransacaoId: t.Id,
                    Descricao: t.Descricao.Valor,
                    Valor: t.Valor.Valor,
                    DataCompra: t.DataCompraOriginal ?? t.Data,
                    EstaPago: t.EstaPago,
                    NumeroParcela: t.NumeroParcela,
                    TotalParcelas: t.TotalParcelas,
                    CategoriaNome: categorias.FirstOrDefault(c => c.Id == t.CategoriaId)?.Nome.Valor ?? "Categoria não encontrada"
                ))
                .ToList();

            resultado.Add(new FaturaCartaoDto(
                Id: fatura.Id,
                CartaoId: fatura.CartaoId,
                Ano: fatura.Ano,
                Mes: fatura.Mes,
                DataFechamento: fatura.DataFechamento,
                DataVencimento: fatura.DataVencimento,
                Status: fatura.Status.ToString(),
                ValorTotal: fatura.ValorTotal.Valor,
                ValorPago: fatura.ValorPago?.Valor,
                DataPagamento: fatura.DataPagamento,
                Lancamentos: lancamentos
            ));
        }

        if (request.IncluirFuturasVazias && !request.Ano.HasValue && !request.Mes.HasValue && request.MesesFuturos > 0)
        {
            var agora = DateTime.UtcNow;
            var baseMes = new DateTime(agora.Year, agora.Month, 1, 0, 0, 0, DateTimeKind.Utc);
            int limite = Math.Min(24, request.MesesFuturos);

            for (int offset = 0; offset < limite; offset++)
            {
                var comp = baseMes.AddMonths(offset);
                bool jaExiste = resultado.Any(f => f.Ano == comp.Year && f.Mes == comp.Month);
                if (jaExiste)
                    continue;

                var virtualFatura = new FaturaCartao(
                    cartao.Id,
                    comp.Year,
                    comp.Month,
                    cartao.DiaFechamento,
                    cartao.DiaVencimento);

                resultado.Add(new FaturaCartaoDto(
                    Id: Guid.Empty,
                    CartaoId: cartao.Id,
                    Ano: comp.Year,
                    Mes: comp.Month,
                    DataFechamento: virtualFatura.DataFechamento,
                    DataVencimento: virtualFatura.DataVencimento,
                    Status: "Aberta",
                    ValorTotal: 0m,
                    ValorPago: null,
                    DataPagamento: null,
                    Lancamentos: new List<LancamentoFaturaDto>()
                ));
            }

            resultado = resultado.OrderBy(f => f.Ano).ThenBy(f => f.Mes).ToList();
        }

        return resultado;
    }
}
