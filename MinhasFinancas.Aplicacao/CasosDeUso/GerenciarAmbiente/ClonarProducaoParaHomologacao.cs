using MinhasFinancas.Aplicacao.Interfaces;

namespace MinhasFinancas.Aplicacao.CasosDeUso.GerenciarAmbiente;

/// <summary>
/// Caso de uso responsável por sincronizar uma cópia dos dados de Produção para Homologação.
/// </summary>
public class ClonarProducaoParaHomologacao(IServicoClonagemAmbiente servicoClonagemAmbiente)
{
    private readonly IServicoClonagemAmbiente _servicoClonagemAmbiente = servicoClonagemAmbiente;

    /// <summary>
    /// Executa a clonagem completa dos dados de Produção para Homologação.
    /// </summary>
    public async Task<ClonagemAmbienteResultado> Executar(CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        return await _servicoClonagemAmbiente
            .ClonarProducaoParaHomologacaoAsync(cancellationToken)
            .ConfigureAwait(false);
    }
}
