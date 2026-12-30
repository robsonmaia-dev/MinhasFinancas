using System.Security.Cryptography;
using System.Text;
using MinhasFinancas.Aplicacao.Interfaces;
using MinhasFinancas.Dominio.Entidades;

namespace MinhasFinancas.Testes.Fakes;

/// <summary>
/// Repositório em memória de usuários para testes unitários.
/// </summary>
public class UsuarioRepositorioFake : IUsuarioRepositorio
{
    public List<Usuario> Usuarios = new();

    public Task Salvar(Usuario usuario, CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        Usuarios.Add(usuario);
        return Task.CompletedTask;
    }

    public Task Atualizar(Usuario usuario, CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        return Task.CompletedTask;
    }

    public Task<Usuario?> ObterPorId(Guid id, CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        return Task.FromResult(Usuarios.FirstOrDefault(u => u.Id == id));
    }

    public Task<Usuario?> ObterPorEmail(string email, CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        var normalizado = email.Trim().ToLowerInvariant();
        return Task.FromResult(Usuarios.FirstOrDefault(u => u.Email == normalizado));
    }

    public Task<List<Usuario>> ObterTodos(CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        return Task.FromResult(Usuarios.ToList());
    }

    public Task<bool> ExisteAlgumUsuario(CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        return Task.FromResult(Usuarios.Count > 0);
    }
}

/// <summary>
/// Repositório em memória de refresh tokens para testes unitários.
/// </summary>
public class RefreshTokenRepositorioFake : IRefreshTokenRepositorio
{
    public List<RefreshToken> Tokens = new();

    public Task Salvar(RefreshToken token, CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        Tokens.Add(token);
        return Task.CompletedTask;
    }

    public Task Atualizar(RefreshToken token, CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        return Task.CompletedTask;
    }

    public Task<RefreshToken?> ObterPorTokenHash(string tokenHash, CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        return Task.FromResult(Tokens.FirstOrDefault(t => t.TokenHash == tokenHash));
    }

    public Task RevogarTodosDoUsuario(Guid usuarioId, DateTime agoraUtc, CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        foreach (var token in Tokens.Where(t => t.UsuarioId == usuarioId && t.RevogadoEm == null))
            token.Revogar(agoraUtc);
        return Task.CompletedTask;
    }
}

/// <summary>
/// Implementação determinística de hash de senha para testes unitários rápidos.
/// </summary>
public class ServicoHashSenhaFake : IServicoHashSenha
{
    public string GerarHash(string senha) => $"HASH:{senha}";
    public bool VerificarSenha(string senha, string hash) => hash == $"HASH:{senha}";
}

/// <summary>
/// Implementação em memória de emissão de JWT e Refresh Token para testes unitários.
/// </summary>
public class ServicoTokenJwtFake : IServicoTokenJwt
{
    private int _contador;

    public ParTokensGerado GerarTokens(Usuario usuario)
    {
        _contador++;
        var agora = DateTime.UtcNow;
        var plano = $"refresh-{usuario.Id}-{_contador}";
        return new ParTokensGerado(
            AccessToken: $"jwt-{usuario.Id}-{_contador}",
            AccessExpiraEmUtc: agora.AddHours(1),
            RefreshTokenPlano: plano,
            RefreshTokenHash: CalcularHashRefreshToken(plano),
            RefreshExpiraEmUtc: agora.AddDays(30)
        );
    }

    public string CalcularHashRefreshToken(string refreshTokenPlano)
    {
        byte[] hash = SHA256.HashData(Encoding.UTF8.GetBytes(refreshTokenPlano));
        return Convert.ToHexString(hash);
    }
}
