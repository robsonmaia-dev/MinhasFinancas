using MinhasFinancas.Dominio.Entidades;

namespace MinhasFinancas.Aplicacao.Interfaces;

/// <summary>
/// Define o contrato de persistência para usuários do sistema.
/// </summary>
public interface IUsuarioRepositorio
{
    /// <summary>
    /// Salva um novo usuário.
    /// </summary>
    Task Salvar(Usuario usuario, CancellationToken cancellationToken = default);

    /// <summary>
    /// Atualiza um usuário existente.
    /// </summary>
    Task Atualizar(Usuario usuario, CancellationToken cancellationToken = default);

    /// <summary>
    /// Obtém um usuário pelo identificador.
    /// </summary>
    Task<Usuario?> ObterPorId(Guid id, CancellationToken cancellationToken = default);

    /// <summary>
    /// Obtém um usuário pelo e-mail normalizado.
    /// </summary>
    Task<Usuario?> ObterPorEmail(string email, CancellationToken cancellationToken = default);

    /// <summary>
    /// Lista todos os usuários cadastrados.
    /// </summary>
    Task<List<Usuario>> ObterTodos(CancellationToken cancellationToken = default);

    /// <summary>
    /// Verifica se já existe ao menos um usuário cadastrado na base.
    /// </summary>
    Task<bool> ExisteAlgumUsuario(CancellationToken cancellationToken = default);
}

/// <summary>
/// Define o contrato de persistência para tokens de renovação de sessão.
/// </summary>
public interface IRefreshTokenRepositorio
{
    /// <summary>
    /// Salva um novo refresh token.
    /// </summary>
    Task Salvar(RefreshToken token, CancellationToken cancellationToken = default);

    /// <summary>
    /// Atualiza um refresh token existente.
    /// </summary>
    Task Atualizar(RefreshToken token, CancellationToken cancellationToken = default);

    /// <summary>
    /// Obtém um refresh token pelo seu hash SHA-256.
    /// </summary>
    Task<RefreshToken?> ObterPorTokenHash(string tokenHash, CancellationToken cancellationToken = default);

    /// <summary>
    /// Revoga todos os refresh tokens ativos de um usuário.
    /// </summary>
    Task RevogarTodosDoUsuario(Guid usuarioId, DateTime agoraUtc, CancellationToken cancellationToken = default);
}

/// <summary>
/// Define o serviço criptográfico para geração e verificação de hash de senhas.
/// </summary>
public interface IServicoHashSenha
{
    /// <summary>
    /// Gera um hash seguro com salt aleatório para a senha informada.
    /// </summary>
    string GerarHash(string senha);

    /// <summary>
    /// Verifica se a senha em texto corresponde ao hash armazenado.
    /// </summary>
    bool VerificarSenha(string senha, string hash);
}

/// <summary>
/// Par de tokens emitidos no login ou na renovação de sessão.
/// </summary>
public record ParTokensGerado(
    string AccessToken,
    DateTime AccessExpiraEmUtc,
    string RefreshTokenPlano,
    string RefreshTokenHash,
    DateTime RefreshExpiraEmUtc
);

/// <summary>
/// Define o serviço de emissão e hash de tokens JWT e Refresh Tokens.
/// </summary>
public interface IServicoTokenJwt
{
    /// <summary>
    /// Gera um novo par de Access Token JWT e Refresh Token para o usuário.
    /// </summary>
    ParTokensGerado GerarTokens(Usuario usuario);

    /// <summary>
    /// Calcula o hash SHA-256 determinístico de um refresh token recebido.
    /// </summary>
    string CalcularHashRefreshToken(string refreshTokenPlano);
}
