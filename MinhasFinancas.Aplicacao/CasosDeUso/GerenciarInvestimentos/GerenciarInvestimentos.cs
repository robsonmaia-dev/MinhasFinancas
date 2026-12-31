using MinhasFinancas.Aplicacao.Interfaces;
using MinhasFinancas.Dominio.Entidades;
using MinhasFinancas.Dominio.ObjetosValor;

namespace MinhasFinancas.Aplicacao.CasosDeUso.GerenciarInvestimentos;

/// <summary>
/// Dados necessários para criar uma reserva financeira ou investimento.
/// </summary>
public record CriarInvestimentoRequest(
    string Nome,
    decimal SaldoInicial,
    decimal? Meta = null,
    DateTime? DataMeta = null,
    string? Descricao = null
);

/// <summary>
/// Dados necessários para editar nome, descrição/objetivo e meta de um investimento.
/// </summary>
public record EditarInvestimentoRequest(
    Guid InvestimentoId,
    string Nome,
    string? Descricao = null,
    decimal? Meta = null,
    DateTime? DataMeta = null
);

/// <summary>
/// Dados necessários para registrar um aporte em investimento.
/// </summary>
public record RegistrarAporteInvestimentoRequest(
    Guid InvestimentoId,
    decimal Valor,
    DateTime Data,
    Guid? ContaOrigemId = null,
    string? Observacao = null
);

/// <summary>
/// Dados necessários para resgatar valores de um investimento.
/// </summary>
public record ResgatarInvestimentoRequest(
    Guid InvestimentoId,
    decimal Valor,
    DateTime Data,
    Guid? ContaDestinoId = null,
    string? Observacao = null
);

/// <summary>
/// Dados necessários para atualizar o saldo atual do investimento com rendimentos.
/// </summary>
public record AtualizarSaldoInvestimentoRequest(
    Guid InvestimentoId,
    decimal NovoSaldoAtual,
    DateTime Data,
    string? Observacao = null
);

/// <summary>
/// Representação de saída de uma movimentação de investimento.
/// </summary>
public record MovimentacaoInvestimentoDto(
    Guid Id,
    DateTime Data,
    decimal Valor,
    string Tipo,
    Guid? ContaId,
    string? Observacao
);

/// <summary>
/// Representação consolidada de um investimento com rentabilidade, objetivo e meta.
/// </summary>
public record InvestimentoDto(
    Guid Id,
    string Nome,
    string? Descricao,
    decimal ValorInicial,
    decimal TotalAportado,
    decimal TotalResgatado,
    decimal ValorInvestidoLiquido,
    decimal SaldoAtual,
    decimal RendimentoAcumulado,
    decimal? Meta,
    DateTime? DataMeta,
    decimal? AporteMensalSugerido,
    List<MovimentacaoInvestimentoDto> Movimentacoes
);

/// <summary>
/// Caso de uso responsável por cadastrar um novo investimento ou cofrinho.
/// </summary>
public class CriarInvestimento(IInvestimentoRepositorio repositorio, IUnitOfWork unitOfWork)
{
    private readonly IInvestimentoRepositorio _repositorio = repositorio;
    private readonly IUnitOfWork _unitOfWork = unitOfWork;

    /// <summary>
    /// Cria e persiste um novo investimento.
    /// </summary>
    public async Task<InvestimentoDto> Executar(CriarInvestimentoRequest request, CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();

        ValorMonetario? meta = request.Meta.HasValue ? new ValorMonetario(request.Meta.Value) : null;
        var entidade = new Investimento(
            new Texto(request.Nome),
            new ValorMonetario(request.SaldoInicial),
            meta,
            request.DataMeta,
            request.Descricao);

        await _repositorio.Salvar(entidade, cancellationToken).ConfigureAwait(false);
        await _unitOfWork.SalvarAlteracoesAsync(cancellationToken).ConfigureAwait(false);

        return MapearDto(entidade, new List<AporteInvestimento>());
    }

    internal static InvestimentoDto MapearDto(Investimento entidade, List<AporteInvestimento> movimentacoes) => new(
        Id: entidade.Id,
        Nome: entidade.Nome.Valor,
        Descricao: entidade.Descricao,
        ValorInicial: entidade.ValorInicial.Valor,
        TotalAportado: entidade.TotalAportado.Valor,
        TotalResgatado: entidade.TotalResgatado.Valor,
        ValorInvestidoLiquido: entidade.ValorInvestidoLiquido,
        SaldoAtual: entidade.Saldo.Valor,
        RendimentoAcumulado: entidade.RendimentoAcumulado,
        Meta: entidade.Meta?.Valor,
        DataMeta: entidade.DataMeta,
        AporteMensalSugerido: entidade.CalcularAporteMensalSugerido(DateTime.UtcNow),
        Movimentacoes: movimentacoes
            .OrderByDescending(m => m.Data)
            .Select(m => new MovimentacaoInvestimentoDto(
                m.Id,
                m.Data,
                m.Valor.Valor,
                m.Tipo.ToString(),
                m.ContaId,
                m.Observacao))
            .ToList()
    );
}

