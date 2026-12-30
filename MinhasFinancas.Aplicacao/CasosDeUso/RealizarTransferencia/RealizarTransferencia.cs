using MinhasFinancas.Aplicacao.Interfaces;
using MinhasFinancas.Dominio.Entidades;
using MinhasFinancas.Dominio.Servicos;

namespace MinhasFinancas.Aplicacao.CasosDeUso.RealizarTransferencia;

/// <summary>
/// Representação resumida de uma transferência realizada entre contas.
/// </summary>
public record TransferenciaDto(
    Guid Id,
    string Descricao,
    decimal Valor,
    DateTime Data,
    Guid ContaOrigemId,
    Guid ContaDestinoId
);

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

/// <summary>
/// Caso de uso responsável por listar as transferências realizadas.
/// </summary>
public class ListarTransferencias(ITransferenciaRepositorio transferenciaRepositorio)
{
    private readonly ITransferenciaRepositorio _transferenciaRepositorio = transferenciaRepositorio;

    /// <summary>
    /// Lista todas as transferências ordenadas da mais recente para a mais antiga.
    /// </summary>
    public async Task<List<TransferenciaDto>> Executar(CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();

        var lista = await _transferenciaRepositorio.ObterTodos(cancellationToken).ConfigureAwait(false);
        return lista
            .OrderByDescending(t => t.Data)
            .Select(t => new TransferenciaDto(
                t.Id,
                t.Descricao.Valor,
                t.Valor.Valor,
                t.Data,
                t.ContaOrigemId,
                t.ContaDestinoId))
            .ToList();
    }
}

/// <summary>
/// Caso de uso responsável por estornar e excluir uma transferência entre contas.
/// </summary>
public class ExcluirTransferencia(
    ITransferenciaRepositorio transferenciaRepositorio,
    IContaRepositorio contaRepositorio,
    IUnitOfWork unitOfWork)
{
    private readonly ITransferenciaRepositorio _transferenciaRepositorio = transferenciaRepositorio;
    private readonly IContaRepositorio _contaRepositorio = contaRepositorio;
    private readonly IUnitOfWork _unitOfWork = unitOfWork;

    /// <summary>
    /// Reverte o saldo entre origem e destino e remove o registro da transferência.
    /// </summary>
    public async Task Executar(Guid transferenciaId, CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();

        var transferencia = await _transferenciaRepositorio.ObterPorId(transferenciaId, cancellationToken).ConfigureAwait(false)
                            ?? throw new KeyNotFoundException("Transferência não encontrada!");

        var origem = await _contaRepositorio.ObterPorId(transferencia.ContaOrigemId, cancellationToken).ConfigureAwait(false)
                     ?? throw new KeyNotFoundException("Conta de origem não encontrada!");

        var destino = await _contaRepositorio.ObterPorId(transferencia.ContaDestinoId, cancellationToken).ConfigureAwait(false)
                      ?? throw new KeyNotFoundException("Conta de destino não encontrada!");

        destino.Debitar(transferencia.Valor);
        origem.Creditar(transferencia.Valor);

        await _contaRepositorio.Atualizar(origem, cancellationToken).ConfigureAwait(false);
        await _contaRepositorio.Atualizar(destino, cancellationToken).ConfigureAwait(false);
        await _transferenciaRepositorio.Remover(transferencia, cancellationToken).ConfigureAwait(false);
        await _unitOfWork.SalvarAlteracoesAsync(cancellationToken).ConfigureAwait(false);
    }
}
