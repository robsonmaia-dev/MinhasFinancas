using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using MinhasFinancas.Aplicacao.CasosDeUso.GerenciarAmbiente;
using MinhasFinancas.Aplicacao.Interfaces;
using MinhasFinancas.Dominio.Entidades;

namespace MinhasFinancas.Api.Controllers;

/// <summary>
/// Endpoints informativos e operacionais de alternância e cópia de ambiente.
/// </summary>
[Authorize]
[ApiController]
[Route("api/[controller]")]
public class AmbienteController(
    IContextoAmbiente contextoAmbiente,
    ClonarProducaoParaHomologacao clonarProducaoParaHomologacao) : ControllerBase
{
    private readonly IContextoAmbiente _contextoAmbiente = contextoAmbiente;
    private readonly ClonarProducaoParaHomologacao _clonarProducaoParaHomologacao = clonarProducaoParaHomologacao;

    /// <summary>
    /// Retorna o ambiente ativo (Producao ou Homologacao) conforme o cabeçalho X-Ambiente.
    /// </summary>
    [HttpGet]
    public IActionResult ObterAtual()
    {
        var atual = _contextoAmbiente.AmbienteAtual;
        return Ok(new
        {
            ambiente = atual.ToString(),
            emHomologacao = atual == TipoAmbiente.Homologacao
        });
    }

    /// <summary>
    /// Substitui a base de Homologação por uma cópia atualizada dos dados de Produção.
    /// </summary>
    [Authorize(Policy = "PodeHomologacao")]
    [HttpPost("clonar-homologacao")]
    public async Task<IActionResult> ClonarParaHomologacao(CancellationToken cancellationToken)
    {
        var resultado = await _clonarProducaoParaHomologacao.Executar(cancellationToken);
        return Ok(resultado);
    }
}
