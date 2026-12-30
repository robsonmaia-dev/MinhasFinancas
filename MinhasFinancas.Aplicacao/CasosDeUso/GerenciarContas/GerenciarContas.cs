using MinhasFinancas.Aplicacao.Interfaces;
using MinhasFinancas.Dominio.Entidades;
using MinhasFinancas.Dominio.ObjetosValor;

namespace MinhasFinancas.Aplicacao.CasosDeUso.GerenciarContas;

/// <summary>
/// Dados necessários para cadastrar uma nova conta financeira.
/// </summary>
public record CriarContaRequest(string Nome, decimal SaldoInicial, bool PermiteSaldoNegativo = false);

/// <summary>
/// Dados necessários para atualizar nome e política de saldo negativo de uma conta.
/// </summary>
public record EditarContaRequest(Guid ContaId, string Nome, bool PermiteSaldoNegativo);

/// <summary>
/// Dados necessários para ajustar o saldo da conta gerando uma transação de ajuste.
/// </summary>
public record AjustarSaldoContaRequest(Guid ContaId, decimal NovoSaldo, string Descricao, DateTime Data);

/// <summary>
/// Resultado de um ajuste manual de saldo.
/// </summary>
public record AjustarSaldoContaResponse(Guid? TransacaoAjusteId, decimal DiferencaAplicada, decimal SaldoFinal);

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
/// Caso de uso responsável por editar dados e permissão de saldo negativo de uma conta.
/// </summary>
public class EditarConta(IContaRepositorio contaRepositorio, IUnitOfWork unitOfWork)
{
    private readonly IContaRepositorio _contaRepositorio = contaRepositorio;
    private readonly IUnitOfWork _unitOfWork = unitOfWork;

    /// <summary>
    /// Atualiza a conta informada.
    /// </summary>
    public async Task<ContaDto> Executar(EditarContaRequest request, CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();

        var conta = await _contaRepositorio.ObterPorId(request.ContaId, cancellationToken).ConfigureAwait(false)
                    ?? throw new KeyNotFoundException("Conta não encontrada!");

        conta.AtualizarDados(request.Nome, request.PermiteSaldoNegativo);
        await _contaRepositorio.Atualizar(conta, cancellationToken).ConfigureAwait(false);
        await _unitOfWork.SalvarAlteracoesAsync(cancellationToken).ConfigureAwait(false);

        return new ContaDto(conta.Id, conta.Nome, conta.Saldo, conta.PermiteSaldoNegativo);
    }
}

/// <summary>
/// Caso de uso responsável por ajustar o saldo da conta gerando uma transação de ajuste rastreável.
/// </summary>
public class AjustarSaldoConta(
    IContaRepositorio contaRepositorio,
    ITransacaoRepositorio transacaoRepositorio,
    IUnitOfWork unitOfWork)
{
    private readonly IContaRepositorio _contaRepositorio = contaRepositorio;
    private readonly ITransacaoRepositorio _transacaoRepositorio = transacaoRepositorio;
    private readonly IUnitOfWork _unitOfWork = unitOfWork;

    /// <summary>
    /// Calcula a diferença até o novo saldo desejado, aplica na conta e registra transação de ajuste.
    /// </summary>
    public async Task<AjustarSaldoContaResponse> Executar(
        AjustarSaldoContaRequest request,
        CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();

        var conta = await _contaRepositorio.ObterPorId(request.ContaId, cancellationToken).ConfigureAwait(false)
                    ?? throw new KeyNotFoundException("Conta não encontrada!");

        decimal diferenca = request.NovoSaldo - conta.Saldo;
        if (diferenca == 0m)
            return new AjustarSaldoContaResponse(null, 0m, conta.Saldo);

        bool positivo = diferenca > 0m;
        var valorAbsoluto = new ValorMonetario(Math.Abs(diferenca));

        if (positivo)
            conta.Creditar(valorAbsoluto);
        else
            conta.Debitar(valorAbsoluto);

        var transacao = new Transacao(
            descricao: new Texto(request.Descricao),
            valor: valorAbsoluto,
            data: request.Data,
            tipo: TipoTransacao.Ajuste,
            metodo: MetodoPagamento.Debito,
            estaPago: true,
            contaId: conta.Id,
            dataEfetivacao: request.Data,
            ajustePositivo: positivo
        );

        await _contaRepositorio.Atualizar(conta, cancellationToken).ConfigureAwait(false);
        await _transacaoRepositorio.Adicionar(transacao, cancellationToken).ConfigureAwait(false);
        await _unitOfWork.SalvarAlteracoesAsync(cancellationToken).ConfigureAwait(false);

        return new AjustarSaldoContaResponse(transacao.Id, diferenca, conta.Saldo);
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
