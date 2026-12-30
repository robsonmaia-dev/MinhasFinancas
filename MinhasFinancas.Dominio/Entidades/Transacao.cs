using MinhasFinancas.Dominio.ObjetosValor;
using MinhasFinancas.Dominio.Servicos;

namespace MinhasFinancas.Dominio.Entidades;

/// <summary>
/// Representa um lançamento financeiro de receita, despesa ou movimentação.
/// </summary>
public class Transacao : IEntidadeComAmbiente
{
    /// <summary>
    /// Identificador único da transação.
    /// </summary>
    public Guid Id { get; private set; } = Guid.NewGuid();

    /// <summary>
    /// Descrição do lançamento.
    /// </summary>
    public Texto Descricao { get; private set; }

    /// <summary>
    /// Valor monetário efetivo positivo do lançamento.
    /// </summary>
    public ValorMonetario Valor { get; private set; }

    /// <summary>
    /// Valor de desconto obtido no pagamento, quando aplicável.
    /// </summary>
    public ValorMonetario? ValorDesconto { get; private set; }

    /// <summary>
    /// Data de competência do lançamento (ou da parcela) em UTC.
    /// </summary>
    public DateTime Data { get; private set; }

    /// <summary>
    /// Data original em que a compra foi realizada em UTC, quando distinta da competência da parcela.
    /// </summary>
    public DateTime? DataCompraOriginal { get; private set; }

    /// <summary>
    /// Tipo do lançamento financeiro.
    /// </summary>
    public TipoTransacao Tipo { get; private set; }

    /// <summary>
    /// Meio de pagamento utilizado.
    /// </summary>
    public MetodoPagamento Metodo { get; private set; }

    /// <summary>
    /// Indica se a transação já foi efetivada (paga ou recebida).
    /// </summary>
    public bool EstaPago { get; private set; }

    /// <summary>
    /// Indica se um lançamento do tipo Ajuste representa crédito positivo (true) ou débito negativo (false).
    /// </summary>
    public bool AjustePositivo { get; private set; } = true;

    /// <summary>
    /// Data em que a transação foi efetivada em UTC, quando aplicável.
    /// </summary>
    public DateTime? DataEfetivacao { get; private set; }

    /// <summary>
    /// Identificador da conta vinculada, quando aplicável.
    /// </summary>
    public Guid? ContaId { get; private set; }

    /// <summary>
    /// Identificador do cartão de crédito vinculado, quando aplicável.
    /// </summary>
    public Guid? CartaoId { get; private set; }

    /// <summary>
    /// Identificador da categoria associada.
    /// </summary>
    public Guid? CategoriaId { get; private set; }

    /// <summary>
    /// Identificador da fatura de cartão à qual a transação pertence.
    /// </summary>
    public Guid? FaturaId { get; private set; }

    /// <summary>
    /// Número da parcela atual em compras parceladas.
    /// </summary>
    public int? NumeroParcela { get; private set; }

    /// <summary>
    /// Quantidade total de parcelas em compras parceladas.
    /// </summary>
    public int? TotalParcelas { get; private set; }

    /// <summary>
    /// Identificador compartilhado entre todas as parcelas de uma mesma compra.
    /// </summary>
    public Guid? GrupoParcelamentoId { get; private set; }

    /// <summary>
    /// Identificador da despesa recorrente que originou o lançamento, quando aplicável.
    /// </summary>
    public Guid? DespesaRecorrenteId { get; private set; }

    /// <summary>
    /// Ambiente lógico ao qual a transação pertence.
    /// </summary>
    public TipoAmbiente Ambiente { get; private set; } = TipoAmbiente.Producao;

    private Transacao()
    {
        Descricao = null!;
        Valor = 0m;
    }

