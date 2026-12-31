using MinhasFinancas.Aplicacao.Interfaces;
using MinhasFinancas.Dominio.Entidades;

namespace MinhasFinancas.Api.Fakes;

/// <summary>
/// Repositório em memória de investimentos para uso temporário na API.
/// </summary>
public class InvestimentoRepositorioFake(IContextoAmbiente contextoAmbiente) : IInvestimentoRepositorio
{
    private readonly IContextoAmbiente _contextoAmbiente = contextoAmbiente;
    public List<Investimento> Investimentos = new();
    public List<AporteInvestimento> Movimentacoes = new();

    public Task Salvar(Investimento entidade, CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        entidade.DefinirAmbiente(_contextoAmbiente.AmbienteAtual);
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
        return Task.FromResult(Investimentos.FirstOrDefault(i => i.Id == id && i.Ambiente == _contextoAmbiente.AmbienteAtual));
    }

    public Task<List<Investimento>> ObterTodos(CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        return Task.FromResult(Investimentos.Where(i => i.Ambiente == _contextoAmbiente.AmbienteAtual).ToList());
    }

    public Task SalvarMovimentacao(AporteInvestimento movimentacao, CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        movimentacao.DefinirAmbiente(_contextoAmbiente.AmbienteAtual);
        Movimentacoes.Add(movimentacao);
        return Task.CompletedTask;
    }

    public Task<List<AporteInvestimento>> ObterMovimentacoesPorInvestimento(
        Guid investimentoId,
        CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        var lista = Movimentacoes
            .Where(m => m.Ambiente == _contextoAmbiente.AmbienteAtual && m.InvestimentoId == investimentoId)
            .ToList();
        return Task.FromResult(lista);
    }
}
