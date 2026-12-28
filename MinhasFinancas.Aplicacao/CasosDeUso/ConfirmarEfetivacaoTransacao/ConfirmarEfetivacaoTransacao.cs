using MinhasFinancas.Aplicacao.Interfaces;
using MinhasFinancas.Dominio.Entidades;

namespace MinhasFinancas.Aplicacao.CasosDeUso.ConfirmarEfetivacaoTransacao;

/// <summary>
/// Caso de uso responsável por confirmar o pagamento ou recebimento de uma transação pendente.
/// </summary>
public class ConfirmarEfetivacaoTransacao(
    ITransacaoRepositorio transacaoRepositorio,
    IContaRepositorio contaRepositorio,
    IUnitOfWork unitOfWork)
{
    private readonly ITransacaoRepositorio _transacaoRepositorio = transacaoRepositorio;
    private readonly IContaRepositorio _contaRepositorio = contaRepositorio;
    private readonly IUnitOfWork _unitOfWork = unitOfWork;

    /// <summary>
    /// Efetiva a transação pendente e atualiza o saldo da conta vinculada.
    /// </summary>
    public async Task Executar(ConfirmarEfetivacaoTransacaoRequest request, CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();

        var transacao = await _transacaoRepositorio.ObterPorId(request.TransacaoId, cancellationToken).ConfigureAwait(false)
                        ?? throw new KeyNotFoundException("Transação não encontrada!");

        if (transacao.Metodo == MetodoPagamento.CartaoCredito)
            throw new InvalidOperationException("Lançamentos de cartão de crédito devem ser quitados pelo pagamento da fatura.");

        if (transacao.ContaId is null)
            throw new InvalidOperationException("A transação não possui conta vinculada para efetivação.");

        var conta = await _contaRepositorio.ObterPorId(transacao.ContaId.Value, cancellationToken).ConfigureAwait(false)
                    ?? throw new KeyNotFoundException("Conta vinculada à transação não encontrada!");

        transacao.ConfirmarPagamento(request.DataEfetivacao);

        if (transacao.Tipo == TipoTransacao.Despesa)
            conta.Debitar(transacao.Valor);
        else if (transacao.Tipo == TipoTransacao.Receita)
            conta.Creditar(transacao.Valor);
        else
            throw new InvalidOperationException("Apenas receitas e despesas podem ser efetivadas por este fluxo.");

        await _contaRepositorio.Atualizar(conta, cancellationToken).ConfigureAwait(false);
        await _transacaoRepositorio.Atualizar(transacao, cancellationToken).ConfigureAwait(false);
        await _unitOfWork.SalvarAlteracoesAsync(cancellationToken).ConfigureAwait(false);
    }
}
