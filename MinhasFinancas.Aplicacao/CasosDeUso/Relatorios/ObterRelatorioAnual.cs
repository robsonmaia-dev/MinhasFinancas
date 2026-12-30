using MinhasFinancas.Aplicacao.Interfaces;
using MinhasFinancas.Dominio.Entidades;

namespace MinhasFinancas.Aplicacao.CasosDeUso.Relatorios;

/// <summary>
/// Totais consolidados de receitas, despesas e saldo em um mês específico do ano.
/// </summary>
public record ResumoMesAnualDto(
    int Mes,
    decimal Receitas,
    decimal Despesas,
    decimal Resultado
);

/// <summary>
/// Valor consolidado de uma categoria em um mês específico.
/// </summary>
public record MesValorCategoriaDto(int Mes, decimal Valor);

/// <summary>
/// Linha da matriz anual por categoria com total e média mensal.
/// </summary>
public record CategoriaAnualDto(
    Guid? CategoriaId,
    string CategoriaNome,
    decimal? MetaMensal,
    decimal TotalAnual,
    decimal MediaMensal,
    List<MesValorCategoriaDto> ValoresPorMes
);

/// <summary>
/// Resposta completa do relatório anual financeiro e por categorias.
/// </summary>
public record RelatorioAnualResponse(
    int Ano,
    int MesesConsideradosNaMedia,
    decimal TotalReceitasAnual,
    decimal TotalDespesasAnual,
    decimal ResultadoAnual,
    List<ResumoMesAnualDto> Meses,
    List<CategoriaAnualDto> Categorias
);

/// <summary>
/// Caso de uso responsável por consolidar a visão anual de receitas, despesas e categorias.
/// </summary>
public class ObterRelatorioAnual(
    ITransacaoRepositorio transacaoRepositorio,
    ICategoriaRepositorio categoriaRepositorio)
{
    private readonly ITransacaoRepositorio _transacaoRepositorio = transacaoRepositorio;
    private readonly ICategoriaRepositorio _categoriaRepositorio = categoriaRepositorio;

    /// <summary>
    /// Gera o relatório anual agrupando os gastos pelo mês em que cada transação ou parcela foi gerada.
    /// </summary>
    public async Task<RelatorioAnualResponse> Executar(
        int ano,
        DateTime? dataReferencia = null,
        CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();

        if (ano < 2000 || ano > 2100)
            throw new ArgumentOutOfRangeException(nameof(ano), "O ano informado é inválido.");

        var inicioAno = new DateTime(ano, 1, 1, 0, 0, 0, DateTimeKind.Utc);
        var fimAno = new DateTime(ano, 12, 31, 23, 59, 59, DateTimeKind.Utc).AddTicks(9999);

        var transacoes = await _transacaoRepositorio.ObterPorPeriodo(inicioAno, fimAno, cancellationToken).ConfigureAwait(false);
        var categorias = await _categoriaRepositorio.ObterTodos(cancellationToken).ConfigureAwait(false);

        var refUtc = dataReferencia ?? DateTime.UtcNow;
        int divisorMedia = ano == refUtc.Year
            ? Math.Max(1, refUtc.Month)
            : (ano < refUtc.Year ? 12 : 1);

        var resumoMeses = new List<ResumoMesAnualDto>();
        for (int mes = 1; mes <= 12; mes++)
        {
            decimal receitasMes = transacoes
                .Where(t => t.Data.Month == mes && t.Tipo == TipoTransacao.Receita)
                .Sum(t => t.Valor.Valor);

            decimal despesasMes = transacoes
                .Where(t => t.Data.Month == mes && t.Tipo == TipoTransacao.Despesa)
                .Sum(t => t.Valor.Valor);

            resumoMeses.Add(new ResumoMesAnualDto(mes, receitasMes, despesasMes, receitasMes - despesasMes));
        }

        var despesasAno = transacoes.Where(t => t.Tipo == TipoTransacao.Despesa).ToList();
        var idsCategoriasPresentes = despesasAno
            .Select(t => t.CategoriaId)
            .Concat(categorias.Select(c => (Guid?)c.Id))
            .Distinct()
            .ToList();

        var matrizCategorias = new List<CategoriaAnualDto>();
        foreach (var catId in idsCategoriasPresentes)
        {
            var categoria = catId.HasValue ? categorias.FirstOrDefault(c => c.Id == catId.Value) : null;
            string nome = categoria?.Nome.Valor ?? "Sem categoria";

            var gastosDaCategoria = despesasAno.Where(t => t.CategoriaId == catId).ToList();
            var valoresPorMes = new List<MesValorCategoriaDto>();

            for (int mes = 1; mes <= 12; mes++)
            {
                decimal totalMes = gastosDaCategoria
                    .Where(t => t.Data.Month == mes)
                    .Sum(t => t.Valor.Valor);

                valoresPorMes.Add(new MesValorCategoriaDto(mes, totalMes));
            }

            decimal totalAnual = valoresPorMes.Sum(v => v.Valor);
            decimal mediaMensal = Math.Round(totalAnual / divisorMedia, 2, MidpointRounding.AwayFromZero);

            if (categoria is null && totalAnual == 0m)
                continue;

            matrizCategorias.Add(new CategoriaAnualDto(
                CategoriaId: catId,
                CategoriaNome: nome,
                MetaMensal: categoria?.MetaMensal?.Valor,
                TotalAnual: totalAnual,
                MediaMensal: mediaMensal,
                ValoresPorMes: valoresPorMes
            ));
        }

        decimal totalReceitasAnual = resumoMeses.Sum(m => m.Receitas);
        decimal totalDespesasAnual = resumoMeses.Sum(m => m.Despesas);

        return new RelatorioAnualResponse(
            Ano: ano,
            MesesConsideradosNaMedia: divisorMedia,
            TotalReceitasAnual: totalReceitasAnual,
            TotalDespesasAnual: totalDespesasAnual,
            ResultadoAnual: totalReceitasAnual - totalDespesasAnual,
            Meses: resumoMeses,
            Categorias: matrizCategorias.OrderByDescending(c => c.TotalAnual).ToList()
        );
    }
}
