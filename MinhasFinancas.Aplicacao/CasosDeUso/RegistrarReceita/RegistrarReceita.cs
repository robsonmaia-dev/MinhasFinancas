using MinhasFinancas.Aplicacao.Interfaces;
using MinhasFinancas.Dominio.Entidades;

namespace MinhasFinancas.Aplicacao.CasosDeUso.RegistrarReceita;

/// <summary>
/// Caso de uso responsável por registrar uma receita já recebida ou prevista em conta.
/// </summary>
public class RegistrarReceita(
    IContaRepositorio contaRepositorio,
    ITransacaoRepositorio transacaoRepositorio,
    IUnitOfWork unitOfWork)
{
    private readonly IContaRepositorio _contaRepositorio = contaRepositorio;
    private readonly ITransacaoRepositorio _transacaoRepositorio = transacaoRepositorio;
    private readonly IUnitOfWork _unitOfWork = unitOfWork;

    /// <summary>
    /// Executa o registro da receita creditando a conta quando já estiver recebida.
    /// </summary>
    public async Task<Guid> Executar(RegistrarReceitaRequest request, CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();

        var conta = await _contaRepositorio.ObterPorId(request.ContaId, cancellationToken).ConfigureAwait(false)
                    ?? throw new KeyNotFoundException("Conta de destino da receita não encontrada!");

        if (request.EstaRecebido)
            conta.Creditar(request.Valor);

        var transacao = new Transacao(
            descricao: request.Descricao,
            valor: request.Valor,
            data: request.Data,
            tipo: TipoTransacao.Receita,
            metodo: MetodoPagamento.Debito,
            estaPago: request.EstaRecebido,
            contaId: conta.Id,
            categoriaId: request.CategoriaId
        );

        if (request.EstaRecebido)
            await _contaRepositorio.Atualizar(conta, cancellationToken).ConfigureAwait(false);

        await _transacaoRepositorio.Adicionar(transacao, cancellationToken).ConfigureAwait(false);
        await _unitOfWork.SalvarAlteracoesAsync(cancellationToken).ConfigureAwait(false);

        return transacao.Id;
    }
}
