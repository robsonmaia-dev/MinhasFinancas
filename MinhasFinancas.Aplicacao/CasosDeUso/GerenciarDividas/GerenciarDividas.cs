using MinhasFinancas.Aplicacao.Interfaces;
using MinhasFinancas.Dominio.Entidades;
using MinhasFinancas.Dominio.ObjetosValor;

namespace MinhasFinancas.Aplicacao.CasosDeUso.GerenciarDividas;

/// <summary>
/// Dados necessários para cadastrar uma dívida com controle de juros e parcelas.
/// </summary>
public record CriarDividaRequest(
    string Nome,
    decimal ValorTotalComJuros,
    int TotalParcelas,
    decimal ValorParcela,
    decimal? ValorRealSemJuros = null,
    DateTime? DataInicio = null,
    int DiaVencimento = 10,
    decimal? SaldoDevedorRealAtual = null
);

/// <summary>
/// Dados necessários para pagar ou amortizar antecipadamente uma parcela específica da dívida.
/// </summary>
public record PagarParcelaDividaRequest(
    Guid DividaId,
    int NumeroParcela,
    decimal ValorPago,
    DateTime DataPagamento,
    bool Antecipada = false,
    Guid? ContaId = null,
    Guid? CategoriaId = null
);

/// <summary>
/// Dados para atualização do saldo devedor real à vista junto ao credor.
/// </summary>
public record AtualizarSaldoRealDividaRequest(Guid DividaId, decimal? SaldoDevedorRealAtual);

/// <summary>
/// Representação de saída de uma parcela de dívida.
/// </summary>
public record ParcelaDividaDto(
    Guid Id,
    int NumeroParcela,
    DateTime DataVencimentoOriginal,
    decimal ValorOriginal,
    string Status,
    decimal? ValorPago,
    decimal? ValorDesconto,
    decimal? ValorAcrescimo,
    DateTime? DataPagamento
);

/// <summary>
/// Representação consolidada de uma dívida com métricas de juros e economia por amortização.
/// </summary>
public record DividaDto(
    Guid Id,
    string Nome,
    decimal ValorTotalComJuros,
    decimal ValorRealSemJuros,
    decimal JurosTotaisPrevistos,
    decimal? SaldoDevedorRealAtual,
    decimal SaldoDevedorContratualRestante,
    decimal TotalJaPago,
    decimal TotalEconomizadoEmDescontos,
    int TotalParcelas,
    int ParcelasPagas,
    decimal ValorParcela,
    List<ParcelaDividaDto> Parcelas
);

/// <summary>
/// Caso de uso responsável por cadastrar uma dívida com geração automática das parcelas.
/// </summary>
public class CriarDivida(IDividaRepositorio repositorio, IUnitOfWork unitOfWork)
{
    private readonly IDividaRepositorio _repositorio = repositorio;
    private readonly IUnitOfWork _unitOfWork = unitOfWork;

    /// <summary>
    /// Cria e persiste uma nova dívida.
    /// </summary>
    public async Task<DividaDto> Executar(CriarDividaRequest request, CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();

        ValorMonetario? valorReal = request.ValorRealSemJuros.HasValue
            ? new ValorMonetario(request.ValorRealSemJuros.Value)
            : null;

        ValorMonetario? saldoReal = request.SaldoDevedorRealAtual.HasValue
            ? new ValorMonetario(request.SaldoDevedorRealAtual.Value)
            : null;

        var divida = new Divida(
            nome: new Texto(request.Nome),
            valorTotal: new ValorMonetario(request.ValorTotalComJuros),
            totalParcelas: request.TotalParcelas,
            valorParcela: new ValorMonetario(request.ValorParcela),
            valorRealSemJuros: valorReal,
            dataInicio: request.DataInicio,
            diaVencimento: new DiaMes(request.DiaVencimento),
            saldoDevedorRealAtual: saldoReal
        );

        await _repositorio.Salvar(divida, cancellationToken).ConfigureAwait(false);
        await _unitOfWork.SalvarAlteracoesAsync(cancellationToken).ConfigureAwait(false);

        return MapearDto(divida);
    }

    internal static DividaDto MapearDto(Divida d) => new(
        Id: d.Id,
        Nome: d.Nome.Valor,
        ValorTotalComJuros: d.ValorTotalOriginal.Valor,
        ValorRealSemJuros: d.ValorRealSemJuros.Valor,
        JurosTotaisPrevistos: d.CalcularJurosTotaisPrevistos(),
        SaldoDevedorRealAtual: d.SaldoDevedorRealAtual?.Valor,
        SaldoDevedorContratualRestante: d.CalcularSaldoDevedor(),
        TotalJaPago: d.CalcularTotalJaPago(),
        TotalEconomizadoEmDescontos: d.CalcularTotalEconomizadoEmDescontos(),
        TotalParcelas: d.TotalParcelas,
        ParcelasPagas: d.ParcelasPagas,
        ValorParcela: d.ValorParcela.Valor,
        Parcelas: d.Parcelas
            .OrderBy(p => p.NumeroParcela)
            .Select(p => new ParcelaDividaDto(
                p.Id,
                p.NumeroParcela,
                p.DataVencimentoOriginal,
                p.ValorOriginal.Valor,
                p.Status.ToString(),
                p.ValorPago?.Valor,
                p.ValorDesconto?.Valor,
                p.ValorAcrescimo?.Valor,
                p.DataPagamento))
            .ToList()
    );
}

