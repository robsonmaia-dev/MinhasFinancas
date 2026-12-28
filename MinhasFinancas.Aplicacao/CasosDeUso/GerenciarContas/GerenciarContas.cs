using MinhasFinancas.Aplicacao.Interfaces;
using MinhasFinancas.Dominio.Entidades;

namespace MinhasFinancas.Aplicacao.CasosDeUso.GerenciarContas;

/// <summary>
/// Dados necessários para cadastrar uma nova conta financeira.
/// </summary>
public record CriarContaRequest(string Nome, decimal SaldoInicial, bool PermiteSaldoNegativo = false);

/// <summary>
/// Representação resumida de uma conta cadastrada.
/// </summary>
public record ContaDto(Guid Id, string Nome, decimal Saldo, bool PermiteSaldoNegativo);

/// <summary>
/// Caso de uso responsável por criar novas contas financeiras.
/// </summary>
public class CriarConta(IContaRepositorio contaRepositorio, IUnitOfWork unitOfWork)
{
    private readonly IContaRepositorio _contaRepositorio = contaRepositorio;
    private readonly IUnitOfWork _unitOfWork = unitOfWork;

    /// <summary>
    /// Cria e persiste uma nova conta.
    /// </summary>
    public async Task<ContaDto> Executar(CriarContaRequest request, CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();

        var conta = new Conta(request.Nome, request.SaldoInicial, request.PermiteSaldoNegativo);
        await _contaRepositorio.Salvar(conta, cancellationToken).ConfigureAwait(false);
        await _unitOfWork.SalvarAlteracoesAsync(cancellationToken).ConfigureAwait(false);

        return new ContaDto(conta.Id, conta.Nome, conta.Saldo, conta.PermiteSaldoNegativo);
    }
}

/// <summary>
/// Caso de uso responsável por listar todas as contas cadastradas.
/// </summary>
public class ListarContas(IContaRepositorio contaRepositorio)
{
    private readonly IContaRepositorio _contaRepositorio = contaRepositorio;

    /// <summary>
    /// Retorna a lista de contas cadastradas.
    /// </summary>
    public async Task<List<ContaDto>> Executar(CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();

        var contas = await _contaRepositorio.ObterTodas(cancellationToken).ConfigureAwait(false);
        return contas
            .Select(c => new ContaDto(c.Id, c.Nome, c.Saldo, c.PermiteSaldoNegativo))
            .ToList();
    }
}
