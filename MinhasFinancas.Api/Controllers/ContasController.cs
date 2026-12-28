using Microsoft.AspNetCore.Mvc;
using MinhasFinancas.Aplicacao.CasosDeUso.GerenciarContas;

namespace MinhasFinancas.Api.Controllers;

/// <summary>
/// Endpoints para gestão de contas financeiras.
/// </summary>
[ApiController]
[Route("api/[controller]")]
public class ContasController(CriarConta criarConta, ListarContas listarContas) : ControllerBase
{
    private readonly CriarConta _criarConta = criarConta;
    private readonly ListarContas _listarContas = listarContas;

    /// <summary>
    /// Lista todas as contas cadastradas.
    /// </summary>
    [HttpGet]
    public async Task<IActionResult> Listar(CancellationToken cancellationToken)
    {
        var resultado = await _listarContas.Executar(cancellationToken);
        return Ok(resultado);
    }

    /// <summary>
    /// Cadastra uma nova conta financeira.
    /// </summary>
    [HttpPost]
    public async Task<IActionResult> Criar([FromBody] CriarContaRequest request, CancellationToken cancellationToken)
    {
        var conta = await _criarConta.Executar(request, cancellationToken);
        return Created($"/api/contas/{conta.Id}", conta);
    }
}
