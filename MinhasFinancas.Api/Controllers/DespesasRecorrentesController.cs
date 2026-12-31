using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using MinhasFinancas.Aplicacao.CasosDeUso.GerenciarDespesasRecorrentes;
using MinhasFinancas.Dominio.Entidades;

namespace MinhasFinancas.Api.Controllers;

/// <summary>
/// Endpoints para cadastro, manutenção e geração mensal de despesas e receitas recorrentes.
/// </summary>
[Authorize]
[ApiController]
[Route("api/despesas-recorrentes")]
public class DespesasRecorrentesController(
    CriarDespesaRecorrente criarDespesaRecorrente,
    EditarDespesaRecorrente editarDespesaRecorrente,
    ListarDespesasRecorrentes listarDespesasRecorrentes,
    DesativarDespesaRecorrente desativarDespesaRecorrente,
    ReativarDespesaRecorrente reativarDespesaRecorrente,
    GerarDespesasDoMes gerarDespesasDoMes) : ControllerBase
{
    private readonly CriarDespesaRecorrente _criarDespesaRecorrente = criarDespesaRecorrente;
    private readonly EditarDespesaRecorrente _editarDespesaRecorrente = editarDespesaRecorrente;
    private readonly ListarDespesasRecorrentes _listarDespesasRecorrentes = listarDespesasRecorrentes;
    private readonly DesativarDespesaRecorrente _desativarDespesaRecorrente = desativarDespesaRecorrente;
    private readonly ReativarDespesaRecorrente _reativarDespesaRecorrente = reativarDespesaRecorrente;
    private readonly GerarDespesasDoMes _gerarDespesasDoMes = gerarDespesasDoMes;

    /// <summary>
    /// Lista todas as despesas e receitas recorrentes cadastradas.
    /// </summary>
    [HttpGet]
    public async Task<IActionResult> Listar(CancellationToken cancellationToken)
    {
        var lista = await _listarDespesasRecorrentes.Executar(cancellationToken);
        return Ok(lista);
    }

    /// <summary>
    /// Cadastra uma nova despesa ou receita recorrente.
    /// </summary>
    [HttpPost]
    public async Task<IActionResult> Criar([FromBody] CriarDespesaRecorrenteRequest request, CancellationToken cancellationToken)
    {
        var criada = await _criarDespesaRecorrente.Executar(request, cancellationToken);
        return Created($"/api/despesas-recorrentes/{criada.Id}", criada);
    }

    /// <summary>
    /// Atualiza os dados principais de uma recorrência.
    /// </summary>
    [HttpPut("{id:guid}")]
    public async Task<IActionResult> Editar(
        Guid id,
        [FromBody] EditarDespesaRecorrentePayload body,
        CancellationToken cancellationToken)
    {
        var atualizada = await _editarDespesaRecorrente.Executar(
            new EditarDespesaRecorrenteRequest(
                id,
                body.Descricao,
                body.ValorEstimado,
                body.DiaVencimento,
                body.CategoriaId,
                body.ContaPadraoId,
                body.Metodo,
                body.CartaoPadraoId,
                body.Tipo),
            cancellationToken);
        return Ok(atualizada);
    }

    /// <summary>
    /// Gera de forma idempotente todas as despesas e receitas recorrentes elegíveis para o mês e ano informados.
    /// </summary>
    [HttpPost("gerar-mes")]
    public async Task<IActionResult> GerarMes([FromBody] GerarDespesasDoMesRequest request, CancellationToken cancellationToken)
    {
        var resultado = await _gerarDespesasDoMes.Executar(request, cancellationToken);
        return Ok(resultado);
    }

    /// <summary>
    /// Desativa uma recorrência.
    /// </summary>
    [HttpPost("{id:guid}/desativar")]
    public async Task<IActionResult> Desativar(Guid id, CancellationToken cancellationToken)
    {
        await _desativarDespesaRecorrente.Executar(id, cancellationToken);
        return NoContent();
    }

    /// <summary>
    /// Reativa uma recorrência desativada.
    /// </summary>
    [HttpPost("{id:guid}/reativar")]
    public async Task<IActionResult> Reativar(Guid id, CancellationToken cancellationToken)
    {
        await _reativarDespesaRecorrente.Executar(id, cancellationToken);
        return NoContent();
    }
}

/// <summary>
/// Corpo da requisição de edição de recorrência.
/// </summary>
public record EditarDespesaRecorrentePayload(
    string Descricao,
    decimal ValorEstimado,
    int DiaVencimento,
    Guid? CategoriaId = null,
    Guid? ContaPadraoId = null,
    MetodoPagamento Metodo = MetodoPagamento.Debito,
    Guid? CartaoPadraoId = null,
    TipoTransacao? Tipo = null
);
