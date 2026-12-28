using Microsoft.AspNetCore.Mvc;
using MinhasFinancas.Aplicacao.CasosDeUso.RealizarTransferencia;

namespace MinhasFinancas.Api.Controllers;

/// <summary>
/// Endpoints para transferências entre contas.
/// </summary>
[ApiController]
[Route("api/[controller]")]
public class TransferenciasController(RealizarTransferencia realizarTransferencia) : ControllerBase
{
    private readonly RealizarTransferencia _realizarTransferencia = realizarTransferencia;

    /// <summary>
    /// Realiza uma transferência de saldo entre duas contas.
    /// </summary>
    [HttpPost]
    public async Task<IActionResult> Realizar([FromBody] RealizarTransferenciaRequest request, CancellationToken cancellationToken)
    {
        var id = await _realizarTransferencia.Executar(request, cancellationToken);
        return Created($"/api/transferencias/{id}", new { id });
    }
}
