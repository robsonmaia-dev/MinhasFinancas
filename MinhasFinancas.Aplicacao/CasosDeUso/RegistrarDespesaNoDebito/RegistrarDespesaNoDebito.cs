using MinhasFinancas.Aplicacao.Interfaces;
using MinhasFinancas.Dominio.Entidades;

namespace MinhasFinancas.Aplicacao.CasosDeUso.RegistrarDespesaNoDebito;

/// <summary>
/// Caso de uso responsável por registrar uma despesa em conta, paga imediatamente ou agendada.
/// </summary>
public class RegistrarDespesaNoDebito(
    IContaRepositorio contaRepositorio,
    ITransacaoRepositorio transacaoRepositorio,
    IUnitOfWork unitOfWork)
{
    private readonly IContaRepositorio _contaRepositorio = contaRepositorio;
    private readonly ITransacaoRepositorio _transacaoRepositorio = transacaoRepositorio;
    private readonly IUnitOfWork _unitOfWork = unitOfWork;

    /// <summary>
    /// Executa o registro da despesa em conta mantendo consistência entre situação e saldo.
    /// </summary>
    public async Task<Guid> Executar(RegistrarDespesaNoDebitoRequest request, CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();

        if (request.Metodo == MetodoPagamento.CartaoCredito)
            throw new ArgumentException("Para gastos no cartão de crédito utilize o caso de uso específico de cartão.");

        var conta = await _contaRepositorio.ObterPorId(request.ContaId, cancellationToken).ConfigureAwait(false)
                    ?? throw new KeyNotFoundException("Conta de débito não encontrada!");

        if (request.EstaPago)
            conta.Debitar(request.Valor);

        var transacao = new Transacao(
            descricao: request.Descricao,
            valor: request.Valor,
            data: request.Data,
            tipo: TipoTransacao.Despesa,
            metodo: request.Metodo,
            estaPago: request.EstaPago,
            contaId: conta.Id,
            categoriaId: request.CategoriaId
        );

        if (request.EstaPago)
            await _contaRepositorio.Atualizar(conta, cancellationToken).ConfigureAwait(false);

        await _transacaoRepositorio.Adicionar(transacao, cancellationToken).ConfigureAwait(false);
        await _unitOfWork.SalvarAlteracoesAsync(cancellationToken).ConfigureAwait(false);

        return transacao.Id;
    }
}
