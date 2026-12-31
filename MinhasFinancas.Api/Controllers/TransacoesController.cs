using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using MinhasFinancas.Aplicacao.CasosDeUso.ConfirmarEfetivacaoTransacao;
using MinhasFinancas.Aplicacao.CasosDeUso.GerenciarTransacoes;
using MinhasFinancas.Aplicacao.CasosDeUso.ListarTransacoesDoMes;
using MinhasFinancas.Aplicacao.CasosDeUso.RegistrarDespesaNoDebito;
using MinhasFinancas.Aplicacao.CasosDeUso.RegistrarReceita;

namespace MinhasFinancas.Api.Controllers;

/// <summary>
/// Endpoints para registro, manutenção, efetivação e consulta de transações.
/// </summary>
[Authorize]
[ApiController]
[Route("api/[controller]")]
public class TransacoesController(
    ListarTransacoesDoMes listarTransacoesDoMes,
    RegistrarDespesaNoDebito registrarDespesaNoDebito,
    RegistrarReceita registrarReceita,
    ConfirmarEfetivacaoTransacao confirmarEfetivacaoTransacao,
    EditarTransacao editarTransacao,
    EstornarEfetivacaoTransacao estornarEfetivacaoTransacao,
    ExcluirTransacao excluirTransacao,
    ILogger<TransacoesController> logger) : ControllerBase
{
    private readonly ListarTransacoesDoMes _listarTransacoesDoMes = listarTransacoesDoMes;
    private readonly RegistrarDespesaNoDebito _registrarDespesaNoDebito = registrarDespesaNoDebito;
    private readonly RegistrarReceita _registrarReceita = registrarReceita;
    private readonly ConfirmarEfetivacaoTransacao _confirmarEfetivacaoTransacao = confirmarEfetivacaoTransacao;
    private readonly EditarTransacao _editarTransacao = editarTransacao;
    private readonly EstornarEfetivacaoTransacao _estornarEfetivacaoTransacao = estornarEfetivacaoTransacao;
    private readonly ExcluirTransacao _excluirTransacao = excluirTransacao;
    private readonly ILogger<TransacoesController> _logger = logger;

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
    /// Edita uma transação existente e opcionalmente suas ocorrências futuras.
    /// </summary>
    [HttpPut("{id:guid}")]
    public async Task<IActionResult> Editar(
        Guid id,
        [FromBody] EditarTransacaoPayload body,
        CancellationToken cancellationToken)
    {
        int atualizadas = await _editarTransacao.Executar(
            new EditarTransacaoRequest(
                id,
                body.Descricao,
                body.Valor,
                body.Data,
                body.ContaId,
                body.CategoriaId,
                body.AplicarAosFuturos,
                body.QuantidadeMesesFrente),
            cancellationToken);

        _logger.LogInformation(
            "Edição de transação concluída: Id={TransacaoId}, AplicarFuturos={AplicarFuturos}, MesesFrente={MesesFrente}, Atualizadas={QuantidadeAtualizada}",
            id,
            body.AplicarAosFuturos,
            body.QuantidadeMesesFrente,
            atualizadas);

        return Ok(new { quantidadeAtualizada = atualizadas });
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

    /// <summary>
    /// Estorna a efetivação de uma transação em conta retornando-a para pendente.
    /// </summary>
    [HttpPost("{id:guid}/estornar")]
    public async Task<IActionResult> Estornar(Guid id, CancellationToken cancellationToken)
    {
        await _estornarEfetivacaoTransacao.Executar(id, cancellationToken);
        return NoContent();
    }

    /// <summary>
    /// Exclui uma transação ou suas parcelas ainda não pagas no cartão.
    /// </summary>
    [HttpDelete("{id:guid}")]
    public async Task<IActionResult> Excluir(
        Guid id,
        [FromQuery] bool excluirParcelasEmAberto = false,
        CancellationToken cancellationToken = default)
    {
        var resultado = await _excluirTransacao.Executar(
            new ExcluirTransacaoRequest(id, excluirParcelasEmAberto),
            cancellationToken);

        _logger.LogInformation(
            "Exclusão de transação: Id={TransacaoId}, ExcluirGrupo={ExcluirGrupo}, Excluidas={Excluidas}, Preservadas={Preservadas}",
            id,
            excluirParcelasEmAberto,
            resultado.QuantidadeExcluida,
            resultado.QuantidadePreservadaPorFaturaPaga);

        return Ok(resultado);
    }
}

/// <summary>
/// Corpo opcional para informar a data de efetivação da transação.
/// </summary>
public record ConfirmarEfetivacaoPayload(DateTime? DataEfetivacao = null);

/// <summary>
/// Corpo da requisição de edição de transação.
/// </summary>
public record EditarTransacaoPayload(
    string Descricao,
    decimal Valor,
    DateTime Data,
    Guid? ContaId = null,
    Guid? CategoriaId = null,
    bool AplicarAosFuturos = false,
    int? QuantidadeMesesFrente = null
);
