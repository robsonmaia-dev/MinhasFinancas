using MinhasFinancas.Aplicacao.Interfaces;
using MinhasFinancas.Dominio.Entidades;
using MinhasFinancas.Dominio.Servicos;

namespace MinhasFinancas.Aplicacao.CasosDeUso.ObterResumoMensal;

/// <summary>
/// Caso de uso responsável por consolidar o resumo financeiro mensal e projeções.
/// </summary>
public class ObterResumoMensal(
    ITransacaoRepositorio transacaoRepositorio,
    IContaRepositorio contaRepositorio,
    ICartaoRepositorio cartaoRepositorio,
    IFaturaCartaoRepositorio faturaCartaoRepositorio,
    ICategoriaRepositorio categoriaRepositorio,
    IInvestimentoRepositorio investimentoRepositorio)
{
    private readonly ITransacaoRepositorio _transacaoRepositorio = transacaoRepositorio;
    private readonly IContaRepositorio _contaRepositorio = contaRepositorio;
    private readonly ICartaoRepositorio _cartaoRepositorio = cartaoRepositorio;
    private readonly IFaturaCartaoRepositorio _faturaCartaoRepositorio = faturaCartaoRepositorio;
    private readonly ICategoriaRepositorio _categoriaRepositorio = categoriaRepositorio;
    private readonly IInvestimentoRepositorio _investimentoRepositorio = investimentoRepositorio;

    /// <summary>
    /// Executa o cálculo do resumo mensal para o mês e ano informados.
    /// </summary>
    public async Task<ObterResumoMensalResponse> Executar(
        ObterResumoMensalRequest request,
        CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();

        var dataInicio = new DateTime(request.Ano, request.Mes, 1, 0, 0, 0, DateTimeKind.Utc);
        var dataFim = dataInicio.AddMonths(1).AddTicks(-1);
        var inicioProximoMes = dataInicio.AddMonths(1);
        var fimProximoMes = inicioProximoMes.AddMonths(1).AddTicks(-1);

        var transacoes = await _transacaoRepositorio.ObterPorPeriodo(dataInicio, dataFim, cancellationToken).ConfigureAwait(false);
        var transacoesProximoMes = await _transacaoRepositorio.ObterPorPeriodo(inicioProximoMes, fimProximoMes, cancellationToken).ConfigureAwait(false);
        var contas = await _contaRepositorio.ObterTodas(cancellationToken).ConfigureAwait(false);
        var cartoes = await _cartaoRepositorio.ObterTodos(cancellationToken).ConfigureAwait(false);
        var faturasDoMes = await _faturaCartaoRepositorio.ObterPorVencimentoNoMes(request.Ano, request.Mes, cancellationToken).ConfigureAwait(false);
        var faturasProximoMes = await _faturaCartaoRepositorio.ObterPorVencimentoNoMes(inicioProximoMes.Year, inicioProximoMes.Month, cancellationToken).ConfigureAwait(false);
        var todasFaturas = await _faturaCartaoRepositorio.ObterTodas(cancellationToken).ConfigureAwait(false);
        var categorias = await _categoriaRepositorio.ObterTodos(cancellationToken).ConfigureAwait(false);
        var investimentos = await _investimentoRepositorio.ObterTodos(cancellationToken).ConfigureAwait(false);

        decimal receitasRecebidas = transacoes
            .Where(t => t.Tipo == TipoTransacao.Receita && t.EstaPago)
            .Sum(t => t.Valor.Valor);

        decimal receitasPendentes = transacoes
            .Where(t => t.Tipo == TipoTransacao.Receita && !t.EstaPago)
            .Sum(t => t.Valor.Valor);

        decimal totalReceitas = receitasRecebidas + receitasPendentes;

        decimal despesasPagasEmConta = transacoes
            .Where(t => t.Tipo == TipoTransacao.Despesa && t.Metodo != MetodoPagamento.CartaoCredito && t.EstaPago)
            .Sum(t => t.Valor.Valor);

        decimal despesasPendentesEmConta = transacoes
            .Where(t => t.Tipo == TipoTransacao.Despesa && t.Metodo != MetodoPagamento.CartaoCredito && !t.EstaPago)
            .Sum(t => t.Valor.Valor);

        decimal faturasCartaoNoMes = faturasDoMes.Sum(f => f.ValorTotal.Valor);
        decimal faturasCartaoPagasNoMes = faturasDoMes.Where(f => f.Status == StatusFatura.Paga).Sum(f => f.ValorTotal.Valor);
        decimal faturasCartaoPendentesNoMes = faturasDoMes.Where(f => f.Status != StatusFatura.Paga).Sum(f => f.ValorTotal.Valor);

        decimal contasPendentesProximoMes = transacoesProximoMes
            .Where(t => t.Tipo == TipoTransacao.Despesa && t.Metodo != MetodoPagamento.CartaoCredito && !t.EstaPago)
            .Sum(t => t.Valor.Valor);

        decimal faturasCartaoProximoMes = faturasProximoMes
            .Where(f => f.Status != StatusFatura.Paga)
            .Sum(f => f.ValorTotal.Valor);

        decimal totalDespesas = despesasPagasEmConta + despesasPendentesEmConta + faturasCartaoNoMes;
        decimal superavit = totalReceitas - totalDespesas;

        decimal saldoTotalContas = CalculadoraFinanceira.CalcularSaldoTotalContas(contas);
        decimal saldoDisponivelReal = saldoTotalContas - faturasCartaoPendentesNoMes;

        decimal totalInvestidoReserva = investimentos.Sum(i => i.Saldo.Valor);
        decimal totalFaturasEmAberto = todasFaturas.Where(f => f.Status != StatusFatura.Paga).Sum(f => f.ValorTotal.Valor);
        decimal patrimonioTotal = saldoTotalContas + totalInvestidoReserva - totalFaturasEmAberto;

        var metasCategorias = categorias
            .Where(c => c.Ativa && c.MetaMensal is not null)
            .Select(c =>
            {
                decimal gastoNoMes = transacoes
                    .Where(t => t.Tipo == TipoTransacao.Despesa && t.CategoriaId == c.Id)
                    .Sum(t => t.Valor.Valor);

                decimal meta = c.MetaMensal!.Valor;
                decimal restante = Math.Max(0m, meta - gastoNoMes);

                return new MetaCategoriaResumoDto(
                    CategoriaId: c.Id,
                    CategoriaNome: c.Nome.Valor,
                    MetaMensal: meta,
                    GastoNoMes: gastoNoMes,
                    Restante: restante
                );
            })
            .ToList();

        decimal totalRestanteMetas = metasCategorias.Sum(m => m.Restante);

        decimal saldoFimDoMesProjetado = CalculadoraFinanceira.CalcularSaldoFimDoMes(
            saldoTotalContas,
            receitasPendentes,
            despesasPendentesEmConta,
            faturasCartaoPendentesNoMes);

        decimal saldoFimDoMesComMetas = CalculadoraFinanceira.CalcularSaldoFimDoMes(
            saldoTotalContas,
            receitasPendentes,
            despesasPendentesEmConta,
            faturasCartaoPendentesNoMes,
            totalRestanteMetas);

        var saldosPorConta = contas
            .Select(c => new SaldoContaResumoDto(c.Id, c.Nome, c.Saldo, c.PermiteSaldoNegativo))
            .ToList();

        var resumoCartoes = cartoes
            .Select(c =>
            {
                var faturaMes = faturasDoMes.FirstOrDefault(f => f.CartaoId == c.Id);
                decimal limiteDisponivel = CalculadoraFinanceira.CalcularLimiteDisponivelCartao(c, todasFaturas);
                return new ResumoCartaoDto(
                    CartaoId: c.Id,
                    Nome: c.Nome,
                    LimiteTotal: c.Limite.Valor,
                    LimiteDisponivel: limiteDisponivel,
                    ValorFaturaNoMes: faturaMes?.ValorTotal.Valor ?? 0m,
                    StatusFaturaNoMes: faturaMes?.Status.ToString() ?? "SemFatura"
                );
            })
            .ToList();

        return new ObterResumoMensalResponse(
            TotalReceitas: totalReceitas,
            TotalDespesas: totalDespesas,
            Superavit: superavit,
            SaldoDisponivelReal: saldoDisponivelReal,
            ReceitasRecebidas: receitasRecebidas,
            ReceitasPendentes: receitasPendentes,
            DespesasPagasEmConta: despesasPagasEmConta,
            DespesasPendentesEmConta: despesasPendentesEmConta,
            FaturasCartaoNoMes: faturasCartaoNoMes,
            FaturasCartaoPagasNoMes: faturasCartaoPagasNoMes,
            FaturasCartaoPendentesNoMes: faturasCartaoPendentesNoMes,
            SaldoTotalContas: saldoTotalContas,
            SaldoFimDoMesProjetado: saldoFimDoMesProjetado,
            SaldoFimDoMesComMetas: saldoFimDoMesComMetas,
            TotalInvestidoReserva: totalInvestidoReserva,
            PatrimonioTotal: patrimonioTotal,
            SaldosPorConta: saldosPorConta,
            ResumoCartoes: resumoCartoes,
            MetasCategorias: metasCategorias,
            ContasPendentesProximoMes: contasPendentesProximoMes,
            FaturasCartaoProximoMes: faturasCartaoProximoMes
        );
    }
}
