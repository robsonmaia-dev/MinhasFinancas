using MinhasFinancas.Aplicacao.CasosDeUso.ConfirmarEfetivacaoTransacao;
using MinhasFinancas.Aplicacao.CasosDeUso.GerenciarCartoes;
using MinhasFinancas.Aplicacao.CasosDeUso.ObterResumoMensal;
using MinhasFinancas.Aplicacao.CasosDeUso.PagarFaturaCartao;
using MinhasFinancas.Aplicacao.CasosDeUso.RegistrarDespesaNoDebito;
using MinhasFinancas.Aplicacao.CasosDeUso.RegistrarGastoNoCartao;
using MinhasFinancas.Aplicacao.CasosDeUso.RegistrarReceita;
using MinhasFinancas.Dominio.Entidades;
using MinhasFinancas.Dominio.ObjetosValor;
using MinhasFinancas.Testes.Fakes;

namespace MinhasFinancas.Testes.Aplicacao;

/// <summary>
/// Testes de unidade para faturas fechadas de cartão, parcelamento, efetivação e resumo mensal.
/// </summary>
public class FluxoCartaoFaturaFechadaTestes
{
    [Fact]
    public async Task Deve_Parcelar_Compra_No_Cartao_E_Distribuir_Nas_Faturas_Corretas()
    {
        var cartaoRepo = new CartaoRepositorioFake();
        var faturaRepo = new FaturaCartaoRepositorioFake();
        var transacaoRepo = new TransacaoRepositorioFake();
        var unitOfWork = new UnitOfWorkFake();

        var cartao = new CartaoCredito("Inter Rob", 1000m, new DiaMes(3), new DiaMes(10));
        await cartaoRepo.Salvar(cartao);

        var casoDeUso = new RegistrarGastoNoCartao(cartaoRepo, faturaRepo, transacaoRepo, unitOfWork);

        var resposta = await casoDeUso.Executar(new RegistrarGastoNoCartaoRequest(
            Descricao: "Switch",
            Valor: 100m,
            CartaoId: cartao.Id,
            CategoriaId: Guid.NewGuid(),
            Data: new DateTime(2026, 8, 5, 12, 0, 0, DateTimeKind.Utc),
            Parcelas: 3
        ));

        Assert.Equal(3, resposta.TransacoesIds.Count);
        Assert.Equal(3, faturaRepo.Faturas.Count);
        Assert.Equal(1, unitOfWork.QuantidadeCommits);
        Assert.Equal(new[] { (2026, 9, 33.34m), (2026, 10, 33.33m), (2026, 11, 33.33m) },
            faturaRepo.Faturas.Select(f => (f.Ano, f.Mes, f.ValorTotal.Valor)).ToArray());
    }

    [Fact]
    public async Task Deve_Bloquear_Compra_Quando_Soma_Das_Faturas_Em_Aberto_Exceder_Limite()
    {
        var cartaoRepo = new CartaoRepositorioFake();
        var faturaRepo = new FaturaCartaoRepositorioFake();
        var transacaoRepo = new TransacaoRepositorioFake();
        var unitOfWork = new UnitOfWorkFake();

        var cartao = new CartaoCredito("Inter Rob", 500m, new DiaMes(5), new DiaMes(12));
        await cartaoRepo.Salvar(cartao);

        var casoDeUso = new RegistrarGastoNoCartao(cartaoRepo, faturaRepo, transacaoRepo, unitOfWork);

        await casoDeUso.Executar(new RegistrarGastoNoCartaoRequest(
            Descricao: "Parcelado",
            Valor: 400m,
            CartaoId: cartao.Id,
            CategoriaId: Guid.NewGuid(),
            Data: new DateTime(2026, 8, 1, 10, 0, 0, DateTimeKind.Utc),
            Parcelas: 2
        ));

        await Assert.ThrowsAsync<InvalidOperationException>(() =>
            casoDeUso.Executar(new RegistrarGastoNoCartaoRequest(
                Descricao: "Mercado",
                Valor: 150m,
                CartaoId: cartao.Id,
                CategoriaId: Guid.NewGuid(),
                Data: new DateTime(2026, 8, 2, 10, 0, 0, DateTimeKind.Utc)
            )));
    }

