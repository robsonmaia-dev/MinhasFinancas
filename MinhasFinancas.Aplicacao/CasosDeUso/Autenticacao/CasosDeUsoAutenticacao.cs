using MinhasFinancas.Aplicacao.Excecoes;
using MinhasFinancas.Aplicacao.Interfaces;
using MinhasFinancas.Dominio.Entidades;

namespace MinhasFinancas.Aplicacao.CasosDeUso.Autenticacao;

/// <summary>
/// Dados de entrada para autenticação com e-mail e senha.
/// </summary>
public record RealizarLoginRequest(string Email, string Senha);

/// <summary>
/// Dados de entrada para renovação de sessão via refresh token.
/// </summary>
public record RenovarTokenRequest(string RefreshToken);

/// <summary>
/// Dados de entrada para cadastro de um novo usuário por um administrador.
/// </summary>
public record CadastrarUsuarioRequest(
    string Nome,
    string Email,
    string Senha,
    bool Admin = false,
    bool PodeUsarHomologacao = false
);

/// <summary>
/// Dados de entrada para troca da própria senha pelo usuário autenticado.
/// </summary>
public record AlterarSenhaRequest(Guid UsuarioId, string SenhaAtual, string NovaSenha);

/// <summary>
/// Dados de entrada para inicialização do administrador padrão na primeira execução.
/// </summary>
public record InicializarUsuarioAdminRequest(string Nome, string Email, string Senha);

/// <summary>
/// Representação pública segura de um usuário sem expor hash de senha.
/// </summary>
public record UsuarioDto(
    Guid Id,
    string Nome,
    string Email,
    bool Admin,
    bool PodeUsarHomologacao,
    bool Ativo,
    DateTime CriadoEm
);

/// <summary>
/// Resposta de autenticação com JWT de acesso, refresh token e perfil do usuário.
/// </summary>
public record LoginResponse(
    string AccessToken,
    DateTime AccessExpiraEmUtc,
    string RefreshToken,
    DateTime RefreshExpiraEmUtc,
    UsuarioDto Usuario
);

/// <summary>
/// Caso de uso responsável por autenticar usuário e emitir JWT + Refresh Token.
/// </summary>
public class RealizarLogin(
    IUsuarioRepositorio usuarioRepositorio,
    IRefreshTokenRepositorio refreshTokenRepositorio,
    IServicoHashSenha servicoHashSenha,
    IServicoTokenJwt servicoTokenJwt,
    IUnitOfWork unitOfWork)
{
    private readonly IUsuarioRepositorio _usuarioRepositorio = usuarioRepositorio;
    private readonly IRefreshTokenRepositorio _refreshTokenRepositorio = refreshTokenRepositorio;
    private readonly IServicoHashSenha _servicoHashSenha = servicoHashSenha;
    private readonly IServicoTokenJwt _servicoTokenJwt = servicoTokenJwt;
    private readonly IUnitOfWork _unitOfWork = unitOfWork;

    /// <summary>
    /// Valida as credenciais do usuário e inicia uma sessão autenticada.
    /// </summary>
    public async Task<LoginResponse> Executar(RealizarLoginRequest request, CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();

        if (string.IsNullOrWhiteSpace(request.Email) || string.IsNullOrWhiteSpace(request.Senha))
            throw new UnauthorizedAccessException("E-mail ou senha inválidos.");

        var emailNormalizado = request.Email.Trim().ToLowerInvariant();
        var usuario = await _usuarioRepositorio.ObterPorEmail(emailNormalizado, cancellationToken).ConfigureAwait(false);

        if (usuario is null || !_servicoHashSenha.VerificarSenha(request.Senha, usuario.SenhaHash))
            throw new UnauthorizedAccessException("E-mail ou senha inválidos.");

        if (!usuario.Ativo)
            throw new AcessoNegadoException("Este usuário está desativado.");

        var tokens = _servicoTokenJwt.GerarTokens(usuario);
        var refreshToken = new RefreshToken(usuario.Id, tokens.RefreshTokenHash, tokens.RefreshExpiraEmUtc);

        await _refreshTokenRepositorio.Salvar(refreshToken, cancellationToken).ConfigureAwait(false);
        await _unitOfWork.SalvarAlteracoesAsync(cancellationToken).ConfigureAwait(false);

        return new LoginResponse(
            tokens.AccessToken,
            tokens.AccessExpiraEmUtc,
            tokens.RefreshTokenPlano,
            tokens.RefreshExpiraEmUtc,
            CadastrarUsuario.MapearDto(usuario)
        );
    }
}

