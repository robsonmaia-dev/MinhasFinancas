using MinhasFinancas.Dominio.ObjetosValor;
using MinhasFinancas.Dominio.Servicos;

namespace MinhasFinancas.Dominio.Entidades;

/// <summary>
/// Representa um cartão de crédito com controle de limite e fechamento de fatura.
/// </summary>
public class CartaoCredito : IEntidadeComAmbiente
{
    /// <summary>
    /// Identificador único do cartão.
    /// </summary>
    public Guid Id { get; private set; } = Guid.NewGuid();

    /// <summary>
    /// Nome identificador do cartão.
    /// </summary>
    public string Nome { get; private set; }

    /// <summary>
    /// Limite total de crédito do cartão.
    /// </summary>
    public ValorMonetario Limite { get; private set; }

    /// <summary>
    /// Valor acumulado na fatura atual no fluxo simplificado legado.
    /// </summary>
    public ValorMonetario FaturaAtual { get; private set; } = 0;

    /// <summary>
    /// Dia do mês em que a fatura fecha.
    /// </summary>
    public DiaMes DiaFechamento { get; private set; }

    /// <summary>
    /// Dia do mês em que a fatura vence.
    /// </summary>
    public DiaMes DiaVencimento { get; private set; }

    /// <summary>
    /// Identificador opcional da conta padrão utilizada para pagar a fatura.
    /// </summary>
    public Guid? ContaPagamentoPadraoId { get; private set; }

    /// <summary>
    /// Ambiente lógico ao qual o cartão pertence.
    /// </summary>
    public TipoAmbiente Ambiente { get; private set; } = TipoAmbiente.Producao;

    private CartaoCredito()
    {
        Nome = string.Empty;
        Limite = 0m;
        DiaFechamento = new DiaMes(1);
        DiaVencimento = new DiaMes(10);
    }

    /// <summary>
    /// Inicializa um novo cartão de crédito mantendo compatibilidade com o construtor simplificado.
    /// </summary>
    public CartaoCredito(
        string nome,
        ValorMonetario limite,
        DiaMes? diaFechamento = null,
        DiaMes? diaVencimento = null,
        Guid? contaPagamentoPadraoId = null)
    {
        if (string.IsNullOrWhiteSpace(nome))
            throw new ArgumentException("O nome do cartão não pode estar vazio.", nameof(nome));

        Nome = nome.Trim();
        Limite = limite;
        DiaFechamento = diaFechamento ?? new DiaMes(1);
        DiaVencimento = diaVencimento ?? new DiaMes(10);
        ContaPagamentoPadraoId = contaPagamentoPadraoId;
    }

    /// <summary>
    /// Atualiza os dados cadastrais e datas de ciclo do cartão.
    /// </summary>
    public void AtualizarDados(
        string nome,
        DiaMes diaFechamento,
        DiaMes diaVencimento,
        Guid? contaPagamentoPadraoId)
    {
        if (string.IsNullOrWhiteSpace(nome))
            throw new ArgumentException("O nome do cartão não pode estar vazio.", nameof(nome));

        Nome = nome.Trim();
        DiaFechamento = diaFechamento;
        DiaVencimento = diaVencimento;
        ContaPagamentoPadraoId = contaPagamentoPadraoId;
    }

    /// <summary>
    /// Atualiza diretamente o limite vigente do cartão.
    /// </summary>
    public void AlterarLimite(ValorMonetario novoLimite)
    {
        Limite = novoLimite;
    }

    /// <summary>
    /// Adiciona uma despesa ao saldo legado da fatura atual validando o limite.
    /// </summary>
    public void AdicionarDespesa(ValorMonetario valor)
    {
        if (FaturaAtual + valor > Limite)
            throw new InvalidOperationException("Limite do cartão excedido");

        FaturaAtual += valor;
    }

    /// <summary>
    /// Registra o pagamento parcial ou total no fluxo legado da fatura atual.
    /// </summary>
    public void PagarFatura(ValorMonetario valor)
    {
        if (valor > FaturaAtual)
            throw new InvalidOperationException("Valor de pagamento excede o valor da fatura");

        FaturaAtual -= valor;
    }

    /// <summary>
    /// Valida se há limite disponível considerando todas as faturas em aberto do cartão.
    /// </summary>
    public void ValidarLimiteDisponivel(ValorMonetario valorCompra, ValorMonetario totalComprometidoEmAberto)
    {
        if (totalComprometidoEmAberto + valorCompra > Limite)
            throw new InvalidOperationException("Limite do cartão excedido");
    }

    /// <summary>
    /// Calcula o ano e o mês de vencimento da fatura correspondente à data da compra.
    /// </summary>
    public (int Ano, int Mes) CalcularCompetenciaFatura(DateTime dataCompra)
    {
        var dataUtc = NormalizadorData.ParaUtc(dataCompra);
        var competenciaFechamento = dataUtc.Day > DiaFechamento.Valor
            ? new DateTime(dataUtc.Year, dataUtc.Month, 1, 0, 0, 0, DateTimeKind.Utc).AddMonths(1)
            : new DateTime(dataUtc.Year, dataUtc.Month, 1, 0, 0, 0, DateTimeKind.Utc);

        var competenciaVencimento = DiaVencimento.Valor <= DiaFechamento.Valor
            ? competenciaFechamento.AddMonths(1)
            : competenciaFechamento;

        return (competenciaVencimento.Year, competenciaVencimento.Month);
    }

    /// <summary>
    /// Define o ambiente lógico do cartão.
    /// </summary>
    public void DefinirAmbiente(TipoAmbiente ambiente)
    {
        Ambiente = ambiente;
    }

    internal CartaoCredito ClonarParaAmbiente(TipoAmbiente ambiente, Guid novoId, Guid? novaContaPagamentoPadraoId)
    {
        var copia = new CartaoCredito(Nome, Limite, DiaFechamento, DiaVencimento, novaContaPagamentoPadraoId)
        {
            Id = novoId,
            FaturaAtual = FaturaAtual
        };
        copia.DefinirAmbiente(ambiente);
        return copia;
    }
}