    [Fact]
    public async Task Deve_Pagar_Fatura_Debitando_Conta_E_Quitando_Lancamentos()
    {
        var cartaoRepo = new CartaoRepositorioFake();
        var faturaRepo = new FaturaCartaoRepositorioFake();
        var transacaoRepo = new TransacaoRepositorioFake();
        var contaRepo = new ContaRepositorioFake();
        var unitOfWork = new UnitOfWorkFake();

        var conta = new Conta("Inter Rob", 1000m);
        await contaRepo.Salvar(conta);

        var cartao = new CartaoCredito("Inter Rob", 2000m, new DiaMes(3), new DiaMes(10), conta.Id);
        await cartaoRepo.Salvar(cartao);

        var registrarGasto = new RegistrarGastoNoCartao(cartaoRepo, faturaRepo, transacaoRepo, unitOfWork);
        var gasto = await registrarGasto.Executar(new RegistrarGastoNoCartaoRequest(
            Descricao: "Mercado",
            Valor: 250m,
            CartaoId: cartao.Id,
            CategoriaId: Guid.NewGuid(),
            Data: new DateTime(2026, 12, 2, 12, 0, 0, DateTimeKind.Utc)
        ));

        var pagarFatura = new PagarFaturaCartao(faturaRepo, contaRepo, transacaoRepo, unitOfWork);
        await pagarFatura.Executar(new PagarFaturaCartaoRequest(gasto.FaturasAfetadasIds[0], conta.Id));

        Assert.Equal(750m, conta.Saldo);
        Assert.Equal(StatusFatura.Paga, faturaRepo.Faturas[0].Status);
        Assert.Equal(2, unitOfWork.QuantidadeCommits);
        Assert.All(transacaoRepo.Transacoes, t => Assert.True(t.EstaPago));
    }

    [Fact]
    public async Task Deve_Alterar_Limite_Do_Cartao_Diretamente()
    {
        var cartaoRepo = new CartaoRepositorioFake();
        var unitOfWork = new UnitOfWorkFake();
        var cartao = new CartaoCredito("Inter Rob", 2000m);
        await cartaoRepo.Salvar(cartao);

        var alterarLimite = new AlterarLimiteCartao(cartaoRepo, unitOfWork);
        await alterarLimite.Executar(new AlterarLimiteCartaoRequest(cartao.Id, 3500m));

        Assert.Equal(3500m, cartao.Limite.Valor);
        Assert.Equal(1, unitOfWork.QuantidadeCommits);
    }

    [Fact]
    public async Task Deve_Calcular_Resumo_Mensal_Sem_Duplicar_Fatura_E_Com_Patrimonio()
    {
        var contaRepo = new ContaRepositorioFake();
        var cartaoRepo = new CartaoRepositorioFake();
        var faturaRepo = new FaturaCartaoRepositorioFake();
        var transacaoRepo = new TransacaoRepositorioFake();
        var categoriaRepo = new CategoriaRepositorioFake();
        var investimentoRepo = new InvestimentoRepositorioFake();
        var unitOfWork = new UnitOfWorkFake();

        var conta = new Conta("Inter Rob", 4823.25m);
        await contaRepo.Salvar(conta);

        await investimentoRepo.Salvar(new Investimento(new Texto("Cofrinho AP"), new ValorMonetario(184.46m)));

        var categoriaMercado = new Categoria(new Texto("Mercado"), new ValorMonetario(310m));
        await categoriaRepo.Salvar(categoriaMercado);

        var cartao = new CartaoCredito("Cartão de crédito", 5000m, new DiaMes(5), new DiaMes(10));
        await cartaoRepo.Salvar(cartao);

        var registrarDespesa = new RegistrarDespesaNoDebito(contaRepo, transacaoRepo, unitOfWork);
        await registrarDespesa.Executar(new RegistrarDespesaNoDebitoRequest(
            Descricao: "Luz pendente",
            Valor: 243.20m,
            ContaId: conta.Id,
            CategoriaId: Guid.NewGuid(),
            Data: new DateTime(2026, 12, 10, 12, 0, 0, DateTimeKind.Utc),
            EstaPago: false
        ));

        var registrarGastoCartao = new RegistrarGastoNoCartao(cartaoRepo, faturaRepo, transacaoRepo, unitOfWork);
        await registrarGastoCartao.Executar(new RegistrarGastoNoCartaoRequest(
            Descricao: "Compra Mercado",
            Valor: 100m,
            CartaoId: cartao.Id,
            CategoriaId: categoriaMercado.Id,
            Data: new DateTime(2026, 12, 2, 12, 0, 0, DateTimeKind.Utc)
        ));

        var registrarReceita = new RegistrarReceita(contaRepo, transacaoRepo, unitOfWork);
        await registrarReceita.Executar(new RegistrarReceitaRequest(
            Descricao: "Bônus pendente",
            Valor: 500m,
            ContaId: conta.Id,
            Data: new DateTime(2026, 12, 15, 12, 0, 0, DateTimeKind.Utc),
            EstaRecebido: false
        ));

        var confirmar = new ConfirmarEfetivacaoTransacao(transacaoRepo, contaRepo, unitOfWork);
        await confirmar.Executar(new ConfirmarEfetivacaoTransacaoRequest(transacaoRepo.Transacoes[2].Id));

        var obterResumo = new ObterResumoMensal(
            transacaoRepo, contaRepo, cartaoRepo, faturaRepo, categoriaRepo, investimentoRepo);
        var resumo = await obterResumo.Executar(new ObterResumoMensalRequest(12, 2026));

        Assert.Equal(5323.25m, resumo.SaldoTotalContas);
        Assert.Equal(184.46m, resumo.TotalInvestidoReserva);
        Assert.Equal(5407.71m, resumo.PatrimonioTotal);
        Assert.Equal(4980.05m, resumo.SaldoFimDoMesProjetado);
        Assert.Equal(4770.05m, resumo.SaldoFimDoMesComMetas);
    }
}
