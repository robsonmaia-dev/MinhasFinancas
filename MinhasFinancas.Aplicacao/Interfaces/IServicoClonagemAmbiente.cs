namespace MinhasFinancas.Aplicacao.Interfaces;

/// <summary>
/// Resultado da sincronização de dados entre Produção e Homologação.
/// </summary>
public record ClonagemAmbienteResultado(
    int ContasClonadas,
    int CartoesClonados,
    int FaturasClonadas,
    int CategoriasClonadas,
    int TransacoesClonadas,
    int TransferenciasClonadas,
    int RecorrentesClonadas,
    int InvestimentosClonados,
    int DividasClonadas
);

/// <summary>
/// Define o serviço responsável por clonar os dados de Produção para Homologação.
/// </summary>
public interface IServicoClonagemAmbiente
{
    /// <summary>
    /// Substitui a base de Homologação por uma cópia íntegra dos dados de Produção.
    /// </summary>
    Task<ClonagemAmbienteResultado> ClonarProducaoParaHomologacaoAsync(CancellationToken cancellationToken = default);
}
