using MinhasFinancas.Aplicacao.Interfaces;
using MinhasFinancas.Dominio.Entidades;

namespace MinhasFinancas.Testes.Fakes;

/// <summary>
/// Repositório em memória de transferências para testes unitários.
/// </summary>
public class TransferenciaRepositorioFake : ITransferenciaRepositorio
{
    public List<Transferencia> Transferencias = new();

    public Task Salvar(Transferencia entidade, CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        Transferencias.Add(entidade);
        return Task.CompletedTask;
    }

    public Task<Transferencia?> ObterPorId(Guid id, CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        return Task.FromResult(Transferencias.FirstOrDefault(t => t.Id == id));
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
        return Task.FromResult(Transferencias.ToList());
    }
}
