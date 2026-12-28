using MinhasFinancas.Dominio.ObjetosValor;
using MinhasFinancas.Dominio.Servicos;

namespace MinhasFinancas.Dominio.Entidades;

/// <summary>
/// Registra o histórico de aportes, resgates e atualizações de saldo de um investimento.
/// </summary>
public class AporteInvestimento : IEntidadeComAmbiente
{
    /// <summary>
    /// Identificador único da movimentação.
    /// </summary>
    public Guid Id { get; private set; } = Guid.NewGuid();

    /// <summary>
    /// Identificador do investimento associado.
    /// </summary>
    public Guid InvestimentoId { get; private set; }

    /// <summary>
    /// Data da movimentação em UTC.
    /// </summary>
    public DateTime Data { get; private set; }

    /// <summary>
    /// Valor da movimentação.
    /// </summary>
    public ValorMonetario Valor { get; private set; }

    /// <summary>
    /// Tipo da movimentação realizada.
    /// </summary>
    public TipoMovimentacaoInvestimento Tipo { get; private set; }

    /// <summary>
    /// Conta bancária opcional envolvida no aporte ou resgate.
    /// </summary>
    public Guid? ContaId { get; private set; }

    /// <summary>
    /// Observação opcional sobre a movimentação.
    /// </summary>
    public string? Observacao { get; private set; }

    /// <summary>
    /// Ambiente lógico ao qual o registro pertence.
    /// </summary>
    public TipoAmbiente Ambiente { get; private set; } = TipoAmbiente.Producao;

    private AporteInvestimento()
    {
        Valor = 0m;
    }

    /// <summary>
    /// Inicializa uma nova movimentação de investimento.
    /// </summary>
    public AporteInvestimento(
        Guid investimentoId,
        DateTime data,
        ValorMonetario valor,
        TipoMovimentacaoInvestimento tipo,
        Guid? contaId = null,
        string? observacao = null)
    {
        if (investimentoId == Guid.Empty)
            throw new ArgumentException("O identificador do investimento é obrigatório.", nameof(investimentoId));

        InvestimentoId = investimentoId;
        Data = NormalizadorData.ParaUtc(data);
        Valor = valor;
        Tipo = tipo;
        ContaId = contaId;
        Observacao = string.IsNullOrWhiteSpace(observacao) ? null : observacao.Trim();
    }

    /// <summary>
    /// Define o ambiente lógico da movimentação.
    /// </summary>
    public void DefinirAmbiente(TipoAmbiente ambiente)
    {
        Ambiente = ambiente;
    }

    internal AporteInvestimento ClonarParaAmbiente(
        TipoAmbiente ambiente,
        Guid novoId,
        Guid novoInvestimentoId,
        Guid? novaContaId)
    {
        var copia = new AporteInvestimento(novoInvestimentoId, Data, Valor, Tipo, novaContaId, Observacao)
        {
            Id = novoId
        };
        copia.DefinirAmbiente(ambiente);
        return copia;
    }
}
