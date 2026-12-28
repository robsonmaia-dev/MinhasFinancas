using MinhasFinancas.Aplicacao.Interfaces;
using MinhasFinancas.Dominio.Entidades;

namespace MinhasFinancas.Testes.Fakes;

/// <summary>
/// Repositório em memória de faturas de cartão para testes unitários.
/// </summary>
public class FaturaCartaoRepositorioFake : IFaturaCartaoRepositorio
{
    public List<FaturaCartao> Faturas = new();

    public Task Salvar(FaturaCartao fatura, CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        Faturas.Add(fatura);
        return Task.CompletedTask;
    }

    public Task Atualizar(FaturaCartao fatura, CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        return Task.CompletedTask;
    }

    public Task<FaturaCartao?> ObterPorId(Guid id, CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        return Task.FromResult(Faturas.FirstOrDefault(f => f.Id == id));
    }

    public Task<FaturaCartao?> ObterPorCompetencia(Guid cartaoId, int ano, int mes, CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        return Task.FromResult(Faturas.FirstOrDefault(f => f.CartaoId == cartaoId && f.Ano == ano && f.Mes == mes));
    }

    public Task<List<FaturaCartao>> ObterEmAbertoPorCartao(Guid cartaoId, CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        return Task.FromResult(Faturas.Where(f => f.CartaoId == cartaoId && f.Status != StatusFatura.Paga).ToList());
    }

    public Task<List<FaturaCartao>> ObterPorCartao(Guid cartaoId, CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        return Task.FromResult(Faturas.Where(f => f.CartaoId == cartaoId).ToList());
    }

    public Task<List<FaturaCartao>> ObterPorVencimentoNoMes(int ano, int mes, CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        return Task.FromResult(Faturas.Where(f => f.DataVencimento.Year == ano && f.DataVencimento.Month == mes).ToList());
    }

    public Task<List<FaturaCartao>> ObterTodas(CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        return Task.FromResult(Faturas.ToList());
    }
}
