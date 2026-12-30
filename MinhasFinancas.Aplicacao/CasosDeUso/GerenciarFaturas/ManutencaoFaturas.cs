using MinhasFinancas.Aplicacao.Interfaces;

namespace MinhasFinancas.Aplicacao.CasosDeUso.GerenciarFaturas;

/// <summary>
/// Caso de uso responsável por fechar manualmente uma fatura de cartão aberta.
/// </summary>
public class FecharFaturaCartao(IFaturaCartaoRepositorio faturaCartaoRepositorio, IUnitOfWork unitOfWork)
{
    private readonly IFaturaCartaoRepositorio _faturaCartaoRepositorio = faturaCartaoRepositorio;
    private readonly IUnitOfWork _unitOfWork = unitOfWork;

    /// <summary>
    /// Fecha a fatura informada impedindo novas compras do ciclo atual.
    /// </summary>
    public async Task Executar(Guid faturaId, CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();

        var fatura = await _faturaCartaoRepositorio.ObterPorId(faturaId, cancellationToken).ConfigureAwait(false)
                     ?? throw new KeyNotFoundException("Fatura não encontrada!");

        fatura.Fechar();
        await _faturaCartaoRepositorio.Atualizar(fatura, cancellationToken).ConfigureAwait(false);
        await _unitOfWork.SalvarAlteracoesAsync(cancellationToken).ConfigureAwait(false);
    }
}

/// <summary>
/// Caso de uso responsável por estornar o pagamento de uma fatura quitada.
/// </summary>
public class EstornarPagamentoFaturaCartao(
    IFaturaCartaoRepositorio faturaCartaoRepositorio,
    IContaRepositorio contaRepositorio,
    ITransacaoRepositorio transacaoRepositorio,
    IUnitOfWork unitOfWork)
{
    private readonly IFaturaCartaoRepositorio _faturaCartaoRepositorio = faturaCartaoRepositorio;
    private readonly IContaRepositorio _contaRepositorio = contaRepositorio;
    private readonly ITransacaoRepositorio _transacaoRepositorio = transacaoRepositorio;
    private readonly IUnitOfWork _unitOfWork = unitOfWork;

    /// <summary>
    /// Devolve o valor pago para a conta pagadora e retorna fatura e lançamentos ao estado não pago.
    /// </summary>
    public async Task Executar(Guid faturaId, CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();

        var fatura = await _faturaCartaoRepositorio.ObterPorId(faturaId, cancellationToken).ConfigureAwait(false)
                     ?? throw new KeyNotFoundException("Fatura não encontrada!");

        if (fatura.ContaPagamentoId is null)
            throw new InvalidOperationException("A fatura não possui conta de pagamento registrada.");

        var conta = await _contaRepositorio.ObterPorId(fatura.ContaPagamentoId.Value, cancellationToken).ConfigureAwait(false)
                    ?? throw new KeyNotFoundException("Conta utilizada no pagamento da fatura não encontrada!");

        var valorEstorno = fatura.ValorPago ?? fatura.ValorTotal;
        fatura.EstornarPagamento();
        conta.Creditar(valorEstorno);

        var lancamentos = await _transacaoRepositorio.ObterPorFaturaId(fatura.Id, cancellationToken).ConfigureAwait(false);
        foreach (var lancamento in lancamentos.Where(t => t.EstaPago))
        {
            lancamento.EstornarPagamento();
            await _transacaoRepositorio.Atualizar(lancamento, cancellationToken).ConfigureAwait(false);
        }

        await _contaRepositorio.Atualizar(conta, cancellationToken).ConfigureAwait(false);
        await _faturaCartaoRepositorio.Atualizar(fatura, cancellationToken).ConfigureAwait(false);
        await _unitOfWork.SalvarAlteracoesAsync(cancellationToken).ConfigureAwait(false);
    }
}
