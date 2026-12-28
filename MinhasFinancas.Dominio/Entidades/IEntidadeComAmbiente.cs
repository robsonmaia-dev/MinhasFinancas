namespace MinhasFinancas.Dominio.Entidades;

/// <summary>
/// Contrato para entidades isoladas por ambiente de execução.
/// </summary>
public interface IEntidadeComAmbiente
{
    /// <summary>
    /// Ambiente lógico ao qual o registro pertence.
    /// </summary>
    TipoAmbiente Ambiente { get; }

    /// <summary>
    /// Define o ambiente lógico do registro antes da persistência.
    /// </summary>
    void DefinirAmbiente(TipoAmbiente ambiente);
}