    /// <summary>
    /// Inicializa uma nova instância de <see cref="Transacao"/>.
    /// </summary>
    public Transacao(
        Texto descricao,
        ValorMonetario valor,
        DateTime data,
        TipoTransacao tipo,
        MetodoPagamento metodo,
        bool estaPago = false,
        Guid? contaId = null,
        Guid? cartaoId = null,
        Guid? categoriaId = null,
        Guid? faturaId = null,
        int? numeroParcela = null,
        int? totalParcelas = null,
        Guid? grupoParcelamentoId = null,
        DateTime? dataEfetivacao = null,
        Guid? despesaRecorrenteId = null,
        ValorMonetario? valorDesconto = null,
        DateTime? dataCompraOriginal = null,
        bool ajustePositivo = true)
    {
        if (metodo == MetodoPagamento.CartaoCredito && cartaoId == null)
            throw new ArgumentException("Transações no crédito precisam de um cartão.");

        if (numeroParcela.HasValue && totalParcelas.HasValue && numeroParcela > totalParcelas)
            throw new ArgumentException("O número da parcela não pode ser maior que o total de parcelas.");

        Descricao = descricao;
        Valor = valor;
        ValorDesconto = valorDesconto;
        Data = NormalizadorData.ParaUtc(data);
        DataCompraOriginal = dataCompraOriginal.HasValue ? NormalizadorData.ParaUtc(dataCompraOriginal.Value) : null;
        Tipo = tipo;
        Metodo = metodo;
        ContaId = contaId;
        CartaoId = cartaoId;
        CategoriaId = categoriaId;
        FaturaId = faturaId;
        NumeroParcela = numeroParcela;
        TotalParcelas = totalParcelas;
        GrupoParcelamentoId = grupoParcelamentoId;
        DespesaRecorrenteId = despesaRecorrenteId;
        EstaPago = estaPago;
        AjustePositivo = ajustePositivo;
        DataEfetivacao = estaPago
            ? NormalizadorData.ParaUtc(dataEfetivacao ?? Data)
            : null;
    }

    /// <summary>
    /// Atualiza os dados editáveis da transação.
    /// </summary>
    public void AtualizarDados(
        Texto descricao,
        ValorMonetario valor,
        DateTime data,
        Guid? contaId,
        Guid? categoriaId)
    {
        Descricao = descricao;
        Valor = valor;
        Data = NormalizadorData.ParaUtc(data);
        ContaId = contaId;
        CategoriaId = categoriaId;
    }

    /// <summary>
    /// Marca a transação pendente como efetivada (paga ou recebida).
    /// </summary>
    public void ConfirmarPagamento(DateTime? dataEfetivacao = null)
    {
        if (EstaPago)
            throw new InvalidOperationException("Esta transação já foi paga.");

        EstaPago = true;
        DataEfetivacao = NormalizadorData.ParaUtc(dataEfetivacao ?? DateTime.UtcNow);
    }

    /// <summary>
    /// Estorna a efetivação da transação retornando-a ao estado pendente.
    /// </summary>
    public void EstornarPagamento()
    {
        if (!EstaPago)
            throw new InvalidOperationException("Esta transação ainda não foi efetivada.");

        EstaPago = false;
        DataEfetivacao = null;
    }

    /// <summary>
    /// Define o ambiente lógico da transação.
    /// </summary>
    public void DefinirAmbiente(TipoAmbiente ambiente)
    {
        Ambiente = ambiente;
    }

    internal Transacao ClonarParaAmbiente(
        TipoAmbiente ambiente,
        Guid novoId,
        Guid? novaContaId,
        Guid? novoCartaoId,
        Guid? novaCategoriaId,
        Guid? novaFaturaId,
        Guid? novoGrupoParcelamentoId,
        Guid? novaDespesaRecorrenteId)
    {
        var copia = new Transacao(
            descricao: Descricao,
            valor: Valor,
            data: Data,
            tipo: Tipo,
            metodo: Metodo,
            estaPago: EstaPago,
            contaId: novaContaId,
            cartaoId: novoCartaoId,
            categoriaId: novaCategoriaId,
            faturaId: novaFaturaId,
            numeroParcela: NumeroParcela,
            totalParcelas: TotalParcelas,
            grupoParcelamentoId: novoGrupoParcelamentoId,
            dataEfetivacao: DataEfetivacao,
            despesaRecorrenteId: novaDespesaRecorrenteId,
            valorDesconto: ValorDesconto,
            dataCompraOriginal: DataCompraOriginal,
            ajustePositivo: AjustePositivo)
        {
            Id = novoId
        };
        copia.DefinirAmbiente(ambiente);
        return copia;
    }
}