/// <summary>
/// Caso de uso responsável por rotacionar o refresh token e emitir novo JWT.
/// </summary>
public class RenovarToken(
    IRefreshTokenRepositorio refreshTokenRepositorio,
    IUsuarioRepositorio usuarioRepositorio,
    IServicoTokenJwt servicoTokenJwt,
    IUnitOfWork unitOfWork)
{
    private readonly IRefreshTokenRepositorio _refreshTokenRepositorio = refreshTokenRepositorio;
    private readonly IUsuarioRepositorio _usuarioRepositorio = usuarioRepositorio;
    private readonly IServicoTokenJwt _servicoTokenJwt = servicoTokenJwt;
    private readonly IUnitOfWork _unitOfWork = unitOfWork;

    /// <summary>
    /// Valida e revoga o refresh token atual emitindo um novo par de tokens.
    /// </summary>
    public async Task<LoginResponse> Executar(RenovarTokenRequest request, CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();

        if (string.IsNullOrWhiteSpace(request.RefreshToken))
            throw new UnauthorizedAccessException("Refresh token inválido.");

        var hashAtual = _servicoTokenJwt.CalcularHashRefreshToken(request.RefreshToken);
        var tokenAtual = await _refreshTokenRepositorio.ObterPorTokenHash(hashAtual, cancellationToken).ConfigureAwait(false);
        var agoraUtc = DateTime.UtcNow;

        if (tokenAtual is null || !tokenAtual.EstaAtivoEm(agoraUtc))
            throw new UnauthorizedAccessException("Sessão expirada ou refresh token revogado.");

        var usuario = await _usuarioRepositorio.ObterPorId(tokenAtual.UsuarioId, cancellationToken).ConfigureAwait(false);
        if (usuario is null || !usuario.Ativo)
            throw new UnauthorizedAccessException("Usuário inválido ou desativado.");

        var novosTokens = _servicoTokenJwt.GerarTokens(usuario);
        tokenAtual.Revogar(agoraUtc, novosTokens.RefreshTokenHash);

        var novoRefresh = new RefreshToken(usuario.Id, novosTokens.RefreshTokenHash, novosTokens.RefreshExpiraEmUtc, agoraUtc);

        await _refreshTokenRepositorio.Atualizar(tokenAtual, cancellationToken).ConfigureAwait(false);
        await _refreshTokenRepositorio.Salvar(novoRefresh, cancellationToken).ConfigureAwait(false);
        await _unitOfWork.SalvarAlteracoesAsync(cancellationToken).ConfigureAwait(false);

        return new LoginResponse(
            novosTokens.AccessToken,
            novosTokens.AccessExpiraEmUtc,
            novosTokens.RefreshTokenPlano,
            novosTokens.RefreshExpiraEmUtc,
            CadastrarUsuario.MapearDto(usuario)
        );
    }
}

