using MinhasFinancas.Aplicacao.Interfaces;
using MinhasFinancas.Dominio.Entidades;

namespace MinhasFinancas.Testes.Fakes;

/// <summary>
/// Repositório em memória de categorias para testes unitários.
/// </summary>
public class CategoriaRepositorioFake : ICategoriaRepositorio
{
    public List<Categoria> Categorias = new();

    public Task Salvar(Categoria entidade, CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        Categorias.Add(entidade);
        return Task.CompletedTask;
    }

    public Task Atualizar(Categoria entidade, CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        return Task.CompletedTask;
    }

    public Task<Categoria?> ObterPorId(Guid id, CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        return Task.FromResult(Categorias.FirstOrDefault(c => c.Id == id));
    }

    public Task<List<Categoria>> ObterTodos(CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        return Task.FromResult(Categorias.ToList());
    }
}
