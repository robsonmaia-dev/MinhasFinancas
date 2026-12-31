using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using MinhasFinancas.Aplicacao.CasosDeUso.GerenciarCartoes;
using MinhasFinancas.Aplicacao.CasosDeUso.GerenciarFaturas;
using MinhasFinancas.Aplicacao.CasosDeUso.ListarFaturasCartao;
using MinhasFinancas.Aplicacao.CasosDeUso.PagarFaturaCartao;
using MinhasFinancas.Aplicacao.CasosDeUso.RegistrarGastoNoCartao;

namespace MinhasFinancas.Api.Controllers;

/// <summary>
/// Endpoints para gestão de cartões de crédito, faturas e lançamentos.
/// </summary>
[Authorize]
[ApiController]
[Route("api/[controller]")]
public class CartoesController(
    CriarCartao criarCartao,
    EditarCartao editarCartao,
    AlterarLimiteCartao alterarLimiteCartao,
    ListarCartoes listarCartoes,
    RegistrarGastoNoCartao registrarGastoNoCartao,
    ListarFaturasCartao listarFaturasCartao,
    FecharFaturaCartao fecharFaturaCartao,
    PagarFaturaCartao pagarFaturaCartao,
    EstornarPagamentoFaturaCartao estornarPagamentoFaturaCartao) : ControllerBase
{
    private readonly CriarCartao _criarCartao = criarCartao;
    private readonly EditarCartao _editarCartao = editarCartao;
    private readonly AlterarLimiteCartao _alterarLimiteCartao = alterarLimiteCartao;
    private readonly ListarCartoes _listarCartoes = listarCartoes;
    private readonly RegistrarGastoNoCartao _registrarGastoNoCartao = registrarGastoNoCartao;
    private readonly ListarFaturasCartao _listarFaturasCartao = listarFaturasCartao;
    private readonly FecharFaturaCartao _fecharFaturaCartao = fecharFaturaCartao;
    private readonly PagarFaturaCartao _pagarFaturaCartao = pagarFaturaCartao;
    private readonly EstornarPagamentoFaturaCartao _estornarPagamentoFaturaCartao = estornarPagamentoFaturaCartao;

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
    /// Atualiza dados cadastrais e ciclo de fechamento/vencimento do cartão.
    /// </summary>
    [HttpPut("{cartaoId:guid}")]
    public async Task<IActionResult> Editar(
        Guid cartaoId,
        [FromBody] EditarCartaoPayload body,
        CancellationToken cancellationToken)
    {
        await _editarCartao.Executar(
            new EditarCartaoRequest(
                cartaoId,
                body.Nome,
                body.DiaFechamento,
                body.DiaVencimento,
                body.ContaPagamentoPadraoId),
            cancellationToken);
        return NoContent();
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
    /// Lista as faturas de um cartão filtrando opcionalmente por ano, mês e projeção futura.
    /// </summary>
    [HttpGet("{cartaoId:guid}/faturas")]
    public async Task<IActionResult> ListarFaturas(
        Guid cartaoId,
        [FromQuery] int? ano,
        [FromQuery] int? mes,
        [FromQuery] bool incluirFuturasVazias = false,
        [FromQuery] int mesesFuturos = 12,
        CancellationToken cancellationToken = default)
    {
        var resultado = await _listarFaturasCartao.Executar(
            new ListarFaturasCartaoRequest(cartaoId, ano, mes, incluirFuturasVazias, mesesFuturos),
            cancellationToken);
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
    /// Fecha manualmente uma fatura aberta.
    /// </summary>
    [HttpPost("faturas/{faturaId:guid}/fechar")]
    public async Task<IActionResult> FecharFatura(Guid faturaId, CancellationToken cancellationToken)
    {
        await _fecharFaturaCartao.Executar(faturaId, cancellationToken);
        return NoContent();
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

    /// <summary>
    /// Estorna o pagamento de uma fatura devolvendo o saldo para a conta pagadora.
    /// </summary>
    [HttpPost("faturas/{faturaId:guid}/estornar-pagamento")]
    public async Task<IActionResult> EstornarPagamentoFatura(Guid faturaId, CancellationToken cancellationToken)
    {
        await _estornarPagamentoFaturaCartao.Executar(faturaId, cancellationToken);
        return NoContent();
    }
}

/// <summary>
/// Corpo da requisição de edição de cartão.
/// </summary>
public record EditarCartaoPayload(string Nome, int DiaFechamento, int DiaVencimento, Guid? ContaPagamentoPadraoId = null);

/// <summary>
/// Corpo da requisição de alteração de limite do cartão.
/// </summary>
public record AlterarLimitePayload(decimal NovoLimite);

/// <summary>
/// Corpo da requisição de pagamento de fatura.
/// </summary>
public record PagarFaturaPayload(Guid ContaId, DateTime? DataPagamento = null);
