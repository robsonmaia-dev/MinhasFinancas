using MinhasFinancas.Aplicacao.Interfaces;
using MinhasFinancas.Dominio.Entidades;

namespace MinhasFinancas.Testes.Fakes;

/// <summary>
/// Repositório em memória de despesas recorrentes para testes unitários.
/// </summary>
public class DespesaRecorrenteRepositorioFake : IDespesaRecorrenteRepositorio
{
    public List<DespesaRecorrente> Recorrentes = new();

    public Task Salvar(DespesaRecorrente entidade, CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        Recorrentes.Add(entidade);
        return Task.CompletedTask;
    }

    public Task Atualizar(DespesaRecorrente entidade, CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        return Task.CompletedTask;
    }

    public Task<DespesaRecorrente?> ObterPorId(Guid id, CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        return Task.FromResult(Recorrentes.FirstOrDefault(r => r.Id == id));
    }

    public Task<List<DespesaRecorrente>> ObterAtivas(CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        return Task.FromResult(Recorrentes.Where(r => r.Ativa).ToList());
    }

    public Task<List<DespesaRecorrente>> ObterTodos(CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        return Task.FromResult(Recorrentes.ToList());
    }
}
