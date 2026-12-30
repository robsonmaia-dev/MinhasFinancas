using Microsoft.EntityFrameworkCore;
using MinhasFinancas.Aplicacao.Interfaces;
using MinhasFinancas.Dominio.Entidades;
using MinhasFinancas.Infraestrutura.Persistencia;

namespace MinhasFinancas.Infraestrutura.Repositorios;

/// <summary>
/// Implementação EF Core de <see cref="IUsuarioRepositorio"/>.
/// </summary>
public class UsuarioRepositorioEf(AppDbContext context) : IUsuarioRepositorio
{
    private readonly AppDbContext _context = context;

    public async Task Salvar(Usuario usuario, CancellationToken cancellationToken = default)
    {
        await _context.Usuarios.AddAsync(usuario, cancellationToken).ConfigureAwait(false);
    }

    public Task Atualizar(Usuario usuario, CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        if (_context.Entry(usuario).State == EntityState.Detached)
            _context.Usuarios.Update(usuario);
        return Task.CompletedTask;
    }

    public async Task<Usuario?> ObterPorId(Guid id, CancellationToken cancellationToken = default)
    {
        return await _context.Usuarios.FirstOrDefaultAsync(u => u.Id == id, cancellationToken).ConfigureAwait(false);
    }

    public async Task<Usuario?> ObterPorEmail(string email, CancellationToken cancellationToken = default)
    {
        var normalizado = email.Trim().ToLowerInvariant();
        return await _context.Usuarios.FirstOrDefaultAsync(u => u.Email == normalizado, cancellationToken).ConfigureAwait(false);
    }

    public async Task<List<Usuario>> ObterTodos(CancellationToken cancellationToken = default)
    {
        return await _context.Usuarios.OrderBy(u => u.Nome).ToListAsync(cancellationToken).ConfigureAwait(false);
    }

    public async Task<bool> ExisteAlgumUsuario(CancellationToken cancellationToken = default)
    {
        return await _context.Usuarios.AnyAsync(cancellationToken).ConfigureAwait(false);
    }
}

/// <summary>
/// Implementação EF Core de <see cref="IRefreshTokenRepositorio"/>.
/// </summary>
public class RefreshTokenRepositorioEf(AppDbContext context) : IRefreshTokenRepositorio
{
    private readonly AppDbContext _context = context;

    public async Task Salvar(RefreshToken token, CancellationToken cancellationToken = default)
    {
        await _context.RefreshTokens.AddAsync(token, cancellationToken).ConfigureAwait(false);
    }

    public Task Atualizar(RefreshToken token, CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        if (_context.Entry(token).State == EntityState.Detached)
            _context.RefreshTokens.Update(token);
        return Task.CompletedTask;
    }

    public async Task<RefreshToken?> ObterPorTokenHash(string tokenHash, CancellationToken cancellationToken = default)
    {
        return await _context.RefreshTokens
            .FirstOrDefaultAsync(r => r.TokenHash == tokenHash, cancellationToken)
            .ConfigureAwait(false);
    }

    public async Task RevogarTodosDoUsuario(Guid usuarioId, DateTime agoraUtc, CancellationToken cancellationToken = default)
    {
        var ativos = await _context.RefreshTokens
            .Where(r => r.UsuarioId == usuarioId && r.RevogadoEm == null)
            .ToListAsync(cancellationToken)
            .ConfigureAwait(false);

        foreach (var token in ativos)
            token.Revogar(agoraUtc);
    }
}