/// <summary>
/// Caso de uso responsável por editar nome, objetivo/descrição e meta de um investimento.
/// </summary>
public class EditarInvestimento(IInvestimentoRepositorio repositorio, IUnitOfWork unitOfWork)
{
    private readonly IInvestimentoRepositorio _repositorio = repositorio;
    private readonly IUnitOfWork _unitOfWork = unitOfWork;

    /// <summary>
    /// Atualiza os dados cadastrais do investimento informado.
    /// </summary>
    public async Task<InvestimentoDto> Executar(EditarInvestimentoRequest request, CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();

        var entidade = await _repositorio.ObterPorId(request.InvestimentoId, cancellationToken).ConfigureAwait(false)
                       ?? throw new KeyNotFoundException("Investimento não encontrado!");

        ValorMonetario? meta = request.Meta.HasValue ? new ValorMonetario(request.Meta.Value) : null;
        entidade.AtualizarDados(new Texto(request.Nome), request.Descricao, meta, request.DataMeta);

        await _repositorio.Atualizar(entidade, cancellationToken).ConfigureAwait(false);
        await _unitOfWork.SalvarAlteracoesAsync(cancellationToken).ConfigureAwait(false);

        var movimentacoes = await _repositorio.ObterMovimentacoesPorInvestimento(entidade.Id, cancellationToken).ConfigureAwait(false);
        return CriarInvestimento.MapearDto(entidade, movimentacoes);
    }
}

/// <summary>
/// Caso de uso responsável por excluir um cofrinho somente quando seu saldo estiver zerado.
/// </summary>
public class ExcluirInvestimento(IInvestimentoRepositorio repositorio, IUnitOfWork unitOfWork)
{
    private readonly IInvestimentoRepositorio _repositorio = repositorio;
    private readonly IUnitOfWork _unitOfWork = unitOfWork;

    /// <summary>
    /// Exclui o investimento caso não possua saldo residual.
    /// </summary>
    public async Task Executar(Guid id, CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();

        var entidade = await _repositorio.ObterPorId(id, cancellationToken).ConfigureAwait(false)
                       ?? throw new KeyNotFoundException("Investimento não encontrado!");

        if (entidade.Saldo.Valor > 0m)
            throw new InvalidOperationException("Não é possível excluir um cofrinho com saldo. Resgate o valor antes de excluir.");

        await _repositorio.Remover(entidade, cancellationToken).ConfigureAwait(false);
        await _unitOfWork.SalvarAlteracoesAsync(cancellationToken).ConfigureAwait(false);
    }
}

/// <summary>
/// Caso de uso responsável por aportar valores em um investimento, debitando opcionalmente de uma conta.
/// </summary>
public class RegistrarAporteInvestimento(
    IInvestimentoRepositorio investimentoRepositorio,
    IContaRepositorio contaRepositorio,
    IUnitOfWork unitOfWork)
{
    private readonly IInvestimentoRepositorio _investimentoRepositorio = investimentoRepositorio;
    private readonly IContaRepositorio _contaRepositorio = contaRepositorio;
    private readonly IUnitOfWork _unitOfWork = unitOfWork;

    /// <summary>
    /// Registra o aporte no investimento e debita a conta de origem quando informada.
    /// </summary>
    public async Task Executar(RegistrarAporteInvestimentoRequest request, CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();

        if (request.Valor <= 0)
            throw new ArgumentException("O valor do aporte deve ser maior que zero.");

        var investimento = await _investimentoRepositorio.ObterPorId(request.InvestimentoId, cancellationToken).ConfigureAwait(false)
                           ?? throw new KeyNotFoundException("Investimento não encontrado!");

        var valor = new ValorMonetario(request.Valor);

        if (request.ContaOrigemId.HasValue)
        {
            var conta = await _contaRepositorio.ObterPorId(request.ContaOrigemId.Value, cancellationToken).ConfigureAwait(false)
                        ?? throw new KeyNotFoundException("Conta de origem não encontrada!");

            conta.Debitar(valor);
            await _contaRepositorio.Atualizar(conta, cancellationToken).ConfigureAwait(false);
        }

        investimento.AdicionarAporte(valor);
        var movimentacao = new AporteInvestimento(
            investimento.Id,
            request.Data,
            valor,
            TipoMovimentacaoInvestimento.Aporte,
            request.ContaOrigemId,
            request.Observacao);

        await _investimentoRepositorio.Atualizar(investimento, cancellationToken).ConfigureAwait(false);
        await _investimentoRepositorio.SalvarMovimentacao(movimentacao, cancellationToken).ConfigureAwait(false);
        await _unitOfWork.SalvarAlteracoesAsync(cancellationToken).ConfigureAwait(false);
    }
}

