using MinhasFinancas.Dominio.ObjetosValor;
using MinhasFinancas.Dominio.Servicos;

namespace MinhasFinancas.Dominio.Entidades;

/// <summary>
/// Representa uma dívida parcelada ou financiamento com controle de juros, saldo real e amortizações.
/// </summary>
public class Divida : IEntidadeComAmbiente
{
    private readonly List<ParcelaDivida> _parcelas = new();

    /// <summary>
    /// Identificador único da dívida.
    /// </summary>
    public Guid Id { get; private set; } = Guid.NewGuid();

    /// <summary>
    /// Nome identificador da dívida.
    /// </summary>
    public Texto Nome { get; private set; }

    /// <summary>
    /// Valor total contratado considerando juros das parcelas.
    /// </summary>
    public ValorMonetario ValorTotalOriginal { get; private set; }

    /// <summary>
    /// Valor principal financiado sem juros.
    /// </summary>
    public ValorMonetario ValorRealSemJuros { get; private set; }

    /// <summary>
    /// Saldo devedor atual informado pelo credor para quitação à vista, quando acompanhado.
    /// </summary>
    public ValorMonetario? SaldoDevedorRealAtual { get; private set; }

    /// <summary>
    /// Quantidade total de parcelas contratadas.
    /// </summary>
    public int TotalParcelas { get; private set; }

    /// <summary>
    /// Quantidade de parcelas já quitadas.
    /// </summary>
    public int ParcelasPagas { get; private set; } = 0;

    /// <summary>
    /// Valor base de cada parcela.
    /// </summary>
    public ValorMonetario ValorParcela { get; private set; }

    /// <summary>
    /// Dia do mês de vencimento padrão das parcelas.
    /// </summary>
    public DiaMes DiaVencimento { get; private set; }

    /// <summary>
    /// Data base de início da primeira parcela em UTC.
    /// </summary>
    public DateTime DataInicio { get; private set; }

    /// <summary>
    /// Parcelas individuais pertencentes à dívida.
    /// </summary>
    public IReadOnlyCollection<ParcelaDivida> Parcelas => _parcelas.AsReadOnly();

    /// <summary>
    /// Ambiente lógico ao qual a dívida pertence.
    /// </summary>
    public TipoAmbiente Ambiente { get; private set; } = TipoAmbiente.Producao;

    private Divida()
    {
        Nome = null!;
        ValorTotalOriginal = 0m;
        ValorRealSemJuros = 0m;
        ValorParcela = 0m;
        DiaVencimento = new DiaMes(10);
    }

    /// <summary>
    /// Inicializa uma nova instância de <see cref="Divida"/> gerando todas as parcelas contratadas.
    /// </summary>
    public Divida(
        Texto nome,
        ValorMonetario valorTotal,
        int totalParcelas,
        ValorMonetario valorParcela,
        ValorMonetario? valorRealSemJuros = null,
        DateTime? dataInicio = null,
        DiaMes? diaVencimento = null,
        ValorMonetario? saldoDevedorRealAtual = null)
    {
        if (totalParcelas < 1)
            throw new ArgumentOutOfRangeException(nameof(totalParcelas), "A dívida deve possuir pelo menos 1 parcela.");

        Nome = nome;
        ValorTotalOriginal = valorTotal;
        ValorRealSemJuros = valorRealSemJuros ?? valorTotal;
        SaldoDevedorRealAtual = saldoDevedorRealAtual;
        TotalParcelas = totalParcelas;
        ValorParcela = valorParcela;
        DiaVencimento = diaVencimento ?? new DiaMes(10);
        DataInicio = NormalizadorData.ParaUtc(dataInicio ?? DateTime.UtcNow);

        var baseCompetencia = new DateTime(DataInicio.Year, DataInicio.Month, 1, 0, 0, 0, DateTimeKind.Utc);
        for (int numero = 1; numero <= totalParcelas; numero++)
        {
            var competencia = baseCompetencia.AddMonths(numero - 1);
            var vencimento = DiaVencimento.ObterDataParaOMes(competencia.Month, competencia.Year);
            _parcelas.Add(new ParcelaDivida(Id, numero, vencimento, valorParcela));
        }
    }

    /// <summary>
    /// Calcula o total de juros previstos no contrato (total com juros menos valor real sem juros).
    /// </summary>
    public decimal CalcularJurosTotaisPrevistos()
    {
        return Math.Max(0m, ValorTotalOriginal.Valor - ValorRealSemJuros.Valor);
    }

