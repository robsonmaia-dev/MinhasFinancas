using MinhasFinancas.Aplicacao.Interfaces;
using MinhasFinancas.Dominio.Entidades;

namespace MinhasFinancas.Testes.Fakes;

/// <summary>
/// Repositório em memória de investimentos para testes unitários.
/// </summary>
public class InvestimentoRepositorioFake : IInvestimentoRepositorio
{
    public List<Investimento> Investimentos = new();
    public List<AporteInvestimento> Movimentacoes = new();

    public Task Salvar(Investimento entidade, CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        Investimentos.Add(entidade);
        return Task.CompletedTask;
    }

    public Task Atualizar(Investimento entidade, CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        return Task.CompletedTask;
    }

    public Task Remover(Investimento entidade, CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        Movimentacoes.RemoveAll(m => m.InvestimentoId == entidade.Id);
        Investimentos.Remove(entidade);
        return Task.CompletedTask;
    }

    public Task<Investimento?> ObterPorId(Guid id, CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        return Task.FromResult(Investimentos.FirstOrDefault(i => i.Id == id));
    }

    public Task<List<Investimento>> ObterTodos(CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        return Task.FromResult(Investimentos.ToList());
    }

    public Task SalvarMovimentacao(AporteInvestimento movimentacao, CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        Movimentacoes.Add(movimentacao);
        return Task.CompletedTask;
    }

    public Task<List<AporteInvestimento>> ObterMovimentacoesPorInvestimento(
        Guid investimentoId,
        CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        return Task.FromResult(Movimentacoes.Where(m => m.InvestimentoId == investimentoId).ToList());
    }
}
