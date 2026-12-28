using MinhasFinancas.Aplicacao.Interfaces;
using MinhasFinancas.Dominio.Entidades;

namespace MinhasFinancas.Api.Fakes;

/// <summary>
/// Repositório em memória de despesas recorrentes para uso temporário na API.
/// </summary>
public class DespesaRecorrenteRepositorioFake(IContextoAmbiente contextoAmbiente) : IDespesaRecorrenteRepositorio
{
    private readonly IContextoAmbiente _contextoAmbiente = contextoAmbiente;
    public List<DespesaRecorrente> Recorrentes = new();

    public Task Salvar(DespesaRecorrente entidade, CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        entidade.DefinirAmbiente(_contextoAmbiente.AmbienteAtual);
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
        return Task.FromResult(Recorrentes.FirstOrDefault(r => r.Id == id && r.Ambiente == _contextoAmbiente.AmbienteAtual));
    }

    public Task<List<DespesaRecorrente>> ObterAtivas(CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        return Task.FromResult(Recorrentes.Where(r => r.Ambiente == _contextoAmbiente.AmbienteAtual && r.Ativa).ToList());
    }

    public Task<List<DespesaRecorrente>> ObterTodos(CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        return Task.FromResult(Recorrentes.Where(r => r.Ambiente == _contextoAmbiente.AmbienteAtual).ToList());
    }
}
