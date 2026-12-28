using Microsoft.AspNetCore.Mvc;
using MinhasFinancas.Aplicacao.CasosDeUso.GerenciarCartoes;
using MinhasFinancas.Aplicacao.CasosDeUso.ListarFaturasCartao;
using MinhasFinancas.Aplicacao.CasosDeUso.PagarFaturaCartao;
using MinhasFinancas.Aplicacao.CasosDeUso.RegistrarGastoNoCartao;

namespace MinhasFinancas.Api.Controllers;

/// <summary>
/// Endpoints para gestão de cartões de crédito, faturas e lançamentos.
/// </summary>
[ApiController]
[Route("api/[controller]")]
public class CartoesController(
    CriarCartao criarCartao,
    AlterarLimiteCartao alterarLimiteCartao,
    ListarCartoes listarCartoes,
    RegistrarGastoNoCartao registrarGastoNoCartao,
    ListarFaturasCartao listarFaturasCartao,
    PagarFaturaCartao pagarFaturaCartao) : ControllerBase
{
    private readonly CriarCartao _criarCartao = criarCartao;
    private readonly AlterarLimiteCartao _alterarLimiteCartao = alterarLimiteCartao;
    private readonly ListarCartoes _listarCartoes = listarCartoes;
    private readonly RegistrarGastoNoCartao _registrarGastoNoCartao = registrarGastoNoCartao;
    private readonly ListarFaturasCartao _listarFaturasCartao = listarFaturasCartao;
    private readonly PagarFaturaCartao _pagarFaturaCartao = pagarFaturaCartao;

    /// <summary>
    /// Lista todos os cartões cadastrados com limite disponível atualizado.
    /// </summary>
    [HttpGet]
    public async Task<IActionResult> Listar(CancellationToken cancellationToken)
    {
        var resultado = await _listarCartoes.Executar(cancellationToken);
        return Ok(resultado);
    }

    /// <summary>
    /// Cadastra um novo cartão de crédito.
    /// </summary>
    [HttpPost]
    public async Task<IActionResult> Criar([FromBody] CriarCartaoRequest request, CancellationToken cancellationToken)
    {
        var cartao = await _criarCartao.Executar(request, cancellationToken);
        return Created($"/api/cartoes/{cartao.Id}", cartao);
    }

    /// <summary>
    /// Altera o limite de crédito vigente de um cartão.
    /// </summary>
    [HttpPatch("{cartaoId:guid}/limite")]
    public async Task<IActionResult> AlterarLimite(
        Guid cartaoId,
        [FromBody] AlterarLimitePayload body,
        CancellationToken cancellationToken)
    {
        await _alterarLimiteCartao.Executar(new AlterarLimiteCartaoRequest(cartaoId, body.NovoLimite), cancellationToken);
        return NoContent();
    }

    /// <summary>
    /// Lista as faturas de um cartão filtrando opcionalmente por ano e mês.
    /// </summary>
    [HttpGet("{cartaoId:guid}/faturas")]
    public async Task<IActionResult> ListarFaturas(
        Guid cartaoId,
        [FromQuery] int? ano,
        [FromQuery] int? mes,
        CancellationToken cancellationToken)
    {
        var resultado = await _listarFaturasCartao.Executar(new ListarFaturasCartaoRequest(cartaoId, ano, mes), cancellationToken);
        return Ok(resultado);
    }

    /// <summary>
    /// Registra uma compra à vista ou parcelada no cartão de crédito.
    /// </summary>
    [HttpPost("gastos")]
    public async Task<IActionResult> RegistrarGasto([FromBody] RegistrarGastoNoCartaoRequest request, CancellationToken cancellationToken)
    {
        var resultado = await _registrarGastoNoCartao.Executar(request, cancellationToken);
        return Ok(resultado);
    }

    /// <summary>
    /// Paga integralmente uma fatura debitando a conta informada.
    /// </summary>
    [HttpPost("faturas/{faturaId:guid}/pagar")]
    public async Task<IActionResult> PagarFatura(
        Guid faturaId,
        [FromBody] PagarFaturaPayload body,
        CancellationToken cancellationToken)
    {
        await _pagarFaturaCartao.Executar(new PagarFaturaCartaoRequest(faturaId, body.ContaId, body.DataPagamento), cancellationToken);
        return NoContent();
    }
}

/// <summary>
/// Corpo da requisição de alteração de limite do cartão.
/// </summary>
public record AlterarLimitePayload(decimal NovoLimite);

/// <summary>
/// Corpo da requisição de pagamento de fatura.
/// </summary>
public record PagarFaturaPayload(Guid ContaId, DateTime? DataPagamento = null);