/// <summary>
/// Caso de uso responsável por encerrar a sessão revogando o refresh token.
/// </summary>
public class FazerLogout(
    IRefreshTokenRepositorio refreshTokenRepositorio,
    IServicoTokenJwt servicoTokenJwt,
    IUnitOfWork unitOfWork)
{
    private readonly IRefreshTokenRepositorio _refreshTokenRepositorio = refreshTokenRepositorio;
    private readonly IServicoTokenJwt _servicoTokenJwt = servicoTokenJwt;
    private readonly IUnitOfWork _unitOfWork = unitOfWork;

    /// <summary>
    /// Revoga o refresh token informado ou todos os tokens do usuário quando nenhum for enviado.
    /// </summary>
    public async Task Executar(Guid usuarioId, string? refreshTokenPlano, CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();

        var agoraUtc = DateTime.UtcNow;
        if (!string.IsNullOrWhiteSpace(refreshTokenPlano))
        {
            var hash = _servicoTokenJwt.CalcularHashRefreshToken(refreshTokenPlano);
            var token = await _refreshTokenRepositorio.ObterPorTokenHash(hash, cancellationToken).ConfigureAwait(false);
            if (token is not null && token.UsuarioId == usuarioId)
            {
                token.Revogar(agoraUtc);
                await _refreshTokenRepositorio.Atualizar(token, cancellationToken).ConfigureAwait(false);
            }
        }
        else
        {
            await _refreshTokenRepositorio.RevogarTodosDoUsuario(usuarioId, agoraUtc, cancellationToken).ConfigureAwait(false);
        }

        await _unitOfWork.SalvarAlteracoesAsync(cancellationToken).ConfigureAwait(false);
    }
}

/// <summary>
/// Caso de uso restrito a administradores para cadastrar novos usuários familiares.
/// </summary>
public class CadastrarUsuario(
    IUsuarioRepositorio usuarioRepositorio,
    IServicoHashSenha servicoHashSenha,
    IUnitOfWork unitOfWork)
{
    private readonly IUsuarioRepositorio _usuarioRepositorio = usuarioRepositorio;
    private readonly IServicoHashSenha _servicoHashSenha = servicoHashSenha;
    private readonly IUnitOfWork _unitOfWork = unitOfWork;

    /// <summary>
    /// Cadastra um novo usuário garantindo unicidade de e-mail e política mínima de senha.
    /// </summary>
    public async Task<UsuarioDto> Executar(
        CadastrarUsuarioRequest request,
        bool solicitanteEhAdmin,
        CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();

        if (!solicitanteEhAdmin)
            throw new AcessoNegadoException("Apenas administradores podem cadastrar novos usuários.");

        if (string.IsNullOrWhiteSpace(request.Senha) || request.Senha.Length < 6)
            throw new ArgumentException("A senha deve ter pelo menos 6 caracteres.");

        var emailNormalizado = request.Email.Trim().ToLowerInvariant();
        var existente = await _usuarioRepositorio.ObterPorEmail(emailNormalizado, cancellationToken).ConfigureAwait(false);
        if (existente is not null)
            throw new InvalidOperationException("Já existe um usuário cadastrado com este e-mail.");

        var senhaHash = _servicoHashSenha.GerarHash(request.Senha);
        var usuario = new Usuario(request.Nome, emailNormalizado, senhaHash, request.Admin, request.PodeUsarHomologacao);

        await _usuarioRepositorio.Salvar(usuario, cancellationToken).ConfigureAwait(false);
        await _unitOfWork.SalvarAlteracoesAsync(cancellationToken).ConfigureAwait(false);

        return MapearDto(usuario);
    }

    internal static UsuarioDto MapearDto(Usuario u) => new(
        u.Id,
        u.Nome,
        u.Email,
        u.Admin,
        u.PodeUsarHomologacao,
        u.Ativo,
        u.CriadoEm
    );
}

