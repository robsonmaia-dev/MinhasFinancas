using MinhasFinancas.Aplicacao.Interfaces;
using MinhasFinancas.Dominio.Entidades;

namespace MinhasFinancas.Api.Fakes;

/// <summary>
/// Repositório em memória de contas para uso temporário na API com suporte a ambiente.
/// </summary>
public class ContaRepositorioFake(IContextoAmbiente contextoAmbiente) : IContaRepositorio
{
    private readonly IContextoAmbiente _contextoAmbiente = contextoAmbiente;
    public List<Conta> Contas = new();

    public Task<Conta?> ObterPorId(Guid id, CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        var conta = Contas.FirstOrDefault(c => c.Id == id && c.Ambiente == _contextoAmbiente.AmbienteAtual);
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
        conta.DefinirAmbiente(_contextoAmbiente.AmbienteAtual);
        Contas.Add(conta);
        return Task.CompletedTask;
    }

    public Task<List<Conta>> ObterTodas(CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        return Task.FromResult(Contas.Where(c => c.Ambiente == _contextoAmbiente.AmbienteAtual).ToList());
    }
}
