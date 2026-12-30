using MinhasFinancas.Dominio.ObjetosValor;
using MinhasFinancas.Dominio.Servicos;

namespace MinhasFinancas.Dominio.Entidades;

/// <summary>
/// Representa a fatura mensal fechada ou em aberto de um cartão de crédito.
/// </summary>
public class FaturaCartao : IEntidadeComAmbiente
{
    /// <summary>
    /// Identificador único da fatura.
    /// </summary>
    public Guid Id { get; private set; } = Guid.NewGuid();

    /// <summary>
    /// Identificador do cartão de crédito associado.
    /// </summary>
    public Guid CartaoId { get; private set; }

    /// <summary>
    /// Ano de vencimento da fatura.
    /// </summary>
    public int Ano { get; private set; }

    /// <summary>
    /// Mês de vencimento da fatura (1 a 12).
    /// </summary>
    public int Mes { get; private set; }

    /// <summary>
    /// Data de fechamento da fatura em UTC.
    /// </summary>
    public DateTime DataFechamento { get; private set; }

    /// <summary>
    /// Data de vencimento da fatura em UTC.
    /// </summary>
    public DateTime DataVencimento { get; private set; }

    /// <summary>
    /// Situação atual da fatura.
    /// </summary>
    public StatusFatura Status { get; private set; } = StatusFatura.Aberta;

    /// <summary>
    /// Valor total acumulado dos lançamentos da fatura.
    /// </summary>
    public ValorMonetario ValorTotal { get; private set; } = 0m;

    /// <summary>
    /// Valor efetivamente pago quando a fatura é quitada.
    /// </summary>
    public ValorMonetario? ValorPago { get; private set; }

    /// <summary>
    /// Data em que a fatura foi paga em UTC.
    /// </summary>
    public DateTime? DataPagamento { get; private set; }

    /// <summary>
    /// Identificador da conta utilizada no pagamento da fatura.
    /// </summary>
    public Guid? ContaPagamentoId { get; private set; }

    /// <summary>
    /// Ambiente lógico ao qual a fatura pertence.
    /// </summary>
    public TipoAmbiente Ambiente { get; private set; } = TipoAmbiente.Producao;

    private FaturaCartao()
    {
    }

    /// <summary>
    /// Inicializa uma nova instância de <see cref="FaturaCartao"/> para uma competência específica.
    /// </summary>
    public FaturaCartao(Guid cartaoId, int ano, int mes, DiaMes diaFechamento, DiaMes diaVencimento)
    {
        if (cartaoId == Guid.Empty)
            throw new ArgumentException("O identificador do cartão é obrigatório.", nameof(cartaoId));

        if (mes < 1 || mes > 12)
            throw new ArgumentOutOfRangeException(nameof(mes), "O mês da fatura deve estar entre 1 e 12.");

        if (ano < 2000 || ano > 2100)
            throw new ArgumentOutOfRangeException(nameof(ano), "O ano da fatura é inválido.");

        CartaoId = cartaoId;
        Ano = ano;
        Mes = mes;

        var dataVencimentoLocal = diaVencimento.ObterDataParaOMes(mes, ano);
        DataVencimento = NormalizadorData.ParaUtc(dataVencimentoLocal);

        var competenciaFechamento = diaVencimento.Valor <= diaFechamento.Valor
            ? new DateTime(ano, mes, 1).AddMonths(-1)
            : new DateTime(ano, mes, 1);

        var dataFechamentoLocal = diaFechamento.ObterDataParaOMes(competenciaFechamento.Month, competenciaFechamento.Year);
        DataFechamento = NormalizadorData.ParaUtc(dataFechamentoLocal);
    }

    /// <summary>
    /// Adiciona o valor de um lançamento à fatura enquanto ela não estiver paga.
    /// </summary>
    public void AdicionarLancamento(ValorMonetario valor)
    {
        if (Status == StatusFatura.Paga)
            throw new InvalidOperationException("Não é possível adicionar lançamentos em uma fatura já paga.");

        ValorTotal += valor;
    }

    /// <summary>
    /// Remove o valor de um lançamento da fatura enquanto ela não estiver paga.
    /// </summary>
    public void RemoverLancamento(ValorMonetario valor)
    {
        if (Status == StatusFatura.Paga)
            throw new InvalidOperationException("Não é possível remover lançamentos de uma fatura já paga.");

        decimal novoValor = Math.Max(0m, ValorTotal.Valor - valor.Valor);
        ValorTotal = new ValorMonetario(novoValor);
    }

    /// <summary>
    /// Fecha uma fatura aberta para impedir novas compras do ciclo corrente.
    /// </summary>
    public void Fechar()
    {
        if (Status == StatusFatura.Paga)
            throw new InvalidOperationException("Não é possível fechar uma fatura que já foi paga.");

        Status = StatusFatura.Fechada;
    }

    /// <summary>
    /// Registra a quitação integral da fatura.
    /// </summary>
    public void RegistrarPagamento(Guid contaId, DateTime dataPagamento)
    {
        if (contaId == Guid.Empty)
            throw new ArgumentException("A conta pagadora é obrigatória.", nameof(contaId));

        if (Status == StatusFatura.Paga)
            throw new InvalidOperationException("Esta fatura já foi paga.");

        ContaPagamentoId = contaId;
        DataPagamento = NormalizadorData.ParaUtc(dataPagamento);
        ValorPago = ValorTotal;
        Status = StatusFatura.Paga;
    }

    /// <summary>
    /// Estorna o pagamento de uma fatura paga retornando-a para o estado fechada.
    /// </summary>
    public void EstornarPagamento()
    {
        if (Status != StatusFatura.Paga)
            throw new InvalidOperationException("Apenas faturas pagas podem ter o pagamento estornado.");

        Status = StatusFatura.Fechada;
        ValorPago = null;
        DataPagamento = null;
        ContaPagamentoId = null;
    }

    /// <summary>
    /// Define o ambiente lógico da fatura.
    /// </summary>
    public void DefinirAmbiente(TipoAmbiente ambiente)
    {
        Ambiente = ambiente;
    }

    internal FaturaCartao ClonarParaAmbiente(
        TipoAmbiente ambiente,
        Guid novoId,
        Guid novoCartaoId,
        Guid? novaContaPagamentoId)
    {
        var copia = new FaturaCartao
        {
            Id = novoId,
            CartaoId = novoCartaoId,
            Ano = Ano,
            Mes = Mes,
            DataFechamento = DataFechamento,
            DataVencimento = DataVencimento,
            Status = Status,
            ValorTotal = ValorTotal,
            ValorPago = ValorPago,
            DataPagamento = DataPagamento,
            ContaPagamentoId = novaContaPagamentoId
        };
        copia.DefinirAmbiente(ambiente);
        return copia;
    }
}
