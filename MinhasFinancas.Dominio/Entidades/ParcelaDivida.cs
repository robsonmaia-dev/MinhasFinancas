using MinhasFinancas.Dominio.ObjetosValor;
using MinhasFinancas.Dominio.Servicos;

namespace MinhasFinancas.Dominio.Entidades;

/// <summary>
/// Representa uma parcela individual de uma dívida ou financiamento.
/// </summary>
public class ParcelaDivida : IEntidadeComAmbiente
{
    /// <summary>
    /// Identificador único da parcela.
    /// </summary>
    public Guid Id { get; private set; } = Guid.NewGuid();

    /// <summary>
    /// Identificador da dívida à qual a parcela pertence.
    /// </summary>
    public Guid DividaId { get; private set; }

    /// <summary>
    /// Número sequencial da parcela (1 até N).
    /// </summary>
    public int NumeroParcela { get; private set; }

    /// <summary>
    /// Data de vencimento original contratada em UTC.
    /// </summary>
    public DateTime DataVencimentoOriginal { get; private set; }

    /// <summary>
    /// Valor contratado original da parcela.
    /// </summary>
    public ValorMonetario ValorOriginal { get; private set; }

    /// <summary>
    /// Situação atual da parcela.
    /// </summary>
    public StatusParcelaDivida Status { get; private set; } = StatusParcelaDivida.Pendente;

    /// <summary>
    /// Valor efetivamente desembolsado na quitação da parcela.
    /// </summary>
    public ValorMonetario? ValorPago { get; private set; }

    /// <summary>
    /// Economia obtida por desconto ou amortização antecipada.
    /// </summary>
    public ValorMonetario? ValorDesconto { get; private set; }

    /// <summary>
    /// Acréscimo de juros ou multa quando o valor pago supera o original.
    /// </summary>
    public ValorMonetario? ValorAcrescimo { get; private set; }

    /// <summary>
    /// Data real em que a parcela foi quitada em UTC.
    /// </summary>
    public DateTime? DataPagamento { get; private set; }

    /// <summary>
    /// Identificador opcional da transação de pagamento gerada em conta.
    /// </summary>
    public Guid? TransacaoId { get; private set; }

    /// <summary>
    /// Ambiente lógico ao qual a parcela pertence.
    /// </summary>
    public TipoAmbiente Ambiente { get; private set; } = TipoAmbiente.Producao;

    private ParcelaDivida()
    {
        ValorOriginal = 0m;
    }

    /// <summary>
    /// Inicializa uma nova parcela pendente de dívida.
    /// </summary>
    public ParcelaDivida(Guid dividaId, int numeroParcela, DateTime dataVencimentoOriginal, ValorMonetario valorOriginal)
    {
        if (dividaId == Guid.Empty)
            throw new ArgumentException("O identificador da dívida é obrigatório.", nameof(dividaId));

        if (numeroParcela < 1)
            throw new ArgumentOutOfRangeException(nameof(numeroParcela), "O número da parcela deve ser maior que zero.");

        DividaId = dividaId;
        NumeroParcela = numeroParcela;
        DataVencimentoOriginal = NormalizadorData.ParaUtc(dataVencimentoOriginal);
        ValorOriginal = valorOriginal;
    }

    /// <summary>
    /// Registra o pagamento ou amortização antecipada da parcela calculando desconto ou acréscimo.
    /// </summary>
    public void RegistrarPagamento(
        ValorMonetario valorPago,
        DateTime dataPagamento,
        bool antecipada = false,
        Guid? transacaoId = null)
    {
        if (Status != StatusParcelaDivida.Pendente)
            throw new InvalidOperationException($"A parcela {NumeroParcela} já foi quitada.");

        ValorPago = valorPago;
        DataPagamento = NormalizadorData.ParaUtc(dataPagamento);
        TransacaoId = transacaoId;

        if (valorPago.Valor < ValorOriginal.Valor)
        {
            ValorDesconto = new ValorMonetario(ValorOriginal.Valor - valorPago.Valor);
            ValorAcrescimo = new ValorMonetario(0m);
        }
        else if (valorPago.Valor > ValorOriginal.Valor)
        {
            ValorDesconto = new ValorMonetario(0m);
            ValorAcrescimo = new ValorMonetario(valorPago.Valor - ValorOriginal.Valor);
        }
        else
        {
            ValorDesconto = new ValorMonetario(0m);
            ValorAcrescimo = new ValorMonetario(0m);
        }

        Status = antecipada ? StatusParcelaDivida.AmortizadaAntecipadamente : StatusParcelaDivida.Paga;
    }

    /// <summary>
    /// Define o ambiente lógico da parcela.
    /// </summary>
    public void DefinirAmbiente(TipoAmbiente ambiente)
    {
        Ambiente = ambiente;
    }

    internal ParcelaDivida ClonarParaAmbiente(
        TipoAmbiente ambiente,
        Guid novoId,
        Guid novaDividaId,
        Guid? novaTransacaoId)
    {
        var copia = new ParcelaDivida(novaDividaId, NumeroParcela, DataVencimentoOriginal, ValorOriginal)
        {
            Id = novoId,
            Status = Status,
            ValorPago = ValorPago,
            ValorDesconto = ValorDesconto,
            ValorAcrescimo = ValorAcrescimo,
            DataPagamento = DataPagamento,
            TransacaoId = novaTransacaoId
        };
        copia.DefinirAmbiente(ambiente);
        return copia;
    }
}
