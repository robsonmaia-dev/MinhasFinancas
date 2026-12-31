using MinhasFinancas.Dominio.ObjetosValor;
using MinhasFinancas.Dominio.Servicos;

namespace MinhasFinancas.Dominio.Entidades;

/// <summary>
/// Representa uma reserva financeira ou investimento com controle de capital aportado, rendimento, objetivo e meta.
/// </summary>
public class Investimento : IEntidadeComAmbiente
{
    /// <summary>
    /// Identificador único do investimento.
    /// </summary>
    public Guid Id { get; private set; } = Guid.NewGuid();

    /// <summary>
    /// Nome identificador do investimento ou cofrinho.
    /// </summary>
    public Texto Nome { get; private set; }

    /// <summary>
    /// Descrição opcional do objetivo do cofrinho.
    /// </summary>
    public string? Descricao { get; private set; }

    /// <summary>
    /// Valor inicial depositado na abertura do investimento.
    /// </summary>
    public ValorMonetario ValorInicial { get; private set; }

    /// <summary>
    /// Soma de todos os aportes adicionados após a criação.
    /// </summary>
    public ValorMonetario TotalAportado { get; private set; } = 0m;

    /// <summary>
    /// Soma de todos os valores resgatados.
    /// </summary>
    public ValorMonetario TotalResgatado { get; private set; } = 0m;

    /// <summary>
    /// Saldo atual atualizado do investimento.
    /// </summary>
    public ValorMonetario Saldo { get; private set; }

    /// <summary>
    /// Meta financeira desejada para o investimento.
    /// </summary>
    public ValorMonetario? Meta { get; private set; }

    /// <summary>
    /// Data alvo opcional para atingir a meta em UTC.
    /// </summary>
    public DateTime? DataMeta { get; private set; }

    /// <summary>
    /// Ambiente lógico ao qual o investimento pertence.
    /// </summary>
    public TipoAmbiente Ambiente { get; private set; } = TipoAmbiente.Producao;

    /// <summary>
    /// Capital líquido investido (valor inicial + aportes - resgates).
    /// </summary>
    public decimal ValorInvestidoLiquido => ValorInicial.Valor + TotalAportado.Valor - TotalResgatado.Valor;

    /// <summary>
    /// Rendimento acumulado obtido pela diferença entre o saldo atual e o capital investido líquido.
    /// </summary>
    public decimal RendimentoAcumulado => Saldo.Valor - ValorInvestidoLiquido;

    private Investimento()
    {
        Nome = null!;
        ValorInicial = 0m;
        Saldo = 0m;
    }

    /// <summary>
    /// Inicializa uma nova instância de <see cref="Investimento"/>.
    /// </summary>
    public Investimento(
        Texto nome,
        ValorMonetario saldoInicial,
        ValorMonetario? meta = null,
        DateTime? dataMeta = null,
        string? descricao = null)
    {
        Nome = nome;
        ValorInicial = saldoInicial;
        Saldo = saldoInicial;
        Meta = meta;
        DataMeta = dataMeta.HasValue ? NormalizadorData.ParaUtc(dataMeta.Value) : null;
        Descricao = NormalizarDescricao(descricao);
    }

    /// <summary>
    /// Atualiza os dados descritivos e a meta do investimento.
    /// </summary>
    public void AtualizarDados(Texto nome, string? descricao, ValorMonetario? meta, DateTime? dataMeta)
    {
        Nome = nome;
        Descricao = NormalizarDescricao(descricao);
        Meta = meta;
        DataMeta = dataMeta.HasValue ? NormalizadorData.ParaUtc(dataMeta.Value) : null;
    }

    /// <summary>
    /// Soma rendimento ao saldo atual sem alterar o total aportado.
    /// </summary>
    public void RegistrarRendimento(ValorMonetario valorRendimento)
    {
        Saldo = Saldo + valorRendimento;
    }

    /// <summary>
    /// Atualiza o saldo atual diretamente com base no extrato da instituição.
    /// </summary>
    public void AtualizarSaldoAtual(ValorMonetario novoSaldo)
    {
        Saldo = novoSaldo;
    }

    /// <summary>
    /// Adiciona um novo aporte ao saldo e ao total aportado.
    /// </summary>
    public void AdicionarAporte(ValorMonetario valor)
    {
        Saldo = Saldo + valor;
        TotalAportado = TotalAportado + valor;
    }

    /// <summary>
    /// Resgata um valor do saldo disponível registrando a saída de capital.
    /// </summary>
    public void RetirarValor(ValorMonetario valor)
    {
        if (valor > Saldo)
            throw new InvalidOperationException("Saldo insuficiente no investimento");

        Saldo = Saldo - valor;
        TotalResgatado = TotalResgatado + valor;
    }

    /// <summary>
    /// Calcula o aporte mensal sugerido para atingir a meta até a data alvo.
    /// </summary>
    public decimal? CalcularAporteMensalSugerido(DateTime dataReferencia)
    {
        if (Meta is null || DataMeta is null)
            return null;

        decimal faltante = Meta.Valor - Saldo.Valor;
        if (faltante <= 0m)
            return 0m;

        var refUtc = NormalizadorData.ParaUtc(dataReferencia);
        int meses = ((DataMeta.Value.Year - refUtc.Year) * 12) + (DataMeta.Value.Month - refUtc.Month);
        if (meses <= 0)
            return faltante;

        return Math.Round(faltante / meses, 2, MidpointRounding.AwayFromZero);
    }

    /// <summary>
    /// Define o ambiente lógico do investimento.
    /// </summary>
    public void DefinirAmbiente(TipoAmbiente ambiente)
    {
        Ambiente = ambiente;
    }

    internal Investimento ClonarParaAmbiente(TipoAmbiente ambiente, Guid novoId)
    {
        var copia = new Investimento(Nome, ValorInicial, Meta, DataMeta, Descricao)
        {
            Id = novoId,
            TotalAportado = TotalAportado,
            TotalResgatado = TotalResgatado,
            Saldo = Saldo
        };
        copia.DefinirAmbiente(ambiente);
        return copia;
    }

    private static string? NormalizarDescricao(string? descricao)
    {
        if (string.IsNullOrWhiteSpace(descricao))
            return null;
        var limpo = descricao.Trim();
        return limpo.Length > 300 ? limpo[..300] : limpo;
    }
}