/// <summary>
/// Caso de uso responsável por pagar ou amortizar antecipadamente uma parcela específica de dívida.
/// </summary>
public class PagarParcelaDivida(
    IDividaRepositorio dividaRepositorio,
    IContaRepositorio contaRepositorio,
    ITransacaoRepositorio transacaoRepositorio,
    IUnitOfWork unitOfWork)
{
    private readonly IDividaRepositorio _dividaRepositorio = dividaRepositorio;
    private readonly IContaRepositorio _contaRepositorio = contaRepositorio;
    private readonly ITransacaoRepositorio _transacaoRepositorio = transacaoRepositorio;
    private readonly IUnitOfWork _unitOfWork = unitOfWork;

    /// <summary>
    /// Quita a parcela informada registrando desconto ou acréscimo e debitando a conta quando informada.
    /// </summary>
    public async Task<ParcelaDividaDto> Executar(
        PagarParcelaDividaRequest request,
        CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();

        var divida = await _dividaRepositorio.ObterPorId(request.DividaId, cancellationToken).ConfigureAwait(false)
                     ?? throw new KeyNotFoundException("Dívida não encontrada!");

        var valorPago = new ValorMonetario(request.ValorPago);
        Guid? transacaoId = null;

        var parcela = divida.PagarParcela(
            request.NumeroParcela,
            valorPago,
            request.DataPagamento,
            request.Antecipada,
            transacaoId);

        if (request.ContaId.HasValue)
        {
            var conta = await _contaRepositorio.ObterPorId(request.ContaId.Value, cancellationToken).ConfigureAwait(false)
                        ?? throw new KeyNotFoundException("Conta pagadora não encontrada!");

            conta.Debitar(valorPago);

            string sufixo = request.Antecipada ? " (Amortização)" : string.Empty;
            var transacao = new Transacao(
                descricao: $"{divida.Nome.Valor} {parcela.NumeroParcela}/{divida.TotalParcelas}{sufixo}",
                valor: valorPago,
                data: request.DataPagamento,
                tipo: TipoTransacao.Despesa,
                metodo: MetodoPagamento.Debito,
                estaPago: true,
                contaId: conta.Id,
                categoriaId: request.CategoriaId,
                numeroParcela: parcela.NumeroParcela,
                totalParcelas: divida.TotalParcelas,
                dataEfetivacao: request.DataPagamento,
                valorDesconto: parcela.ValorDesconto
            );

            await _contaRepositorio.Atualizar(conta, cancellationToken).ConfigureAwait(false);
            await _transacaoRepositorio.Adicionar(transacao, cancellationToken).ConfigureAwait(false);
        }

        await _dividaRepositorio.Atualizar(divida, cancellationToken).ConfigureAwait(false);
        await _unitOfWork.SalvarAlteracoesAsync(cancellationToken).ConfigureAwait(false);

        return new ParcelaDividaDto(
            parcela.Id,
            parcela.NumeroParcela,
            parcela.DataVencimentoOriginal,
            parcela.ValorOriginal.Valor,
            parcela.Status.ToString(),
            parcela.ValorPago?.Valor,
            parcela.ValorDesconto?.Valor,
            parcela.ValorAcrescimo?.Valor,
            parcela.DataPagamento
        );
    }
}

/// <summary>
/// Caso de uso responsável por atualizar o saldo devedor real à vista de uma dívida.
/// </summary>
public class AtualizarSaldoRealDivida(IDividaRepositorio repositorio, IUnitOfWork unitOfWork)
{
    private readonly IDividaRepositorio _repositorio = repositorio;
    private readonly IUnitOfWork _unitOfWork = unitOfWork;

    /// <summary>
    /// Atualiza o saldo devedor real informado pelo credor.
    /// </summary>
    public async Task Executar(AtualizarSaldoRealDividaRequest request, CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();

        var divida = await _repositorio.ObterPorId(request.DividaId, cancellationToken).ConfigureAwait(false)
                     ?? throw new KeyNotFoundException("Dívida não encontrada!");

        ValorMonetario? novoSaldo = request.SaldoDevedorRealAtual.HasValue
            ? new ValorMonetario(request.SaldoDevedorRealAtual.Value)
            : null;

        divida.AtualizarSaldoDevedorReal(novoSaldo);
        await _repositorio.Atualizar(divida, cancellationToken).ConfigureAwait(false);
        await _unitOfWork.SalvarAlteracoesAsync(cancellationToken).ConfigureAwait(false);
    }
}

/// <summary>
/// Caso de uso responsável por listar todas as dívidas e suas métricas.
/// </summary>
public class ListarDividas(IDividaRepositorio repositorio)
{
    private readonly IDividaRepositorio _repositorio = repositorio;

    /// <summary>
    /// Retorna todas as dívidas cadastradas.
    /// </summary>
    public async Task<List<DividaDto>> Executar(CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();

        var lista = await _repositorio.ObterTodos(cancellationToken).ConfigureAwait(false);
        return lista.Select(CriarDivida.MapearDto).ToList();
    }
}
