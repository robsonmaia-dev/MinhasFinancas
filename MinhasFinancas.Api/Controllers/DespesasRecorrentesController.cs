using Microsoft.AspNetCore.Mvc;
using MinhasFinancas.Aplicacao.CasosDeUso.GerenciarDespesasRecorrentes;

namespace MinhasFinancas.Api.Controllers;

/// <summary>
/// Endpoints para cadastro e geração mensal de despesas recorrentes.
/// </summary>
[ApiController]
[Route("api/despesas-recorrentes")]
public class DespesasRecorrentesController(
    CriarDespesaRecorrente criarDespesaRecorrente,
    ListarDespesasRecorrentes listarDespesasRecorrentes,
    DesativarDespesaRecorrente desativarDespesaRecorrente,
    GerarDespesasDoMes gerarDespesasDoMes) : ControllerBase
{
    private readonly CriarDespesaRecorrente _criarDespesaRecorrente = criarDespesaRecorrente;
    private readonly ListarDespesasRecorrentes _listarDespesasRecorrentes = listarDespesasRecorrentes;
    private readonly DesativarDespesaRecorrente _desativarDespesaRecorrente = desativarDespesaRecorrente;
    private readonly GerarDespesasDoMes _gerarDespesasDoMes = gerarDespesasDoMes;

    /// <summary>
    /// Lista todas as despesas recorrentes cadastradas.
    /// </summary>
    [HttpGet]
    public async Task<IActionResult> Listar(CancellationToken cancellationToken)
    {
        var lista = await _listarDespesasRecorrentes.Executar(cancellationToken);
        return Ok(lista);
    }

    /// <summary>
    /// Cadastra uma nova despesa recorrente.
    /// </summary>
    [HttpPost]
    public async Task<IActionResult> Criar([FromBody] CriarDespesaRecorrenteRequest request, CancellationToken cancellationToken)
    {
        var criada = await _criarDespesaRecorrente.Executar(request, cancellationToken);
        return Created($"/api/despesas-recorrentes/{criada.Id}", criada);
    }

    /// <summary>
    /// Gera de forma idempotente todas as despesas recorrentes elegíveis para o mês e ano informados.
    /// </summary>
    [HttpPost("gerar-mes")]
    public async Task<IActionResult> GerarMes([FromBody] GerarDespesasDoMesRequest request, CancellationToken cancellationToken)
    {
        var resultado = await _gerarDespesasDoMes.Executar(request, cancellationToken);
        return Ok(resultado);
    }

    /// <summary>
    /// Desativa uma despesa recorrente.
    /// </summary>
    [HttpPost("{id:guid}/desativar")]
    public async Task<IActionResult> Desativar(Guid id, CancellationToken cancellationToken)
    {
        await _desativarDespesaRecorrente.Executar(id, cancellationToken);
        return NoContent();
    }
}
