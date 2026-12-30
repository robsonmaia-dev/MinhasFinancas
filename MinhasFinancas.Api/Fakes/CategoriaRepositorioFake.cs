using MinhasFinancas.Aplicacao.Interfaces;
using MinhasFinancas.Dominio.Entidades;

namespace MinhasFinancas.Api.Fakes;

/// <summary>
/// Repositório em memória de categorias para uso temporário na API com suporte a ambiente.
/// </summary>
public class CategoriaRepositorioFake(IContextoAmbiente contextoAmbiente) : ICategoriaRepositorio
{
    private readonly IContextoAmbiente _contextoAmbiente = contextoAmbiente;
    public List<Categoria> Categorias = new();

    public Task Salvar(Categoria entidade, CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        entidade.DefinirAmbiente(_contextoAmbiente.AmbienteAtual);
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
        var categoria = Categorias.FirstOrDefault(c => c.Id == id && c.Ambiente == _contextoAmbiente.AmbienteAtual);
        return Task.FromResult(categoria);
    }

    public Task<List<Categoria>> ObterTodos(CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        return Task.FromResult(Categorias.Where(c => c.Ambiente == _contextoAmbiente.AmbienteAtual).ToList());
    }
}
