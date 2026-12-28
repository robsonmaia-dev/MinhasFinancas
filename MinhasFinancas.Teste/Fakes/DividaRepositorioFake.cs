using MinhasFinancas.Aplicacao.Interfaces;
using MinhasFinancas.Dominio.Entidades;

namespace MinhasFinancas.Testes.Fakes;

/// <summary>
/// Repositório em memória de dívidas para testes unitários.
/// </summary>
public class DividaRepositorioFake : IDividaRepositorio
{
    public List<Divida> Dividas = new();

    public Task Salvar(Divida entidade, CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        Dividas.Add(entidade);
        return Task.CompletedTask;
    }

    public Task Atualizar(Divida entidade, CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        return Task.CompletedTask;
    }

    public Task<Divida?> ObterPorId(Guid id, CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        return Task.FromResult(Dividas.FirstOrDefault(d => d.Id == id));
    }

    public Task<List<Divida>> ObterTodos(CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        return Task.FromResult(Dividas.ToList());
    }
}
