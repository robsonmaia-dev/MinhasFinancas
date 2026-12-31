using MinhasFinancas.Aplicacao.Interfaces;
using MinhasFinancas.Dominio.Entidades;
using MinhasFinancas.Dominio.ObjetosValor;
using MinhasFinancas.Dominio.Servicos;

namespace MinhasFinancas.Aplicacao.CasosDeUso.GerenciarDespesasRecorrentes;

/// <summary>
/// Dados necessários para cadastrar uma despesa ou receita recorrente mensal ou finita.
/// </summary>
public record CriarDespesaRecorrenteRequest(
    string Descricao,
    decimal ValorEstimado,
    int DiaVencimento,
    Guid? CategoriaId = null,
    Guid? ContaPadraoId = null,
    MetodoPagamento Metodo = MetodoPagamento.Debito,
    Guid? CartaoPadraoId = null,
    int? TotalParcelas = null,
    int? AnoInicio = null,
    int? MesInicio = null,
    TipoTransacao Tipo = TipoTransacao.Despesa
);

/// <summary>
/// Dados necessários para editar os parâmetros de uma recorrência existente.
/// </summary>
public record EditarDespesaRecorrenteRequest(
    Guid Id,
    string Descricao,
    decimal ValorEstimado,
    int DiaVencimento,
    Guid? CategoriaId = null,
    Guid? ContaPadraoId = null,
    MetodoPagamento Metodo = MetodoPagamento.Debito,
    Guid? CartaoPadraoId = null,
    TipoTransacao? Tipo = null
);

/// <summary>
/// Dados de filtro para geração idempotente das recorrências do mês.
/// </summary>
public record GerarDespesasDoMesRequest(int Mes, int Ano);

/// <summary>
/// Resumo da execução da geração mensal de despesas e receitas recorrentes.
/// </summary>
public record GerarDespesasDoMesResponse(
    int QuantidadeGerada,
    int QuantidadeIgnoradaPorDuplicidade,
    List<Guid> TransacoesGeradasIds,
    int QuantidadeDespesasGeradas = 0,
    int QuantidadeReceitasGeradas = 0
);

/// <summary>
/// Representação resumida de uma recorrência cadastrada.
/// </summary>
public record DespesaRecorrenteDto(
    Guid Id,
    string Descricao,
    decimal ValorEstimado,
    int DiaVencimento,
    Guid? CategoriaId,
    Guid? ContaPadraoId,
    string Metodo,
    Guid? CartaoPadraoId,
    bool Ativa,
    int? TotalParcelas,
    int? AnoInicio,
    int? MesInicio,
    string Tipo = "Despesa"
);

/// <summary>
/// Caso de uso responsável por cadastrar uma nova despesa ou receita recorrente.
/// </summary>
public class CriarDespesaRecorrente(IDespesaRecorrenteRepositorio repositorio, IUnitOfWork unitOfWork)
{
    private readonly IDespesaRecorrenteRepositorio _repositorio = repositorio;
    private readonly IUnitOfWork _unitOfWork = unitOfWork;

    /// <summary>
    /// Cria e persiste uma recorrência.
    /// </summary>
    public async Task<DespesaRecorrenteDto> Executar(
        CriarDespesaRecorrenteRequest request,
        CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();

        var entidade = new DespesaRecorrente(
            descricao: new Texto(request.Descricao),
            valor: new ValorMonetario(request.ValorEstimado),
            dia: new DiaMes(request.DiaVencimento),
            categoriaId: request.CategoriaId,
            contaId: request.ContaPadraoId,
            metodo: request.Metodo,
            cartaoPadraoId: request.CartaoPadraoId,
            totalParcelas: request.TotalParcelas,
            anoInicio: request.AnoInicio,
            mesInicio: request.MesInicio,
            tipo: request.Tipo
        );

        await _repositorio.Salvar(entidade, cancellationToken).ConfigureAwait(false);
        await _unitOfWork.SalvarAlteracoesAsync(cancellationToken).ConfigureAwait(false);

        return MapearDto(entidade);
    }

    internal static DespesaRecorrenteDto MapearDto(DespesaRecorrente e) => new(
        e.Id,
        e.Descricao.Valor,
        e.ValorEstimado.Valor,
        e.DiaVencimento.Valor,
        e.CategoriaId,
        e.ContaPadraoId,
        e.Metodo.ToString(),
        e.CartaoPadraoId,
        e.Ativa,
        e.TotalParcelas,
        e.AnoInicio,
        e.MesInicio,
        e.Tipo.ToString()
    );
}

/// <summary>
/// Caso de uso responsável por editar uma recorrência existente.
/// </summary>
public class EditarDespesaRecorrente(IDespesaRecorrenteRepositorio repositorio, IUnitOfWork unitOfWork)
{
    private readonly IDespesaRecorrenteRepositorio _repositorio = repositorio;
    private readonly IUnitOfWork _unitOfWork = unitOfWork;

