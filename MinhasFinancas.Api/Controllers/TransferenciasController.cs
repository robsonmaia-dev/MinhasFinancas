using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using MinhasFinancas.Aplicacao.CasosDeUso.RealizarTransferencia;

namespace MinhasFinancas.Api.Controllers;

/// <summary>
/// Endpoints para transferências entre contas.
/// </summary>
[Authorize]
[ApiController]
[Route("api/[controller]")]
public class TransferenciasController(
    RealizarTransferencia realizarTransferencia,
    ListarTransferencias listarTransferencias,
    ExcluirTransferencia excluirTransferencia) : ControllerBase
{
    private readonly RealizarTransferencia _realizarTransferencia = realizarTransferencia;
    private readonly ListarTransferencias _listarTransferencias = listarTransferencias;
    private readonly ExcluirTransferencia _excluirTransferencia = excluirTransferencia;

    /// <summary>
    /// Lista todas as transferências realizadas.
    /// </summary>
    [HttpGet]
    public async Task<IActionResult> Listar(CancellationToken cancellationToken)
    {
        var lista = await _listarTransferencias.Executar(cancellationToken);
        return Ok(lista);
    }

    /// <summary>
    /// Realiza uma transferência de saldo entre duas contas.
    /// </summary>
    [HttpPost]
    public async Task<IActionResult> Realizar([FromBody] RealizarTransferenciaRequest request, CancellationToken cancellationToken)
    {
        var id = await _realizarTransferencia.Executar(request, cancellationToken);
        return Created($"/api/transferencias/{id}", new { id });
    }

    /// <summary>
    /// Estorna e exclui uma transferência entre contas.
    /// </summary>
    [HttpDelete("{id:guid}")]
    public async Task<IActionResult> Excluir(Guid id, CancellationToken cancellationToken)
    {
        await _excluirTransferencia.Executar(id, cancellationToken);
        return NoContent();
    }
}
