using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using MinhasFinancas.Aplicacao.CasosDeUso.GerenciarInvestimentos;

namespace MinhasFinancas.Api.Controllers;

/// <summary>
/// Endpoints para reservas financeiras, aportes, resgates, rendimentos e exclusão segura.
/// </summary>
[Authorize]
[ApiController]
[Route("api/[controller]")]
public class InvestimentosController(
    CriarInvestimento criarInvestimento,
    EditarInvestimento editarInvestimento,
    ExcluirInvestimento excluirInvestimento,
    ListarInvestimentos listarInvestimentos,
    RegistrarAporteInvestimento registrarAporte,
    ResgatarInvestimento resgatarInvestimento,
    AtualizarSaldoInvestimento atualizarSaldo) : ControllerBase
{
    private readonly CriarInvestimento _criarInvestimento = criarInvestimento;
    private readonly EditarInvestimento _editarInvestimento = editarInvestimento;
    private readonly ExcluirInvestimento _excluirInvestimento = excluirInvestimento;
    private readonly ListarInvestimentos _listarInvestimentos = listarInvestimentos;
    private readonly RegistrarAporteInvestimento _registrarAporte = registrarAporte;
    private readonly ResgatarInvestimento _resgatarInvestimento = resgatarInvestimento;
    private readonly AtualizarSaldoInvestimento _atualizarSaldo = atualizarSaldo;

    /// <summary>
    /// Lista todos os investimentos com saldo, descrição, rendimento acumulado e movimentações.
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
    /// Edita nome, descrição/objetivo e meta de um cofrinho existente.
    /// </summary>
    [HttpPut("{id:guid}")]
    public async Task<IActionResult> Editar(
        Guid id,
        [FromBody] EditarInvestimentoPayload body,
        CancellationToken cancellationToken)
    {
        var atualizado = await _editarInvestimento.Executar(
            new EditarInvestimentoRequest(id, body.Nome, body.Descricao, body.Meta, body.DataMeta),
            cancellationToken);
        return Ok(atualizado);
    }

    /// <summary>
    /// Exclui um cofrinho quando seu saldo estiver zerado.
    /// </summary>
    [HttpDelete("{id:guid}")]
    public async Task<IActionResult> Excluir(Guid id, CancellationToken cancellationToken)
    {
        await _excluirInvestimento.Executar(id, cancellationToken);
        return NoContent();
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
/// Corpo da requisição de edição de cofrinho.
/// </summary>
public record EditarInvestimentoPayload(string Nome, string? Descricao = null, decimal? Meta = null, DateTime? DataMeta = null);

/// <summary>
/// Corpo de requisição para aporte ou resgate em investimento.
/// </summary>
public record MovimentacaoInvestimentoPayload(decimal Valor, DateTime Data, Guid? ContaId = null, string? Observacao = null);

/// <summary>
/// Corpo de requisição para atualização direta do saldo do investimento.
/// </summary>
public record AtualizarSaldoInvestimentoPayload(decimal NovoSaldoAtual, DateTime Data, string? Observacao = null);