    /// <summary>
    /// Atualiza os dados principais da recorrência.
    /// </summary>
    public async Task<DespesaRecorrenteDto> Executar(
        EditarDespesaRecorrenteRequest request,
        CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();

        var entidade = await _repositorio.ObterPorId(request.Id, cancellationToken).ConfigureAwait(false)
                       ?? throw new KeyNotFoundException("Recorrência não encontrada!");

        entidade.AtualizarDados(
            new Texto(request.Descricao),
            new ValorMonetario(request.ValorEstimado),
            new DiaMes(request.DiaVencimento),
            request.CategoriaId,
            request.ContaPadraoId,
            request.Metodo,
            request.CartaoPadraoId,
            request.Tipo);

        await _repositorio.Atualizar(entidade, cancellationToken).ConfigureAwait(false);
        await _unitOfWork.SalvarAlteracoesAsync(cancellationToken).ConfigureAwait(false);

        return CriarDespesaRecorrente.MapearDto(entidade);
    }
}

/// <summary>
/// Caso de uso responsável por listar as recorrências cadastradas.
/// </summary>
public class ListarDespesasRecorrentes(IDespesaRecorrenteRepositorio repositorio)
{
    private readonly IDespesaRecorrenteRepositorio _repositorio = repositorio;

    /// <summary>
    /// Retorna todas as despesas e receitas recorrentes cadastradas.
    /// </summary>
    public async Task<List<DespesaRecorrenteDto>> Executar(CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();

        var lista = await _repositorio.ObterTodos(cancellationToken).ConfigureAwait(false);
        return lista.Select(CriarDespesaRecorrente.MapearDto).ToList();
    }
}

/// <summary>
/// Caso de uso responsável por desativar uma recorrência.
/// </summary>
public class DesativarDespesaRecorrente(IDespesaRecorrenteRepositorio repositorio, IUnitOfWork unitOfWork)
{
    private readonly IDespesaRecorrenteRepositorio _repositorio = repositorio;
    private readonly IUnitOfWork _unitOfWork = unitOfWork;

    /// <summary>
    /// Desativa a recorrência informada.
    /// </summary>
    public async Task Executar(Guid id, CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();

        var entidade = await _repositorio.ObterPorId(id, cancellationToken).ConfigureAwait(false)
                       ?? throw new KeyNotFoundException("Recorrência não encontrada!");

        entidade.Desativar();
        await _repositorio.Atualizar(entidade, cancellationToken).ConfigureAwait(false);
        await _unitOfWork.SalvarAlteracoesAsync(cancellationToken).ConfigureAwait(false);
    }
}

/// <summary>
/// Caso de uso responsável por reativar uma recorrência previamente desativada.
/// </summary>
public class ReativarDespesaRecorrente(IDespesaRecorrenteRepositorio repositorio, IUnitOfWork unitOfWork)
{
    private readonly IDespesaRecorrenteRepositorio _repositorio = repositorio;
    private readonly IUnitOfWork _unitOfWork = unitOfWork;

    /// <summary>
    /// Reativa a recorrência informada.
    /// </summary>
    public async Task Executar(Guid id, CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();

        var entidade = await _repositorio.ObterPorId(id, cancellationToken).ConfigureAwait(false)
                       ?? throw new KeyNotFoundException("Recorrência não encontrada!");

        entidade.Reativar();
        await _repositorio.Atualizar(entidade, cancellationToken).ConfigureAwait(false);
        await _unitOfWork.SalvarAlteracoesAsync(cancellationToken).ConfigureAwait(false);
    }
}

