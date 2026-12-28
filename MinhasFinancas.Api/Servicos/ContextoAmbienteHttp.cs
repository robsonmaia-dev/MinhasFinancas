using MinhasFinancas.Aplicacao.Interfaces;
using MinhasFinancas.Dominio.Entidades;

namespace MinhasFinancas.Api.Servicos;

/// <summary>
/// Resolve o ambiente lógico ativo (Produção ou Homologação) a partir do cabeçalho HTTP X-Ambiente.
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
            var valor = _httpContextAccessor.HttpContext?.Request.Headers[CabecalhoAmbiente].FirstOrDefault();
            return Interpretar(valor);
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
