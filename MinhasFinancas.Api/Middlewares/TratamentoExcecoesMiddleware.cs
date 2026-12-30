using System.Net;
using System.Text.Json;
using MinhasFinancas.Aplicacao.Excecoes;

namespace MinhasFinancas.Api.Middlewares;

/// <summary>
/// Intercepta exceções de domínio e aplicação convertendo-as em respostas HTTP padronizadas.
/// </summary>
public class TratamentoExcecoesMiddleware(RequestDelegate next)
{
    private readonly RequestDelegate _next = next;

    /// <summary>
    /// Executa o pipeline da requisição tratando exceções conhecidas.
    /// </summary>
    public async Task InvokeAsync(HttpContext context)
    {
        try
        {
            await _next(context);
        }
        catch (OperationCanceledException) when (context.RequestAborted.IsCancellationRequested)
        {
            context.Response.StatusCode = 499;
        }
        catch (UnauthorizedAccessException ex)
        {
            await EscreverErroAsync(context, HttpStatusCode.Unauthorized, ex.Message);
        }
        catch (AcessoNegadoException ex)
        {
            await EscreverErroAsync(context, HttpStatusCode.Forbidden, ex.Message);
        }
        catch (KeyNotFoundException ex)
        {
            await EscreverErroAsync(context, HttpStatusCode.NotFound, ex.Message);
        }
        catch (ArgumentException ex)
        {
            await EscreverErroAsync(context, HttpStatusCode.BadRequest, ex.Message);
        }
        catch (InvalidOperationException ex)
        {
            await EscreverErroAsync(context, HttpStatusCode.UnprocessableEntity, ex.Message);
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
