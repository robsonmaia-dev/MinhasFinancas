using MinhasFinancas.Dominio.ObjetosValor;

namespace MinhasFinancas.Dominio.Entidades;

/// <summary>
/// Representa uma categoria financeira com meta mensal opcional e controle de ativação.
/// </summary>
public class Categoria : IEntidadeComAmbiente
{
    /// <summary>
    /// Identificador único da categoria.
    /// </summary>
    public Guid Id { get; private set; } = Guid.NewGuid();

    /// <summary>
    /// Nome da categoria.
    /// </summary>
    public Texto Nome { get; private set; }

    /// <summary>
    /// Limite de gasto mensal planejado para a categoria, quando definido.
    /// </summary>
    public ValorMonetario? MetaMensal { get; private set; }

    /// <summary>
    /// Indica se a categoria está ativa para novos lançamentos, metas e projeções.
    /// </summary>
    public bool Ativa { get; private set; } = true;

    /// <summary>
    /// Ambiente lógico ao qual a categoria pertence.
    /// </summary>
    public TipoAmbiente Ambiente { get; private set; } = TipoAmbiente.Producao;

    private Categoria()
    {
        Nome = null!;
    }

    /// <summary>
    /// Inicializa uma nova instância de <see cref="Categoria"/>.
    /// </summary>
    public Categoria(Texto nome, ValorMonetario? metaMensal = null, bool ativa = true)
    {
        Nome = nome;
        MetaMensal = metaMensal;
        Ativa = ativa;
    }

    /// <summary>
    /// Atualiza o nome e a meta mensal da categoria.
    /// </summary>
    public void AtualizarDados(Texto nome, ValorMonetario? novaMeta)
    {
        Nome = nome;
        MetaMensal = novaMeta;
    }

    /// <summary>
    /// Atualiza o valor da meta mensal da categoria.
    /// </summary>
    public void AtualizarMeta(ValorMonetario novaMeta)
    {
        MetaMensal = novaMeta;
    }

    /// <summary>
    /// Desativa a categoria preservando o histórico de lançamentos existentes.
    /// </summary>
    public void Desativar()
    {
        Ativa = false;
    }

    /// <summary>
    /// Reativa uma categoria previamente desativada.
    /// </summary>
    public void Reativar()
    {
        Ativa = true;
    }

    /// <summary>
    /// Define o ambiente lógico da categoria.
    /// </summary>
    public void DefinirAmbiente(TipoAmbiente ambiente)
    {
        Ambiente = ambiente;
    }

    internal Categoria ClonarParaAmbiente(TipoAmbiente ambiente, Guid novoId)
    {
        var copia = new Categoria(Nome, MetaMensal, Ativa)
        {
            Id = novoId
        };
        copia.DefinirAmbiente(ambiente);
        return copia;
    }
}
