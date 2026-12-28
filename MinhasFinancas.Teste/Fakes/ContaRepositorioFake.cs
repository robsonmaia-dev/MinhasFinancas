using MinhasFinancas.Aplicacao.Interfaces;
using MinhasFinancas.Dominio.Entidades;

namespace MinhasFinancas.Testes.Fakes;

/// <summary>
/// Repositório em memória de contas para testes unitários.
/// </summary>
public class ContaRepositorioFake : IContaRepositorio
{
    public List<Conta> Contas = new();

    public Task<Conta?> ObterPorId(Guid id, CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        var conta = Contas.FirstOrDefault(c => c.Id == id);
        return Task.FromResult(conta);
    }

    public Task Atualizar(Conta conta, CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        return Task.CompletedTask;
    }

    public Task Salvar(Conta conta, CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        Contas.Add(conta);
        return Task.CompletedTask;
    }

    public Task<List<Conta>> ObterTodas(CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        return Task.FromResult(Contas.ToList());
    }
}
