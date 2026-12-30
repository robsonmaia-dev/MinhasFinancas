using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using MinhasFinancas.Aplicacao.CasosDeUso.GerenciarInvestimentos;

namespace MinhasFinancas.Api.Controllers;

/// <summary>
/// Endpoints para reservas financeiras, aportes, resgates e rendimentos.
/// </summary>
[Authorize]
[ApiController]
[Route("api/[controller]")]
public class InvestimentosController(
    CriarInvestimento criarInvestimento,
    ListarInvestimentos listarInvestimentos,
    RegistrarAporteInvestimento registrarAporte,
    ResgatarInvestimento resgatarInvestimento,
    AtualizarSaldoInvestimento atualizarSaldo) : ControllerBase
{
    private readonly CriarInvestimento _criarInvestimento = criarInvestimento;
    private readonly ListarInvestimentos _listarInvestimentos = listarInvestimentos;
    private readonly RegistrarAporteInvestimento _registrarAporte = registrarAporte;
    private readonly ResgatarInvestimento _resgatarInvestimento = resgatarInvestimento;
    private readonly AtualizarSaldoInvestimento _atualizarSaldo = atualizarSaldo;

    /// <summary>
    /// Lista todos os investimentos com saldo, rendimento acumulado e movimentações.
    /// </summary>
    [HttpGet]
    public async Task<IActionResult> Listar(CancellationToken cancellationToken)
    {
        var lista = await _listarInvestimentos.Executar(cancellationToken);
        return Ok(lista);
    }

    /// <summary>
    /// Cadastra uma nova reserva financeira ou investimento.
    /// </summary>
    [HttpPost]
    public async Task<IActionResult> Criar([FromBody] CriarInvestimentoRequest request, CancellationToken cancellationToken)
    {
        var criado = await _criarInvestimento.Executar(request, cancellationToken);
        return Created($"/api/investimentos/{criado.Id}", criado);
    }

    /// <summary>
    /// Registra um novo aporte no investimento informado.
    /// </summary>
    [HttpPost("{id:guid}/aportes")]
    public async Task<IActionResult> Aportar(
        Guid id,
        [FromBody] MovimentacaoInvestimentoPayload body,
        CancellationToken cancellationToken)
    {
        await _registrarAporte.Executar(
            new RegistrarAporteInvestimentoRequest(id, body.Valor, body.Data, body.ContaId, body.Observacao),
            cancellationToken);
        return NoContent();
    }

    /// <summary>
    /// Registra um resgate do investimento informado.
    /// </summary>
    [HttpPost("{id:guid}/resgates")]
    public async Task<IActionResult> Resgatar(
        Guid id,
        [FromBody] MovimentacaoInvestimentoPayload body,
        CancellationToken cancellationToken)
    {
        await _resgatarInvestimento.Executar(
            new ResgatarInvestimentoRequest(id, body.Valor, body.Data, body.ContaId, body.Observacao),
            cancellationToken);
        return NoContent();
    }

    /// <summary>
    /// Atualiza o saldo atual do investimento com rendimentos sem alterar contas bancárias.
    /// </summary>
    [HttpPatch("{id:guid}/saldo")]
    public async Task<IActionResult> AtualizarSaldo(
        Guid id,
        [FromBody] AtualizarSaldoInvestimentoPayload body,
        CancellationToken cancellationToken)
    {
        await _atualizarSaldo.Executar(
            new AtualizarSaldoInvestimentoRequest(id, body.NovoSaldoAtual, body.Data, body.Observacao),
            cancellationToken);
        return NoContent();
    }
}

/// <summary>
/// Corpo de requisição para aporte ou resgate em investimento.
/// </summary>
public record MovimentacaoInvestimentoPayload(decimal Valor, DateTime Data, Guid? ContaId = null, string? Observacao = null);

/// <summary>
/// Corpo de requisição para atualização direta do saldo do investimento.
/// </summary>
public record AtualizarSaldoInvestimentoPayload(decimal NovoSaldoAtual, DateTime Data, string? Observacao = null);
