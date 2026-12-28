using MinhasFinancas.Aplicacao.Interfaces;
using MinhasFinancas.Dominio.Entidades;

namespace MinhasFinancas.Testes.Fakes;

/// <summary>
/// Repositório em memória de cartões de crédito para testes unitários.
/// </summary>
public class CartaoRepositorioFake : ICartaoRepositorio
{
    public List<CartaoCredito> Cartoes = new();

    public Task Salvar(CartaoCredito cartao, CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        Cartoes.Add(cartao);
        return Task.CompletedTask;
    }

    public Task<CartaoCredito?> ObterPorId(Guid id, CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        return Task.FromResult(Cartoes.FirstOrDefault(c => c.Id == id));
    }

    public Task<List<CartaoCredito>> ObterTodos(CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        return Task.FromResult(Cartoes.ToList());
    }

    public Task Atualizar(CartaoCredito cartao, CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        return Task.CompletedTask;
    }
}
