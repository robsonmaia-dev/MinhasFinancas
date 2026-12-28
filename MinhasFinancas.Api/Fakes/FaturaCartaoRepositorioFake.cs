using MinhasFinancas.Aplicacao.Interfaces;
using MinhasFinancas.Dominio.Entidades;

namespace MinhasFinancas.Api.Fakes;

/// <summary>
/// Repositório em memória de faturas para uso temporário na API com suporte a ambiente.
/// </summary>
public class FaturaCartaoRepositorioFake(IContextoAmbiente contextoAmbiente) : IFaturaCartaoRepositorio
{
    private readonly IContextoAmbiente _contextoAmbiente = contextoAmbiente;
    public List<FaturaCartao> Faturas = new();

    public Task Salvar(FaturaCartao fatura, CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        fatura.DefinirAmbiente(_contextoAmbiente.AmbienteAtual);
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
        return Task.FromResult(Faturas.FirstOrDefault(f => f.Id == id && f.Ambiente == _contextoAmbiente.AmbienteAtual));
    }

    public Task<FaturaCartao?> ObterPorCompetencia(Guid cartaoId, int ano, int mes, CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        var fatura = Faturas.FirstOrDefault(f =>
            f.CartaoId == cartaoId && f.Ano == ano && f.Mes == mes && f.Ambiente == _contextoAmbiente.AmbienteAtual);
        return Task.FromResult(fatura);
    }

    public Task<List<FaturaCartao>> ObterEmAbertoPorCartao(Guid cartaoId, CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        var lista = Faturas
            .Where(f => f.CartaoId == cartaoId && f.Status != StatusFatura.Paga && f.Ambiente == _contextoAmbiente.AmbienteAtual)
            .ToList();
        return Task.FromResult(lista);
    }

    public Task<List<FaturaCartao>> ObterPorCartao(Guid cartaoId, CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        var lista = Faturas.Where(f => f.CartaoId == cartaoId && f.Ambiente == _contextoAmbiente.AmbienteAtual).ToList();
        return Task.FromResult(lista);
    }

    public Task<List<FaturaCartao>> ObterPorVencimentoNoMes(int ano, int mes, CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        var lista = Faturas
            .Where(f => f.DataVencimento.Year == ano && f.DataVencimento.Month == mes && f.Ambiente == _contextoAmbiente.AmbienteAtual)
            .ToList();
        return Task.FromResult(lista);
    }

    public Task<List<FaturaCartao>> ObterTodas(CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        return Task.FromResult(Faturas.Where(f => f.Ambiente == _contextoAmbiente.AmbienteAtual).ToList());
    }
}
