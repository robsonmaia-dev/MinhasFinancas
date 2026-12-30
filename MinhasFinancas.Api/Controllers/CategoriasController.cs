using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using MinhasFinancas.Aplicacao.CasosDeUso.GerenciarCategorias;

namespace MinhasFinancas.Api.Controllers;

/// <summary>
/// Endpoints para gestão de categorias e metas mensais.
/// </summary>
[Authorize]
[ApiController]
[Route("api/[controller]")]
public class CategoriasController(
    CriarCategoria criarCategoria,
    EditarCategoria editarCategoria,
    ListarCategorias listarCategorias) : ControllerBase
{
    private readonly CriarCategoria _criarCategoria = criarCategoria;
    private readonly EditarCategoria _editarCategoria = editarCategoria;
    private readonly ListarCategorias _listarCategorias = listarCategorias;

    /// <summary>
    /// Lista todas as categorias cadastradas.
    /// </summary>
    [HttpGet]
    public async Task<IActionResult> Listar(CancellationToken cancellationToken)
    {
        var resultado = await _listarCategorias.Executar(cancellationToken);
        return Ok(resultado);
    }

    /// <summary>
    /// Cadastra uma nova categoria financeira.
    /// </summary>
    [HttpPost]
    public async Task<IActionResult> Criar([FromBody] CriarCategoriaRequest request, CancellationToken cancellationToken)
    {
        var categoria = await _criarCategoria.Executar(request, cancellationToken);
        return Created($"/api/categorias/{categoria.Id}", categoria);
    }

    /// <summary>
    /// Atualiza nome e meta mensal de uma categoria existente.
    /// </summary>
    [HttpPut("{id:guid}")]
    public async Task<IActionResult> Editar(
        Guid id,
        [FromBody] EditarCategoriaPayload body,
        CancellationToken cancellationToken)
    {
        var categoria = await _editarCategoria.Executar(
            new EditarCategoriaRequest(id, body.Nome, body.MetaMensal),
            cancellationToken);
        return Ok(categoria);
    }
}

/// <summary>
/// Corpo da requisição de edição de categoria.
/// </summary>
public record EditarCategoriaPayload(string Nome, decimal? MetaMensal = null);
