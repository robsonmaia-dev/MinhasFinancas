using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using MinhasFinancas.Aplicacao.CasosDeUso.Relatorios;

namespace MinhasFinancas.Api.Controllers;

/// <summary>
/// Endpoints de relatórios consolidados para gráficos e análises financeiras.
/// </summary>
[Authorize]
[ApiController]
[Route("api/[controller]")]
public class RelatoriosController(
    ObterRelatorioAnual obterRelatorioAnual,
    ObterRelatorioDividas obterRelatorioDividas) : ControllerBase
{
    private readonly ObterRelatorioAnual _obterRelatorioAnual = obterRelatorioAnual;
    private readonly ObterRelatorioDividas _obterRelatorioDividas = obterRelatorioDividas;

    /// <summary>
    /// Obtém o relatório anual de receitas, despesas e matriz mensal por categoria.
    /// </summary>
    [HttpGet("anual/{ano:int}")]
    public async Task<IActionResult> Anual(int ano, CancellationToken cancellationToken)
    {
        var resultado = await _obterRelatorioAnual.Executar(ano, null, cancellationToken);
        return Ok(resultado);
    }

    /// <summary>
    /// Obtém o relatório consolidado de dívidas, economia em descontos e projeção de 12 meses.
    /// </summary>
    [HttpGet("dividas")]
    public async Task<IActionResult> Dividas(CancellationToken cancellationToken)
    {
        var resultado = await _obterRelatorioDividas.Executar(null, cancellationToken);
        return Ok(resultado);
    }
}
