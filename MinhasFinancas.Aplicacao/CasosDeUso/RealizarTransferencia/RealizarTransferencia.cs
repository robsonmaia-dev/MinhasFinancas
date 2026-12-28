using MinhasFinancas.Aplicacao.Interfaces;
using MinhasFinancas.Dominio.Entidades;
using MinhasFinancas.Dominio.Servicos;

namespace MinhasFinancas.Aplicacao.CasosDeUso.RealizarTransferencia;

/// <summary>
/// Caso de uso responsável por transferir saldo entre duas contas.
/// </summary>
public class RealizarTransferencia(
    IContaRepositorio contaRepositorio,
    ITransferenciaRepositorio transferenciaRepositorio,
    IUnitOfWork unitOfWork)
{
    private readonly IContaRepositorio _contaRepositorio = contaRepositorio;
    private readonly ITransferenciaRepositorio _transferenciaRepositorio = transferenciaRepositorio;
    private readonly IUnitOfWork _unitOfWork = unitOfWork;

    /// <summary>
    /// Executa a transferência debitando a conta de origem e creditando a de destino.
    /// </summary>
    public async Task<Guid> Executar(RealizarTransferenciaRequest request, CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();

        var origem = await _contaRepositorio.ObterPorId(request.ContaOrigemId, cancellationToken).ConfigureAwait(false)
                     ?? throw new KeyNotFoundException("Conta de origem não encontrada!");

        var destino = await _contaRepositorio.ObterPorId(request.ContaDestinoId, cancellationToken).ConfigureAwait(false)
                      ?? throw new KeyNotFoundException("Conta de destino não encontrada!");

        origem.Debitar(request.Valor);
        destino.Creditar(request.Valor);

        var transferencia = new Transferencia(
            descricao: request.Descricao,
            valor: request.Valor,
            data: NormalizadorData.ParaUtc(request.Data),
            origemId: origem.Id,
            destinoId: destino.Id
        );

        await _contaRepositorio.Atualizar(origem, cancellationToken).ConfigureAwait(false);
        await _contaRepositorio.Atualizar(destino, cancellationToken).ConfigureAwait(false);
        await _transferenciaRepositorio.Salvar(transferencia, cancellationToken).ConfigureAwait(false);
        await _unitOfWork.SalvarAlteracoesAsync(cancellationToken).ConfigureAwait(false);

        return transferencia.Id;
    }
}
