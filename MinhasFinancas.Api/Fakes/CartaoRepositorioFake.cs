using MinhasFinancas.Aplicacao.Interfaces;
using MinhasFinancas.Dominio.Entidades;

namespace MinhasFinancas.Api.Fakes;

/// <summary>
/// Repositório em memória de cartões para uso temporário na API com suporte a ambiente.
/// </summary>
public class CartaoRepositorioFake(IContextoAmbiente contextoAmbiente) : ICartaoRepositorio
{
    private readonly IContextoAmbiente _contextoAmbiente = contextoAmbiente;
    public List<CartaoCredito> Cartoes = new();

    public Task Salvar(CartaoCredito cartao, CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        cartao.DefinirAmbiente(_contextoAmbiente.AmbienteAtual);
        Cartoes.Add(cartao);
        return Task.CompletedTask;
    }

    public Task Atualizar(CartaoCredito cartao, CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        return Task.CompletedTask;
    }

    public Task<CartaoCredito?> ObterPorId(Guid id, CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        var cartao = Cartoes.FirstOrDefault(c => c.Id == id && c.Ambiente == _contextoAmbiente.AmbienteAtual);
        return Task.FromResult(cartao);
    }

    public Task<List<CartaoCredito>> ObterTodos(CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        return Task.FromResult(Cartoes.Where(c => c.Ambiente == _contextoAmbiente.AmbienteAtual).ToList());
    }
}