/// <summary>
/// Caso de uso responsável por gerar de forma idempotente as despesas e receitas pendentes do mês.
/// </summary>
public class GerarDespesasDoMes(
    IDespesaRecorrenteRepositorio recorrenteRepositorio,
    ITransacaoRepositorio transacaoRepositorio,
    ICartaoRepositorio cartaoRepositorio,
    IFaturaCartaoRepositorio faturaCartaoRepositorio,
    IUnitOfWork unitOfWork)
{
    private readonly IDespesaRecorrenteRepositorio _recorrenteRepositorio = recorrenteRepositorio;
    private readonly ITransacaoRepositorio _transacaoRepositorio = transacaoRepositorio;
    private readonly ICartaoRepositorio _cartaoRepositorio = cartaoRepositorio;
    private readonly IFaturaCartaoRepositorio _faturaCartaoRepositorio = faturaCartaoRepositorio;
    private readonly IUnitOfWork _unitOfWork = unitOfWork;

    /// <summary>
    /// Gera todas as despesas e receitas recorrentes elegíveis para o mês e ano sem duplicar lançamentos existentes.
    /// </summary>
    public async Task<GerarDespesasDoMesResponse> Executar(
        GerarDespesasDoMesRequest request,
        CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();

        if (request.Mes < 1 || request.Mes > 12)
            throw new ArgumentOutOfRangeException(nameof(request), "O mês deve estar entre 1 e 12.");

        var ativas = await _recorrenteRepositorio.ObterAtivas(cancellationToken).ConfigureAwait(false);
        var transacoesGeradas = new List<Guid>();
        int ignoradas = 0;
        int despesasGeradas = 0;
        int receitasGeradas = 0;

        foreach (var recorrencia in ativas)
        {
            if (!recorrencia.EhElegivelNaCompetencia(request.Ano, request.Mes, out int? numeroParcela))
                continue;

            bool jaExiste = await _transacaoRepositorio
                .ExisteRecorrenteNaCompetencia(recorrencia.Id, request.Ano, request.Mes, cancellationToken)
                .ConfigureAwait(false);

            if (jaExiste)
            {
                ignoradas++;
                continue;
            }

            var dataLancamento = NormalizadorData.ParaUtc(
                recorrencia.DiaVencimento.ObterDataParaOMes(request.Mes, request.Ano));

            string descricao = (numeroParcela.HasValue && recorrencia.TotalParcelas.HasValue)
                ? $"{recorrencia.Descricao.Valor} ({numeroParcela.Value}/{recorrencia.TotalParcelas.Value})"
                : recorrencia.Descricao.Valor;

            if (recorrencia.Tipo == TipoTransacao.Despesa && recorrencia.Metodo == MetodoPagamento.CartaoCredito)
            {
                var cartaoId = recorrencia.CartaoPadraoId
                               ?? throw new InvalidOperationException("Recorrência no cartão sem cartão padrão definido.");

                var cartao = await _cartaoRepositorio.ObterPorId(cartaoId, cancellationToken).ConfigureAwait(false)
                             ?? throw new KeyNotFoundException("Cartão padrão da recorrência não encontrado!");

                var faturasEmAberto = await _faturaCartaoRepositorio
                    .ObterEmAbertoPorCartao(cartao.Id, cancellationToken)
                    .ConfigureAwait(false);
                decimal totalEmAberto = faturasEmAberto.Sum(f => f.ValorTotal.Valor);
                cartao.ValidarLimiteDisponivel(recorrencia.ValorEstimado, totalEmAberto);

                var fatura = await _faturaCartaoRepositorio
                    .ObterPorCompetencia(cartao.Id, request.Ano, request.Mes, cancellationToken)
                    .ConfigureAwait(false);

                bool faturaNova = fatura is null;
                fatura ??= new FaturaCartao(
                    cartao.Id,
                    request.Ano,
                    request.Mes,
                    cartao.DiaFechamento,
                    cartao.DiaVencimento);

                fatura.AdicionarLancamento(recorrencia.ValorEstimado);

                var transacaoCartao = new Transacao(
                    descricao: descricao,
                    valor: recorrencia.ValorEstimado,
                    data: dataLancamento,
                    tipo: TipoTransacao.Despesa,
                    metodo: MetodoPagamento.CartaoCredito,
                    estaPago: false,
                    cartaoId: cartao.Id,
                    categoriaId: recorrencia.CategoriaId,
                    faturaId: fatura.Id,
                    numeroParcela: numeroParcela,
                    totalParcelas: recorrencia.TotalParcelas,
                    despesaRecorrenteId: recorrencia.Id
                );

                if (faturaNova)
                    await _faturaCartaoRepositorio.Salvar(fatura, cancellationToken).ConfigureAwait(false);
                else
                    await _faturaCartaoRepositorio.Atualizar(fatura, cancellationToken).ConfigureAwait(false);

                await _transacaoRepositorio.Adicionar(transacaoCartao, cancellationToken).ConfigureAwait(false);
                transacoesGeradas.Add(transacaoCartao.Id);
                despesasGeradas++;
            }
            else
            {
                var transacaoConta = new Transacao(
                    descricao: descricao,
                    valor: recorrencia.ValorEstimado,
                    data: dataLancamento,
                    tipo: recorrencia.Tipo,
                    metodo: recorrencia.Metodo,
                    estaPago: false,
                    contaId: recorrencia.ContaPadraoId,
                    categoriaId: recorrencia.CategoriaId,
                    numeroParcela: numeroParcela,
                    totalParcelas: recorrencia.TotalParcelas,
                    despesaRecorrenteId: recorrencia.Id
                );

                await _transacaoRepositorio.Adicionar(transacaoConta, cancellationToken).ConfigureAwait(false);
                transacoesGeradas.Add(transacaoConta.Id);
                if (recorrencia.Tipo == TipoTransacao.Receita)
                    receitasGeradas++;
                else
                    despesasGeradas++;
            }
        }

        if (transacoesGeradas.Count > 0)
            await _unitOfWork.SalvarAlteracoesAsync(cancellationToken).ConfigureAwait(false);

        return new GerarDespesasDoMesResponse(
            transacoesGeradas.Count,
            ignoradas,
            transacoesGeradas,
            despesasGeradas,
            receitasGeradas);
    }
}
