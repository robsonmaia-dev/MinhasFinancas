using MinhasFinancas.Aplicacao.Interfaces;
using MinhasFinancas.Dominio.Entidades;

namespace MinhasFinancas.Api.Fakes;

/// <summary>
/// Repositório em memória de transferências para uso temporário na API com suporte a ambiente.
/// </summary>
public class TransferenciaRepositorioFake(IContextoAmbiente contextoAmbiente) : ITransferenciaRepositorio
{
    private readonly IContextoAmbiente _contextoAmbiente = contextoAmbiente;
    public List<Transferencia> Transferencias = new();

    public Task Salvar(Transferencia entidade, CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        entidade.DefinirAmbiente(_contextoAmbiente.AmbienteAtual);
        Transferencias.Add(entidade);
        return Task.CompletedTask;
    }

    public Task<Transferencia?> ObterPorId(Guid id, CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        return Task.FromResult(Transferencias.FirstOrDefault(t => t.Id == id && t.Ambiente == _contextoAmbiente.AmbienteAtual));
    }

    public Task Remover(Transferencia entidade, CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        Transferencias.Remove(entidade);
        return Task.CompletedTask;
    }

    public Task<List<Transferencia>> ObterTodos(CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        return Task.FromResult(Transferencias.Where(t => t.Ambiente == _contextoAmbiente.AmbienteAtual).ToList());
    }
}
