using MinhasFinancas.Aplicacao.Interfaces;
using MinhasFinancas.Dominio.Entidades;
using MinhasFinancas.Dominio.Servicos;

namespace MinhasFinancas.Aplicacao.CasosDeUso.RegistrarGastoNoCartao;

/// <summary>
/// Caso de uso responsável por registrar gastos à vista ou parcelados em faturas de cartão de crédito.
/// </summary>
public class RegistrarGastoNoCartao(
    ICartaoRepositorio cartaoRepositorio,
    IFaturaCartaoRepositorio faturaCartaoRepositorio,
    ITransacaoRepositorio transacaoRepositorio,
    IUnitOfWork unitOfWork)
{
    private readonly ICartaoRepositorio _cartaoRepositorio = cartaoRepositorio;
    private readonly IFaturaCartaoRepositorio _faturaCartaoRepositorio = faturaCartaoRepositorio;
    private readonly ITransacaoRepositorio _transacaoRepositorio = transacaoRepositorio;
    private readonly IUnitOfWork _unitOfWork = unitOfWork;

    /// <summary>
    /// Executa o lançamento no cartão: compras à vista permanecem no mês da compra e parceladas seguem o vencimento da fatura.
    /// </summary>
    public async Task<RegistrarGastoNoCartaoResponse> Executar(
        RegistrarGastoNoCartaoRequest request,
        CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();

        if (request.Valor <= 0)
            throw new ArgumentException("O valor da compra no cartão deve ser maior que zero.", nameof(request));

        if (request.Parcelas < 1 || request.Parcelas > 120)
            throw new ArgumentException("A quantidade de parcelas deve estar entre 1 e 120.", nameof(request));

        var cartao = await _cartaoRepositorio.ObterPorId(request.CartaoId, cancellationToken).ConfigureAwait(false)
                     ?? throw new KeyNotFoundException("Cartão não encontrado!");

        var faturasEmAberto = await _faturaCartaoRepositorio.ObterEmAbertoPorCartao(cartao.Id, cancellationToken).ConfigureAwait(false);
        decimal totalEmAberto = faturasEmAberto.Sum(f => f.ValorTotal.Valor);
        cartao.ValidarLimiteDisponivel(request.Valor, totalEmAberto);

        var dataCompraUtc = NormalizadorData.ParaUtc(request.Data);
        var (anoInicial, mesInicial) = (request.AnoFatura.HasValue && request.MesFatura.HasValue)
            ? (request.AnoFatura.Value, request.MesFatura.Value)
            : cartao.CalcularCompetenciaFatura(dataCompraUtc);

        var competenciaInicial = new DateTime(anoInicial, mesInicial, 1, 0, 0, 0, DateTimeKind.Utc);
        var grupoId = Guid.NewGuid();

        decimal valorBaseParcela = Math.Floor((request.Valor / request.Parcelas) * 100m) / 100m;
        decimal diferencaCentavos = request.Valor - (valorBaseParcela * request.Parcelas);

        var faturasAfetadas = new List<Guid>();
        var transacoesIds = new List<Guid>();

        for (int parcela = 1; parcela <= request.Parcelas; parcela++)
        {
            var competenciaParcela = competenciaInicial.AddMonths(parcela - 1);
            decimal valorParcela = parcela == 1 ? valorBaseParcela + diferencaCentavos : valorBaseParcela;

            var fatura = await _faturaCartaoRepositorio
                .ObterPorCompetencia(cartao.Id, competenciaParcela.Year, competenciaParcela.Month, cancellationToken)
                .ConfigureAwait(false);

            bool faturaNova = fatura is null;
            fatura ??= new FaturaCartao(
                cartao.Id,
                competenciaParcela.Year,
                competenciaParcela.Month,
                cartao.DiaFechamento,
                cartao.DiaVencimento);

            fatura.AdicionarLancamento(valorParcela);

            string descricaoParcela = request.Parcelas > 1
                ? $"{request.Descricao.Trim()} ({parcela}/{request.Parcelas})"
                : request.Descricao.Trim();

            var dataLancamento = request.Parcelas > 1
                ? fatura.DataVencimento
                : dataCompraUtc;

            var transacao = new Transacao(
                descricao: descricaoParcela,
                valor: valorParcela,
                data: dataLancamento,
                tipo: TipoTransacao.Despesa,
                metodo: MetodoPagamento.CartaoCredito,
                estaPago: false,
                cartaoId: cartao.Id,
                categoriaId: request.CategoriaId,
                faturaId: fatura.Id,
                numeroParcela: parcela,
                totalParcelas: request.Parcelas,
                grupoParcelamentoId: grupoId,
                dataCompraOriginal: dataCompraUtc
            );

            if (faturaNova)
                await _faturaCartaoRepositorio.Salvar(fatura, cancellationToken).ConfigureAwait(false);
            else
                await _faturaCartaoRepositorio.Atualizar(fatura, cancellationToken).ConfigureAwait(false);

            await _transacaoRepositorio.Adicionar(transacao, cancellationToken).ConfigureAwait(false);

            faturasAfetadas.Add(fatura.Id);
            transacoesIds.Add(transacao.Id);
        }

        await _unitOfWork.SalvarAlteracoesAsync(cancellationToken).ConfigureAwait(false);

        return new RegistrarGastoNoCartaoResponse(grupoId, faturasAfetadas, transacoesIds);
    }
}