/// <summary>
/// Caso de uso responsável pela troca de senha do usuário autenticado.
/// </summary>
public class AlterarSenhaUsuario(
    IUsuarioRepositorio usuarioRepositorio,
    IRefreshTokenRepositorio refreshTokenRepositorio,
    IServicoHashSenha servicoHashSenha,
    IUnitOfWork unitOfWork)
{
    private readonly IUsuarioRepositorio _usuarioRepositorio = usuarioRepositorio;
    private readonly IRefreshTokenRepositorio _refreshTokenRepositorio = refreshTokenRepositorio;
    private readonly IServicoHashSenha _servicoHashSenha = servicoHashSenha;
    private readonly IUnitOfWork _unitOfWork = unitOfWork;

    /// <summary>
    /// Valida a senha atual, altera a senha e revoga sessões anteriores.
    /// </summary>
    public async Task Executar(AlterarSenhaRequest request, CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();

        if (string.IsNullOrWhiteSpace(request.NovaSenha) || request.NovaSenha.Length < 6)
            throw new ArgumentException("A nova senha deve ter pelo menos 6 caracteres.");

        var usuario = await _usuarioRepositorio.ObterPorId(request.UsuarioId, cancellationToken).ConfigureAwait(false)
                      ?? throw new KeyNotFoundException("Usuário não encontrado.");

        if (!_servicoHashSenha.VerificarSenha(request.SenhaAtual, usuario.SenhaHash))
            throw new UnauthorizedAccessException("Senha atual incorreta.");

        usuario.AlterarSenha(_servicoHashSenha.GerarHash(request.NovaSenha));
        await _usuarioRepositorio.Atualizar(usuario, cancellationToken).ConfigureAwait(false);
        await _refreshTokenRepositorio.RevogarTodosDoUsuario(usuario.Id, DateTime.UtcNow, cancellationToken).ConfigureAwait(false);
        await _unitOfWork.SalvarAlteracoesAsync(cancellationToken).ConfigureAwait(false);
    }
}

/// <summary>
/// Caso de uso responsável por listar os usuários cadastrados.
/// </summary>
public class ListarUsuarios(IUsuarioRepositorio usuarioRepositorio)
{
    private readonly IUsuarioRepositorio _usuarioRepositorio = usuarioRepositorio;

    /// <summary>
    /// Retorna a lista de usuários sem dados sensíveis.
    /// </summary>
    public async Task<List<UsuarioDto>> Executar(CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();

        var usuarios = await _usuarioRepositorio.ObterTodos(cancellationToken).ConfigureAwait(false);
        return usuarios.Select(CadastrarUsuario.MapearDto).ToList();
    }
}

/// <summary>
/// Caso de uso idempotente para criar o primeiro administrador quando a base ainda não possui usuários.
/// </summary>
public class InicializarUsuarioAdmin(
    IUsuarioRepositorio usuarioRepositorio,
    IServicoHashSenha servicoHashSenha,
    IUnitOfWork unitOfWork)
{
    private readonly IUsuarioRepositorio _usuarioRepositorio = usuarioRepositorio;
    private readonly IServicoHashSenha _servicoHashSenha = servicoHashSenha;
    private readonly IUnitOfWork _unitOfWork = unitOfWork;

    /// <summary>
    /// Cria o usuário administrador inicial apenas se ainda não houver nenhum usuário cadastrado.
    /// </summary>
    public async Task<bool> Executar(InicializarUsuarioAdminRequest request, CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();

        if (string.IsNullOrWhiteSpace(request.Email) || string.IsNullOrWhiteSpace(request.Senha))
            return false;

        if (await _usuarioRepositorio.ExisteAlgumUsuario(cancellationToken).ConfigureAwait(false))
            return false;

        var admin = new Usuario(
            nome: string.IsNullOrWhiteSpace(request.Nome) ? "Administrador" : request.Nome,
            email: request.Email,
            senhaHash: _servicoHashSenha.GerarHash(request.Senha),
            admin: true,
            podeUsarHomologacao: true
        );

        await _usuarioRepositorio.Salvar(admin, cancellationToken).ConfigureAwait(false);
        await _unitOfWork.SalvarAlteracoesAsync(cancellationToken).ConfigureAwait(false);
        return true;
    }
}
