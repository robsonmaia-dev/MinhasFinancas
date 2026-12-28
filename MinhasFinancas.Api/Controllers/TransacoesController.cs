using Microsoft.AspNetCore.Mvc;
using MinhasFinancas.Aplicacao.CasosDeUso.ConfirmarEfetivacaoTransacao;
using MinhasFinancas.Aplicacao.CasosDeUso.ListarTransacoesDoMes;
using MinhasFinancas.Aplicacao.CasosDeUso.RegistrarDespesaNoDebito;
using MinhasFinancas.Aplicacao.CasosDeUso.RegistrarReceita;

namespace MinhasFinancas.Api.Controllers;

/// <summary>
/// Endpoints para registro, efetivação e consulta de transações em conta.
/// </summary>
[ApiController]
[Route("api/[controller]")]
public class TransacoesController(
    ListarTransacoesDoMes listarTransacoesDoMes,
    RegistrarDespesaNoDebito registrarDespesaNoDebito,
    RegistrarReceita registrarReceita,
    ConfirmarEfetivacaoTransacao confirmarEfetivacaoTransacao) : ControllerBase
{
    private readonly ListarTransacoesDoMes _listarTransacoesDoMes = listarTransacoesDoMes;
    private readonly RegistrarDespesaNoDebito _registrarDespesaNoDebito = registrarDespesaNoDebito;
    private readonly RegistrarReceita _registrarReceita = registrarReceita;
    private readonly ConfirmarEfetivacaoTransacao _confirmarEfetivacaoTransacao = confirmarEfetivacaoTransacao;

    /// <summary>
    /// Lista as transações do mês separadas entre pagas e pendentes.
    /// </summary>
    [HttpGet("{ano:int}/{mes:int}")]
    public async Task<IActionResult> ListarPorMes(int ano, int mes, CancellationToken cancellationToken)
    {
        var resultado = await _listarTransacoesDoMes.Executar(new ListarTransacoesDoMesRequest(mes, ano), cancellationToken);
        return Ok(resultado);
    }

    /// <summary>
    /// Registra ou agenda uma despesa em conta.
    /// </summary>
    [HttpPost("despesas")]
    public async Task<IActionResult> RegistrarDespesa([FromBody] RegistrarDespesaNoDebitoRequest request, CancellationToken cancellationToken)
    {
        var id = await _registrarDespesaNoDebito.Executar(request, cancellationToken);
        return Created($"/api/transacoes/{id}", new { id });
    }

    /// <summary>
    /// Registra ou agenda uma receita em conta.
    /// </summary>
    [HttpPost("receitas")]
    public async Task<IActionResult> RegistrarReceita([FromBody] RegistrarReceitaRequest request, CancellationToken cancellationToken)
    {
        var id = await _registrarReceita.Executar(request, cancellationToken);
        return Created($"/api/transacoes/{id}", new { id });
    }

    /// <summary>
    /// Confirma o pagamento ou recebimento de uma transação pendente em conta.
    /// </summary>
    [HttpPost("{id:guid}/confirmar")]
    public async Task<IActionResult> Confirmar(
        Guid id,
        [FromBody] ConfirmarEfetivacaoPayload? body,
        CancellationToken cancellationToken)
    {
        await _confirmarEfetivacaoTransacao.Executar(new ConfirmarEfetivacaoTransacaoRequest(id, body?.DataEfetivacao), cancellationToken);
        return NoContent();
    }
}

/// <summary>
/// Corpo opcional para informar a data de efetivação da transação.
/// </summary>
public record ConfirmarEfetivacaoPayload(DateTime? DataEfetivacao = null);
