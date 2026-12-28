using MinhasFinancas.Dominio.Entidades;

namespace MinhasFinancas.Aplicacao.Interfaces;

/// <summary>
/// Fornece o ambiente lógico ativo na requisição ou execução atual.
/// </summary>
public interface IContextoAmbiente
{
    /// <summary>
    /// Ambiente lógico em uso (Produção ou Homologação).
    /// </summary>
    TipoAmbiente AmbienteAtual { get; }
}
