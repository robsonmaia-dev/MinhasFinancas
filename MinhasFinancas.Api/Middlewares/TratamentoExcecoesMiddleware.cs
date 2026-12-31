using System.Net;
using System.Text.Json;
using MinhasFinancas.Aplicacao.Excecoes;

namespace MinhasFinancas.Api.Middlewares;

/// <summary>
/// Intercepta exceções registrando logs estruturados e convertendo-as em respostas HTTP padronizadas.
/// </summary>
public class TratamentoExcecoesMiddleware(
    RequestDelegate next,
    ILogger<TratamentoExcecoesMiddleware> logger)
{
    private readonly RequestDelegate _next = next;
    private readonly ILogger<TratamentoExcecoesMiddleware> _logger = logger;

    /// <summary>
    /// Executa o pipeline da requisição tratando e registrando exceções conhecidas e inesperadas.
    /// </summary>
    public async Task InvokeAsync(HttpContext context)
    {
        try
        {
            await _next(context);
        }
        catch (OperationCanceledException) when (context.RequestAborted.IsCancellationRequested)
        {
            _logger.LogInformation("Requisição cancelada pelo cliente: {Metodo} {Caminho}", context.Request.Method, context.Request.Path);
            context.Response.StatusCode = 499;
        }
        catch (UnauthorizedAccessException ex)
        {
            _logger.LogWarning("Acesso não autorizado em {Metodo} {Caminho}: {Mensagem}", context.Request.Method, context.Request.Path, ex.Message);
            await EscreverErroAsync(context, HttpStatusCode.Unauthorized, ex.Message);
        }
        catch (AcessoNegadoException ex)
        {
            _logger.LogWarning("Acesso negado em {Metodo} {Caminho}: {Mensagem}", context.Request.Method, context.Request.Path, ex.Message);
            await EscreverErroAsync(context, HttpStatusCode.Forbidden, ex.Message);
        }
        catch (KeyNotFoundException ex)
        {
            _logger.LogWarning("Recurso não encontrado em {Metodo} {Caminho}: {Mensagem}", context.Request.Method, context.Request.Path, ex.Message);
            await EscreverErroAsync(context, HttpStatusCode.NotFound, ex.Message);
        }
        catch (ArgumentException ex)
        {
            _logger.LogWarning("Requisição inválida em {Metodo} {Caminho}: {Mensagem}", context.Request.Method, context.Request.Path, ex.Message);
            await EscreverErroAsync(context, HttpStatusCode.BadRequest, ex.Message);
        }
        catch (InvalidOperationException ex)
        {
            _logger.LogWarning("Regra de negócio violada em {Metodo} {Caminho}: {Mensagem}", context.Request.Method, context.Request.Path, ex.Message);
            await EscreverErroAsync(context, HttpStatusCode.UnprocessableEntity, ex.Message);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Erro inesperado ao processar {Metodo} {Caminho}", context.Request.Method, context.Request.Path);
            await EscreverErroAsync(context, HttpStatusCode.InternalServerError, "Erro interno ao processar a solicitação.");
        }
    }

    private static async Task EscreverErroAsync(HttpContext context, HttpStatusCode status, string mensagem)
    {
        context.Response.StatusCode = (int)status;
        context.Response.ContentType = "application/json";

        var payload = JsonSerializer.Serialize(new
        {
            status = (int)status,
            erro = mensagem
        });

        await context.Response.WriteAsync(payload);
    }
}
