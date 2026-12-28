using MinhasFinancas.Aplicacao.Interfaces;
using MinhasFinancas.Dominio.Entidades;

namespace MinhasFinancas.Api.Fakes;

/// <summary>
/// Repositório em memória de dívidas para uso temporário na API.
/// </summary>
public class DividaRepositorioFake(IContextoAmbiente contextoAmbiente) : IDividaRepositorio
{
    private readonly IContextoAmbiente _contextoAmbiente = contextoAmbiente;
    public List<Divida> Dividas = new();

    public Task Salvar(Divida entidade, CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        entidade.DefinirAmbiente(_contextoAmbiente.AmbienteAtual);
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
        return Task.FromResult(Dividas.FirstOrDefault(d => d.Id == id && d.Ambiente == _contextoAmbiente.AmbienteAtual));
    }

    public Task<List<Divida>> ObterTodos(CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        return Task.FromResult(Dividas.Where(d => d.Ambiente == _contextoAmbiente.AmbienteAtual).ToList());
    }
}
