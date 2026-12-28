using MinhasFinancas.Aplicacao.Interfaces;

namespace MinhasFinancas.Aplicacao.CasosDeUso.PagarFaturaCartao;

/// <summary>
/// Caso de uso responsável por pagar uma fatura de cartão debitando a conta e quitando os lançamentos.
/// </summary>
public class PagarFaturaCartao(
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
    /// Executa o pagamento integral da fatura informada.
    /// </summary>
    public async Task Executar(PagarFaturaCartaoRequest request, CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();

        var fatura = await _faturaCartaoRepositorio.ObterPorId(request.FaturaId, cancellationToken).ConfigureAwait(false)
                     ?? throw new KeyNotFoundException("Fatura não encontrada!");

        var conta = await _contaRepositorio.ObterPorId(request.ContaId, cancellationToken).ConfigureAwait(false)
                    ?? throw new KeyNotFoundException("Conta pagadora não encontrada!");

        var dataPagamento = request.DataPagamento ?? DateTime.UtcNow;

        conta.Debitar(fatura.ValorTotal);
        fatura.RegistrarPagamento(conta.Id, dataPagamento);

        var transacoesDaFatura = await _transacaoRepositorio.ObterPorFaturaId(fatura.Id, cancellationToken).ConfigureAwait(false);
        foreach (var transacao in transacoesDaFatura.Where(t => !t.EstaPago))
        {
            transacao.ConfirmarPagamento(dataPagamento);
            await _transacaoRepositorio.Atualizar(transacao, cancellationToken).ConfigureAwait(false);
        }

        await _contaRepositorio.Atualizar(conta, cancellationToken).ConfigureAwait(false);
        await _faturaCartaoRepositorio.Atualizar(fatura, cancellationToken).ConfigureAwait(false);
        await _unitOfWork.SalvarAlteracoesAsync(cancellationToken).ConfigureAwait(false);
    }
}
