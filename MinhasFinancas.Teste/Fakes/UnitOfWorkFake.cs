using MinhasFinancas.Aplicacao.Interfaces;

namespace MinhasFinancas.Testes.Fakes;

/// <summary>
/// Unidade de trabalho em memória para verificação de confirmação atômica em testes.
/// </summary>
public class UnitOfWorkFake : IUnitOfWork
{
    public int QuantidadeCommits { get; private set; }

    public Task<int> SalvarAlteracoesAsync(CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        QuantidadeCommits++;
        return Task.FromResult(1);
    }
}
