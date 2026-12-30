using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using MinhasFinancas.Aplicacao.CasosDeUso.ObterResumoMensal;

namespace MinhasFinancas.Api.Controllers;

/// <summary>
/// Endpoints de consolidação do dashboard financeiro.
/// </summary>
[Authorize]
[ApiController]
[Route("api/[controller]")]
public class DashboardController(ObterResumoMensal obterResumoMensal) : ControllerBase
{
    private readonly ObterResumoMensal _obterResumoMensal = obterResumoMensal;

    /// <summary>
    /// Obtém o resumo mensal consolidado para o ano e mês informados.
    /// </summary>
    [HttpGet("{ano}/{mes}")]
    public async Task<IActionResult> ObterResumo(int ano, int mes, CancellationToken cancellationToken)
    {
        var request = new ObterResumoMensalRequest(mes, ano);
        var response = await _obterResumoMensal.Executar(request, cancellationToken);
        return Ok(response);
    }
}
