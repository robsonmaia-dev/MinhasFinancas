using Microsoft.AspNetCore.Mvc;
using MinhasFinancas.Aplicacao.CasosDeUso.GerenciarCategorias;

namespace MinhasFinancas.Api.Controllers;

/// <summary>
/// Endpoints para gestão de categorias e metas mensais.
/// </summary>
[ApiController]
[Route("api/[controller]")]
public class CategoriasController(CriarCategoria criarCategoria, ListarCategorias listarCategorias) : ControllerBase
{
    private readonly CriarCategoria _criarCategoria = criarCategoria;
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
}
