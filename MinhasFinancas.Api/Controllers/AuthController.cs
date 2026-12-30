using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using MinhasFinancas.Api.Servicos;
using MinhasFinancas.Aplicacao.CasosDeUso.Autenticacao;

namespace MinhasFinancas.Api.Controllers;

/// <summary>
/// Endpoints de autenticação, renovação de sessão e gestão de usuários autorizados.
/// </summary>
[ApiController]
[Route("api/[controller]")]
public class AuthController(
    RealizarLogin realizarLogin,
    RenovarToken renovarToken,
    FazerLogout fazerLogout,
    CadastrarUsuario cadastrarUsuario,
    AlterarSenhaUsuario alterarSenhaUsuario,
    ListarUsuarios listarUsuarios) : ControllerBase
{
    private readonly RealizarLogin _realizarLogin = realizarLogin;
    private readonly RenovarToken _renovarToken = renovarToken;
    private readonly FazerLogout _fazerLogout = fazerLogout;
    private readonly CadastrarUsuario _cadastrarUsuario = cadastrarUsuario;
    private readonly AlterarSenhaUsuario _alterarSenhaUsuario = alterarSenhaUsuario;
    private readonly ListarUsuarios _listarUsuarios = listarUsuarios;

    /// <summary>
    /// Autentica o usuário e retorna Access Token JWT e Refresh Token.
    /// </summary>
    [AllowAnonymous]
    [HttpPost("login")]
    public async Task<IActionResult> Login([FromBody] RealizarLoginRequest request, CancellationToken cancellationToken)
    {
        var resultado = await _realizarLogin.Executar(request, cancellationToken);
        return Ok(resultado);
    }

    /// <summary>
    /// Emite um novo par de tokens utilizando um Refresh Token válido.
    /// </summary>
    [AllowAnonymous]
    [HttpPost("refresh")]
    public async Task<IActionResult> Refresh([FromBody] RenovarTokenRequest request, CancellationToken cancellationToken)
    {
        var resultado = await _renovarToken.Executar(request, cancellationToken);
        return Ok(resultado);
    }

    /// <summary>
    /// Encerra a sessão atual revogando o Refresh Token.
    /// </summary>
    [Authorize]
    [HttpPost("logout")]
    public async Task<IActionResult> Logout([FromBody] LogoutPayload? body, CancellationToken cancellationToken)
    {
        var usuarioId = ObterUsuarioIdAtual();
        await _fazerLogout.Executar(usuarioId, body?.RefreshToken, cancellationToken);
        return NoContent();
    }

    /// <summary>
    /// Retorna os dados e permissões do usuário autenticado.
    /// </summary>
    [Authorize]
    [HttpGet("me")]
    public IActionResult Me()
    {
        return Ok(new
        {
            id = ObterUsuarioIdAtual(),
            nome = User.FindFirstValue("name") ?? User.Identity?.Name,
            email = User.FindFirstValue(ClaimTypes.Email) ?? User.FindFirstValue("email"),
            admin = User.IsInRole("Admin"),
            podeUsarHomologacao = string.Equals(
                User.FindFirstValue(ServicoTokenJwt.ClaimPodeHomologacao),
                "true",
                StringComparison.OrdinalIgnoreCase)
        });
    }

    /// <summary>
    /// Altera a senha do usuário autenticado revogando sessões anteriores.
    /// </summary>
    [Authorize]
    [HttpPost("alterar-senha")]
    public async Task<IActionResult> AlterarSenha([FromBody] AlterarSenhaPayload body, CancellationToken cancellationToken)
    {
        var usuarioId = ObterUsuarioIdAtual();
        await _alterarSenhaUsuario.Executar(
            new AlterarSenhaRequest(usuarioId, body.SenhaAtual, body.NovaSenha),
            cancellationToken);
        return NoContent();
    }

    /// <summary>
    /// Lista os usuários cadastrados (restrito a administradores).
    /// </summary>
    [Authorize(Roles = "Admin")]
    [HttpGet("usuarios")]
    public async Task<IActionResult> ListarUsuarios(CancellationToken cancellationToken)
    {
        var lista = await _listarUsuarios.Executar(cancellationToken);
        return Ok(lista);
    }

    /// <summary>
    /// Cadastra um novo usuário da família (restrito a administradores).
    /// </summary>
    [Authorize(Roles = "Admin")]
    [HttpPost("usuarios")]
    public async Task<IActionResult> CadastrarUsuario(
        [FromBody] CadastrarUsuarioRequest request,
        CancellationToken cancellationToken)
    {
        var usuario = await _cadastrarUsuario.Executar(request, User.IsInRole("Admin"), cancellationToken);
        return Created($"/api/auth/usuarios/{usuario.Id}", usuario);
    }

    private Guid ObterUsuarioIdAtual()
    {
        var raw = User.FindFirstValue(ClaimTypes.NameIdentifier) ?? User.FindFirstValue("sub");
        if (!Guid.TryParse(raw, out var id))
            throw new UnauthorizedAccessException("Identificador de usuário ausente no token.");
        return id;
    }
}

/// <summary>
/// Corpo opcional para revogar um refresh token específico no logout.
/// </summary>
public record LogoutPayload(string? RefreshToken = null);

/// <summary>
/// Corpo da requisição para troca de senha do usuário logado.
/// </summary>
public record AlterarSenhaPayload(string SenhaAtual, string NovaSenha);