/// <summary>
/// Caso de uso responsável por resgatar valores de um investimento, creditando opcionalmente em uma conta.
/// </summary>
public class ResgatarInvestimento(
    IInvestimentoRepositorio investimentoRepositorio,
    IContaRepositorio contaRepositorio,
    IUnitOfWork unitOfWork)
{
    private readonly IInvestimentoRepositorio _investimentoRepositorio = investimentoRepositorio;
    private readonly IContaRepositorio _contaRepositorio = contaRepositorio;
    private readonly IUnitOfWork _unitOfWork = unitOfWork;

    /// <summary>
    /// Registra o resgate do investimento e credita a conta de destino quando informada.
    /// </summary>
    public async Task Executar(ResgatarInvestimentoRequest request, CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();

        if (request.Valor <= 0)
            throw new ArgumentException("O valor do resgate deve ser maior que zero.");

        var investimento = await _investimentoRepositorio.ObterPorId(request.InvestimentoId, cancellationToken).ConfigureAwait(false)
                           ?? throw new KeyNotFoundException("Investimento não encontrado!");

        var valor = new ValorMonetario(request.Valor);
        investimento.RetirarValor(valor);

        if (request.ContaDestinoId.HasValue)
        {
            var conta = await _contaRepositorio.ObterPorId(request.ContaDestinoId.Value, cancellationToken).ConfigureAwait(false)
                        ?? throw new KeyNotFoundException("Conta de destino não encontrada!");

            conta.Creditar(valor);
            await _contaRepositorio.Atualizar(conta, cancellationToken).ConfigureAwait(false);
        }

        var movimentacao = new AporteInvestimento(
            investimento.Id,
            request.Data,
            valor,
            TipoMovimentacaoInvestimento.Resgate,
            request.ContaDestinoId,
            request.Observacao);

        await _investimentoRepositorio.Atualizar(investimento, cancellationToken).ConfigureAwait(false);
        await _investimentoRepositorio.SalvarMovimentacao(movimentacao, cancellationToken).ConfigureAwait(false);
        await _unitOfWork.SalvarAlteracoesAsync(cancellationToken).ConfigureAwait(false);
    }
}

/// <summary>
/// Caso de uso responsável por atualizar o saldo atual de um investimento conforme rendimento.
/// </summary>
public class AtualizarSaldoInvestimento(IInvestimentoRepositorio investimentoRepositorio, IUnitOfWork unitOfWork)
{
    private readonly IInvestimentoRepositorio _investimentoRepositorio = investimentoRepositorio;
    private readonly IUnitOfWork _unitOfWork = unitOfWork;

    /// <summary>
    /// Atualiza o saldo atual do investimento sem alterar contas bancárias.
    /// </summary>
    public async Task Executar(AtualizarSaldoInvestimentoRequest request, CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();

        var investimento = await _investimentoRepositorio.ObterPorId(request.InvestimentoId, cancellationToken).ConfigureAwait(false)
                           ?? throw new KeyNotFoundException("Investimento não encontrado!");

        decimal diferenca = request.NovoSaldoAtual - investimento.Saldo.Valor;
        investimento.AtualizarSaldoAtual(new ValorMonetario(request.NovoSaldoAtual));

        var tipo = diferenca >= 0 ? TipoMovimentacaoInvestimento.Rendimento : TipoMovimentacaoInvestimento.AjusteSaldo;
        var valorRegistro = new ValorMonetario(Math.Abs(diferenca));

        var movimentacao = new AporteInvestimento(
            investimento.Id,
            request.Data,
            valorRegistro,
            tipo,
            null,
            request.Observacao);

        await _investimentoRepositorio.Atualizar(investimento, cancellationToken).ConfigureAwait(false);
        await _investimentoRepositorio.SalvarMovimentacao(movimentacao, cancellationToken).ConfigureAwait(false);
        await _unitOfWork.SalvarAlteracoesAsync(cancellationToken).ConfigureAwait(false);
    }
}

/// <summary>
/// Caso de uso responsável por listar todos os investimentos com suas movimentações.
/// </summary>
public class ListarInvestimentos(IInvestimentoRepositorio investimentoRepositorio)
{
    private readonly IInvestimentoRepositorio _investimentoRepositorio = investimentoRepositorio;

    /// <summary>
    /// Retorna os investimentos cadastrados com métricas calculadas.
    /// </summary>
    public async Task<List<InvestimentoDto>> Executar(CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();

        var investimentos = await _investimentoRepositorio.ObterTodos(cancellationToken).ConfigureAwait(false);
        var resultado = new List<InvestimentoDto>();

        foreach (var inv in investimentos)
        {
            var movimentacoes = await _investimentoRepositorio
                .ObterMovimentacoesPorInvestimento(inv.Id, cancellationToken)
                .ConfigureAwait(false);

            resultado.Add(CriarInvestimento.MapearDto(inv, movimentacoes));
        }

        return resultado;
    }
}
