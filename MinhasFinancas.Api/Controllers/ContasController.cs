using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using MinhasFinancas.Aplicacao.CasosDeUso.GerenciarContas;

namespace MinhasFinancas.Api.Controllers;

/// <summary>
/// Endpoints para gestão de contas financeiras.
/// </summary>
[Authorize]
[ApiController]
[Route("api/[controller]")]
public class ContasController(
    CriarConta criarConta,
    EditarConta editarConta,
    AjustarSaldoConta ajustarSaldoConta,
    ListarContas listarContas) : ControllerBase
{
    private readonly CriarConta _criarConta = criarConta;
    private readonly EditarConta _editarConta = editarConta;
    private readonly AjustarSaldoConta _ajustarSaldoConta = ajustarSaldoConta;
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

    /// <summary>
    /// Atualiza nome e permissão de saldo negativo da conta informada.
    /// </summary>
    [HttpPut("{id:guid}")]
    public async Task<IActionResult> Editar(
        Guid id,
        [FromBody] EditarContaPayload body,
        CancellationToken cancellationToken)
    {
        var conta = await _editarConta.Executar(
            new EditarContaRequest(id, body.Nome, body.PermiteSaldoNegativo),
            cancellationToken);
        return Ok(conta);
    }

    /// <summary>
    /// Ajusta o saldo da conta registrando automaticamente uma transação de ajuste.
    /// </summary>
    [HttpPost("{id:guid}/ajustar-saldo")]
    public async Task<IActionResult> AjustarSaldo(
        Guid id,
        [FromBody] AjustarSaldoPayload body,
        CancellationToken cancellationToken)
    {
        var resultado = await _ajustarSaldoConta.Executar(
            new AjustarSaldoContaRequest(id, body.NovoSaldo, body.Descricao, body.Data),
            cancellationToken);
        return Ok(resultado);
    }
}

/// <summary>
/// Corpo da requisição de edição de conta.
/// </summary>
public record EditarContaPayload(string Nome, bool PermiteSaldoNegativo);

/// <summary>
/// Corpo da requisição de ajuste manual de saldo.
/// </summary>
public record AjustarSaldoPayload(decimal NovoSaldo, string Descricao, DateTime Data);