    /// <summary>
    /// Soma os valores efetivamente pagos nas parcelas quitadas.
    /// </summary>
    public decimal CalcularTotalJaPago()
    {
        return _parcelas
            .Where(p => p.Status != StatusParcelaDivida.Pendente)
            .Sum(p => p.ValorPago?.Valor ?? 0m);
    }

    /// <summary>
    /// Soma toda a economia obtida por descontos e amortizações antecipadas.
    /// </summary>
    public decimal CalcularTotalEconomizadoEmDescontos()
    {
        return _parcelas.Sum(p => p.ValorDesconto?.Valor ?? 0m);
    }

    /// <summary>
    /// Calcula o saldo devedor contratual restante com base nas parcelas ainda pendentes.
    /// </summary>
    public decimal CalcularSaldoDevedor()
    {
        if (_parcelas.Count > 0)
        {
            return _parcelas
                .Where(p => p.Status == StatusParcelaDivida.Pendente)
                .Sum(p => p.ValorOriginal.Valor);
        }

        return Math.Max(0m, ValorTotalOriginal.Valor - (ParcelasPagas * ValorParcela.Valor));
    }

    /// <summary>
    /// Atualiza o saldo devedor real informado pelo credor para quitação à vista.
    /// </summary>
    public void AtualizarSaldoDevedorReal(ValorMonetario? novoSaldoReal)
    {
        SaldoDevedorRealAtual = novoSaldoReal;
    }

    /// <summary>
    /// Registra o pagamento ou amortização antecipada de uma parcela específica pelo número.
    /// </summary>
    public ParcelaDivida PagarParcela(
        int numeroParcela,
        ValorMonetario valorPago,
        DateTime dataPagamento,
        bool antecipada = false,
        Guid? transacaoId = null)
    {
        var parcela = _parcelas.FirstOrDefault(p => p.NumeroParcela == numeroParcela)
                      ?? throw new KeyNotFoundException($"Parcela {numeroParcela} não encontrada na dívida.");

        parcela.RegistrarPagamento(valorPago, dataPagamento, antecipada, transacaoId);
        ParcelasPagas = _parcelas.Count(p => p.Status != StatusParcelaDivida.Pendente);
        return parcela;
    }

    /// <summary>
    /// Registra a quitação da próxima parcela pendente mantendo compatibilidade com o fluxo simplificado.
    /// </summary>
    public void RegistrarPagamentoParcela()
    {
        var proxima = _parcelas.FirstOrDefault(p => p.Status == StatusParcelaDivida.Pendente);
        if (proxima is null)
            throw new InvalidOperationException("Todas as parcelas já foram pagas.");

        proxima.RegistrarPagamento(proxima.ValorOriginal, DateTime.UtcNow);
        ParcelasPagas = _parcelas.Count(p => p.Status != StatusParcelaDivida.Pendente);
    }

    /// <summary>
    /// Define o ambiente lógico da dívida e de suas parcelas.
    /// </summary>
    public void DefinirAmbiente(TipoAmbiente ambiente)
    {
        Ambiente = ambiente;
        foreach (var parcela in _parcelas)
            parcela.DefinirAmbiente(ambiente);
    }

    internal Divida ClonarParaAmbiente(
        TipoAmbiente ambiente,
        Guid novoId,
        Func<Guid, Guid> mapearParcelaId,
        Func<Guid?, Guid?> mapearTransacaoId)
    {
        var copia = new Divida
        {
            Id = novoId,
            Nome = Nome,
            ValorTotalOriginal = ValorTotalOriginal,
            ValorRealSemJuros = ValorRealSemJuros,
            SaldoDevedorRealAtual = SaldoDevedorRealAtual,
            TotalParcelas = TotalParcelas,
            ParcelasPagas = ParcelasPagas,
            ValorParcela = ValorParcela,
            DiaVencimento = DiaVencimento,
            DataInicio = DataInicio
        };

        foreach (var parcela in _parcelas)
        {
            copia._parcelas.Add(parcela.ClonarParaAmbiente(
                ambiente,
                mapearParcelaId(parcela.Id),
                novoId,
                mapearTransacaoId(parcela.TransacaoId)));
        }

        copia.DefinirAmbiente(ambiente);
        return copia;
    }
}
