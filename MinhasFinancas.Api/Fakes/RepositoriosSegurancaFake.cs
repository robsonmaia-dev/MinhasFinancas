using MinhasFinancas.Aplicacao.Interfaces;
using MinhasFinancas.Dominio.Entidades;

namespace MinhasFinancas.Api.Fakes;

/// <summary>
/// Repositório em memória de usuários para execução da API sem banco configurado.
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
        return Task.FromResult(Usuarios.OrderBy(u => u.Nome).ToList());
    }

    public Task<bool> ExisteAlgumUsuario(CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        return Task.FromResult(Usuarios.Count > 0);
    }
}

/// <summary>
/// Repositório em memória de refresh tokens para execução da API sem banco configurado.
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
