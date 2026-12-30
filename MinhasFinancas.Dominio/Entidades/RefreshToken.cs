using MinhasFinancas.Dominio.Servicos;

namespace MinhasFinancas.Dominio.Entidades;

/// <summary>
/// Representa um token de renovação de sessão armazenado em formato de hash.
/// </summary>
public class RefreshToken
{
    /// <summary>
    /// Identificador único do refresh token.
    /// </summary>
    public Guid Id { get; private set; } = Guid.NewGuid();

    /// <summary>
    /// Identificador do usuário proprietário da sessão.
    /// </summary>
    public Guid UsuarioId { get; private set; }

    /// <summary>
    /// Hash SHA-256 do token emitido ao cliente.
    /// </summary>
    public string TokenHash { get; private set; }

    /// <summary>
    /// Data de criação do token em UTC.
    /// </summary>
    public DateTime CriadoEm { get; private set; }

    /// <summary>
    /// Data de expiração do token em UTC.
    /// </summary>
    public DateTime ExpiraEm { get; private set; }

    /// <summary>
    /// Data em que o token foi revogado ou rotacionado em UTC, quando aplicável.
    /// </summary>
    public DateTime? RevogadoEm { get; private set; }

    /// <summary>
    /// Hash do novo token que substituiu este na rotação, quando aplicável.
    /// </summary>
    public string? SubstituidoPorTokenHash { get; private set; }

    private RefreshToken()
    {
        TokenHash = string.Empty;
    }

    /// <summary>
    /// Inicializa uma nova instância de <see cref="RefreshToken"/>.
    /// </summary>
    public RefreshToken(Guid usuarioId, string tokenHash, DateTime expiraEm, DateTime? criadoEm = null)
    {
        if (usuarioId == Guid.Empty)
            throw new ArgumentException("O identificador do usuário é obrigatório.", nameof(usuarioId));

        if (string.IsNullOrWhiteSpace(tokenHash))
            throw new ArgumentException("O hash do token é obrigatório.", nameof(tokenHash));

        UsuarioId = usuarioId;
        TokenHash = tokenHash;
        CriadoEm = NormalizadorData.ParaUtc(criadoEm ?? DateTime.UtcNow);
        ExpiraEm = NormalizadorData.ParaUtc(expiraEm);
    }

    /// <summary>
    /// Verifica se o token ainda está válido e não revogado na data informada.
    /// </summary>
    public bool EstaAtivoEm(DateTime agoraUtc)
    {
        return RevogadoEm is null && NormalizadorData.ParaUtc(agoraUtc) < ExpiraEm;
    }

    /// <summary>
    /// Revoga o token registrando opcionalmente o hash substituto.
    /// </summary>
    public void Revogar(DateTime agoraUtc, string? substituidoPorTokenHash = null)
    {
        if (RevogadoEm is not null)
            return;

        RevogadoEm = NormalizadorData.ParaUtc(agoraUtc);
        SubstituidoPorTokenHash = substituidoPorTokenHash;
    }
}
