using MinhasFinancas.Aplicacao.Excecoes;
using MinhasFinancas.Aplicacao.Interfaces;
using MinhasFinancas.Dominio.Entidades;

namespace MinhasFinancas.Api.Servicos;

/// <summary>
/// Resolve o ambiente lógico ativo (Produção ou Homologação) validando a permissão do usuário autenticado.
/// </summary>
public class ContextoAmbienteHttp(IHttpContextAccessor httpContextAccessor) : IContextoAmbiente
{
    public const string CabecalhoAmbiente = "X-Ambiente";
    private readonly IHttpContextAccessor _httpContextAccessor = httpContextAccessor;

    /// <inheritdoc />
    public TipoAmbiente AmbienteAtual
    {
        get
        {
            var httpContext = _httpContextAccessor.HttpContext;
            var valor = httpContext?.Request.Headers[CabecalhoAmbiente].FirstOrDefault();
            var ambiente = Interpretar(valor);

            if (ambiente == TipoAmbiente.Homologacao && httpContext is not null)
            {
                var user = httpContext.User;
                if (user?.Identity?.IsAuthenticated != true)
                    throw new UnauthorizedAccessException("Autenticação necessária para acessar o ambiente de Homologação.");

                bool permitido = string.Equals(
                    user.FindFirst(ServicoTokenJwt.ClaimPodeHomologacao)?.Value,
                    "true",
                    StringComparison.OrdinalIgnoreCase);

                if (!permitido)
                    throw new AcessoNegadoException("Seu usuário não possui permissão para acessar o ambiente de Homologação.");
            }

            return ambiente;
        }
    }

    /// <summary>
    /// Interpreta o valor textual do cabeçalho X-Ambiente garantindo falha explícita para valores inválidos.
    /// </summary>
    public static TipoAmbiente Interpretar(string? valor)
    {
        if (string.IsNullOrWhiteSpace(valor))
            return TipoAmbiente.Producao;

        var normalizado = valor.Trim().ToLowerInvariant();
        return normalizado switch
        {
            "producao" or "produção" or "prod" or "1" => TipoAmbiente.Producao,
            "homologacao" or "homologação" or "homolog" or "2" => TipoAmbiente.Homologacao,
            _ => throw new ArgumentException($"Ambiente inválido no cabeçalho {CabecalhoAmbiente}: '{valor}'. Use 'Producao' ou 'Homologacao'.")
        };
    }
}
