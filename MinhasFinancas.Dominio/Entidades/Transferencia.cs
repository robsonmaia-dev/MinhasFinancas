using MinhasFinancas.Dominio.ObjetosValor;
using MinhasFinancas.Dominio.Servicos;

namespace MinhasFinancas.Dominio.Entidades;

/// <summary>
/// Representa uma movimentação de saldo entre duas contas.
/// </summary>
public class Transferencia : IEntidadeComAmbiente
{
    /// <summary>
    /// Identificador único da transferência.
    /// </summary>
    public Guid Id { get; private set; } = Guid.NewGuid();

    /// <summary>
    /// Descrição da transferência.
    /// </summary>
    public Texto Descricao { get; private set; }

    /// <summary>
    /// Valor transferido.
    /// </summary>
    public ValorMonetario Valor { get; private set; }

    /// <summary>
    /// Data da transferência em UTC.
    /// </summary>
    public DateTime Data { get; private set; }

    /// <summary>
    /// Identificador da conta de origem.
    /// </summary>
    public Guid ContaOrigemId { get; private set; }

    /// <summary>
    /// Identificador da conta de destino.
    /// </summary>
    public Guid ContaDestinoId { get; private set; }

    /// <summary>
    /// Ambiente lógico ao qual a transferência pertence.
    /// </summary>
    public TipoAmbiente Ambiente { get; private set; } = TipoAmbiente.Producao;

    private Transferencia()
    {
        Descricao = null!;
        Valor = 0m;
    }

    /// <summary>
    /// Inicializa uma nova instância de <see cref="Transferencia"/>.
    /// </summary>
    public Transferencia(Texto descricao, ValorMonetario valor, DateTime data, Guid origemId, Guid destinoId)
    {
        if (origemId == destinoId)
            throw new ArgumentException("A conta de origem não pode ser igual à de destino.");

        Descricao = descricao;
        Valor = valor;
        Data = NormalizadorData.ParaUtc(data);
        ContaOrigemId = origemId;
        ContaDestinoId = destinoId;
    }

    /// <summary>
    /// Define o ambiente lógico da transferência.
    /// </summary>
    public void DefinirAmbiente(TipoAmbiente ambiente)
    {
        Ambiente = ambiente;
    }

    internal Transferencia ClonarParaAmbiente(TipoAmbiente ambiente, Guid novoId, Guid novaOrigemId, Guid novoDestinoId)
    {
        var copia = new Transferencia(Descricao, Valor, Data, novaOrigemId, novoDestinoId)
        {
            Id = novoId
        };
        copia.DefinirAmbiente(ambiente);
        return copia;
    }
}
