using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using MinhasFinancas.Aplicacao.CasosDeUso.GerenciarDividas;

namespace MinhasFinancas.Api.Controllers;

/// <summary>
/// Endpoints para controle de dívidas, financiamentos e amortizações.
/// </summary>
[Authorize]
[ApiController]
[Route("api/[controller]")]
public class DividasController(
    CriarDivida criarDivida,
    ListarDividas listarDividas,
    PagarParcelaDivida pagarParcelaDivida,
    AtualizarSaldoRealDivida atualizarSaldoRealDivida) : ControllerBase
{
    private readonly CriarDivida _criarDivida = criarDivida;
    private readonly ListarDividas _listarDividas = listarDividas;
    private readonly PagarParcelaDivida _pagarParcelaDivida = pagarParcelaDivida;
    private readonly AtualizarSaldoRealDivida _atualizarSaldoRealDivida = atualizarSaldoRealDivida;

    /// <summary>
    /// Lista todas as dívidas cadastradas com suas parcelas e métricas.
    /// </summary>
    [HttpGet]
    public async Task<IActionResult> Listar(CancellationToken cancellationToken)
    {
        var lista = await _listarDividas.Executar(cancellationToken);
        return Ok(lista);
    }

    /// <summary>
    /// Cadastra uma nova dívida ou financiamento gerando todas as parcelas.
    /// </summary>
    [HttpPost]
    public async Task<IActionResult> Criar([FromBody] CriarDividaRequest request, CancellationToken cancellationToken)
    {
        var criada = await _criarDivida.Executar(request, cancellationToken);
        return Created($"/api/dividas/{criada.Id}", criada);
    }

    /// <summary>
    /// Quita ou amortiza antecipadamente uma parcela específica registrando desconto ou acréscimo.
    /// </summary>
    [HttpPost("{id:guid}/parcelas/{numeroParcela:int}/pagar")]
    public async Task<IActionResult> PagarParcela(
        Guid id,
        int numeroParcela,
        [FromBody] PagarParcelaDividaPayload body,
        CancellationToken cancellationToken)
    {
        var resultado = await _pagarParcelaDivida.Executar(
            new PagarParcelaDividaRequest(
                id,
                numeroParcela,
                body.ValorPago,
                body.DataPagamento,
                body.Antecipada,
                body.ContaId,
                body.CategoriaId),
            cancellationToken);

        return Ok(resultado);
    }

    /// <summary>
    /// Atualiza o saldo devedor real à vista informado pelo credor.
    /// </summary>
    [HttpPatch("{id:guid}/saldo-real")]
    public async Task<IActionResult> AtualizarSaldoReal(
        Guid id,
        [FromBody] AtualizarSaldoRealDividaPayload body,
        CancellationToken cancellationToken)
    {
        await _atualizarSaldoRealDivida.Executar(
            new AtualizarSaldoRealDividaRequest(id, body.SaldoDevedorRealAtual),
            cancellationToken);
        return NoContent();
    }
}

/// <summary>
/// Corpo da requisição de pagamento ou amortização de parcela.
/// </summary>
public record PagarParcelaDividaPayload(
    decimal ValorPago,
    DateTime DataPagamento,
    bool Antecipada = false,
    Guid? ContaId = null,
    Guid? CategoriaId = null
);

/// <summary>
/// Corpo da requisição de atualização do saldo devedor real da dívida.
/// </summary>
public record AtualizarSaldoRealDividaPayload(decimal? SaldoDevedorRealAtual);
