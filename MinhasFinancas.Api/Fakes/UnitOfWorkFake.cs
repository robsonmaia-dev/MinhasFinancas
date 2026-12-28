using MinhasFinancas.Aplicacao.Interfaces;

namespace MinhasFinancas.Api.Fakes;

/// <summary>
/// Unidade de trabalho em memória para execução da API sem banco configurado.
/// </summary>
public class UnitOfWorkFake : IUnitOfWork
{
    public Task<int> SalvarAlteracoesAsync(CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        return Task.FromResult(0);
    }
}
