using MinhasFinancas.Aplicacao.CasosDeUso.RegistrarDespesaNoDebito;
using MinhasFinancas.Dominio.Entidades;
using MinhasFinancas.Testes.Fakes;

namespace MinhasFinancas.Testes.Aplicacao;

/// <summary>
/// Testes de unidade para o registro de despesas em conta pagas e agendadas.
/// </summary>
public class RegistrarDespesaNoDebitoTestes
{
    [Fact]
    public async Task Deve_Debitar_Da_Conta_E_Salvar_Transacao()
    {
        var contaRepoFake = new ContaRepositorioFake();
        var transacaoRepoFake = new TransacaoRepositorioFake();
        var unitOfWorkFake = new UnitOfWorkFake();

        var minhaConta = new Conta("Inter", 100m);
        await contaRepoFake.Salvar(minhaConta);

        var casoDeUso = new RegistrarDespesaNoDebito(contaRepoFake, transacaoRepoFake, unitOfWorkFake);

        var request = new RegistrarDespesaNoDebitoRequest(
            Descricao: "Padaria",
            Valor: 30m,
            ContaId: minhaConta.Id,
            CategoriaId: Guid.NewGuid(),
            Data: DateTime.Now
        );

        await casoDeUso.Executar(request);

        Assert.Equal(70m, minhaConta.Saldo);
        Assert.Single(transacaoRepoFake.Transacoes);
        Assert.True(transacaoRepoFake.Transacoes[0].EstaPago);
        Assert.Equal(30m, (decimal)transacaoRepoFake.Transacoes[0].Valor);
        Assert.Equal(1, unitOfWorkFake.QuantidadeCommits);
    }

    [Fact]
    public async Task Deve_Agendar_Despesa_Pendente_Sem_Debitar_Da_Conta()
    {
        var contaRepoFake = new ContaRepositorioFake();
        var transacaoRepoFake = new TransacaoRepositorioFake();
        var unitOfWorkFake = new UnitOfWorkFake();

        var minhaConta = new Conta("Inter", 100m);
        await contaRepoFake.Salvar(minhaConta);

        var casoDeUso = new RegistrarDespesaNoDebito(contaRepoFake, transacaoRepoFake, unitOfWorkFake);

        var request = new RegistrarDespesaNoDebitoRequest(
            Descricao: "Conta de Luz",
            Valor: 80m,
            ContaId: minhaConta.Id,
            CategoriaId: Guid.NewGuid(),
            Data: DateTime.UtcNow,
            EstaPago: false
        );

        await casoDeUso.Executar(request);

        Assert.Equal(100m, minhaConta.Saldo);
        Assert.Single(transacaoRepoFake.Transacoes);
        Assert.False(transacaoRepoFake.Transacoes[0].EstaPago);
        Assert.Equal(1, unitOfWorkFake.QuantidadeCommits);
    }

    [Fact]
    public async Task Deve_Lancar_OperationCanceledException_Quando_Token_Cancelado()
    {
        var contaRepoFake = new ContaRepositorioFake();
        var transacaoRepoFake = new TransacaoRepositorioFake();
        var unitOfWorkFake = new UnitOfWorkFake();
        var casoDeUso = new RegistrarDespesaNoDebito(contaRepoFake, transacaoRepoFake, unitOfWorkFake);

        using var cts = new CancellationTokenSource();
        cts.Cancel();

        var request = new RegistrarDespesaNoDebitoRequest(
            Descricao: "Padaria",
            Valor: 10m,
            ContaId: Guid.NewGuid(),
            CategoriaId: Guid.NewGuid(),
            Data: DateTime.UtcNow
        );

        await Assert.ThrowsAsync<OperationCanceledException>(() => casoDeUso.Executar(request, cts.Token));
        Assert.Equal(0, unitOfWorkFake.QuantidadeCommits);
    }
}
