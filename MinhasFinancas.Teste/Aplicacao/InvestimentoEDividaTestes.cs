using MinhasFinancas.Aplicacao.CasosDeUso.GerenciarDividas;
using MinhasFinancas.Aplicacao.CasosDeUso.GerenciarInvestimentos;
using MinhasFinancas.Dominio.Entidades;
using MinhasFinancas.Testes.Fakes;

namespace MinhasFinancas.Testes.Aplicacao;

/// <summary>
/// Testes de unidade para investimentos (aportes, rendimento e resgates) e amortização de dívidas.
/// </summary>
public class InvestimentoEDividaTestes
{
    [Fact]
    public async Task Deve_Controlar_Aporte_Com_Conta_Rendimento_Separado_E_Resgate()
    {
        var invRepo = new InvestimentoRepositorioFake();
        var contaRepo = new ContaRepositorioFake();
        var unitOfWork = new UnitOfWorkFake();

        var conta = new Conta("Inter Rob", 1000m);
        await contaRepo.Salvar(conta);

        var criar = new CriarInvestimento(invRepo, unitOfWork);
        var inv = await criar.Executar(new CriarInvestimentoRequest(
            Nome: "Mercado pago",
            SaldoInicial: 50m,
            Meta: 1000m,
            DataMeta: new DateTime(2026, 12, 31, 0, 0, 0, DateTimeKind.Utc)
        ));

        var aportar = new RegistrarAporteInvestimento(invRepo, contaRepo, unitOfWork);
        await aportar.Executar(new RegistrarAporteInvestimentoRequest(
            inv.Id, 150m, new DateTime(2026, 3, 1, 0, 0, 0, DateTimeKind.Utc), conta.Id, "Aporte mensal"));

        var atualizarSaldo = new AtualizarSaldoInvestimento(invRepo, unitOfWork);
        await atualizarSaldo.Executar(new AtualizarSaldoInvestimentoRequest(
            inv.Id, 212m, new DateTime(2026, 3, 31, 0, 0, 0, DateTimeKind.Utc), "Rendimento CDI"));

        var resgatar = new ResgatarInvestimento(invRepo, contaRepo, unitOfWork);
        await resgatar.Executar(new ResgatarInvestimentoRequest(
            inv.Id, 20m, new DateTime(2026, 4, 2, 0, 0, 0, DateTimeKind.Utc), null, "Compra direta"));

        var listar = new ListarInvestimentos(invRepo);
        var lista = await listar.Executar();

        Assert.Equal(850m, conta.Saldo);
        Assert.Single(lista);
        Assert.Equal(180m, lista[0].ValorInvestidoLiquido);
        Assert.Equal(192m, lista[0].SaldoAtual);
        Assert.Equal(12m, lista[0].RendimentoAcumulado);
        Assert.Equal(3, lista[0].Movimentacoes.Count);
    }

    [Fact]
    public async Task Deve_Amortizar_Ultima_Parcela_Do_Apartamento_Na_Data_Atual_Registrando_Desconto()
    {
        var dividaRepo = new DividaRepositorioFake();
        var contaRepo = new ContaRepositorioFake();
        var transacaoRepo = new TransacaoRepositorioFake();
        var unitOfWork = new UnitOfWorkFake();

        var conta = new Conta("Inter Rob", 2000m);
        await contaRepo.Salvar(conta);

        var criar = new CriarDivida(dividaRepo, unitOfWork);
        var divida = await criar.Executar(new CriarDividaRequest(
            Nome: "Financiamento AP",
            ValorTotalComJuros: 196653.60m,
            TotalParcelas: 360,
            ValorParcela: 546.26m,
            ValorRealSemJuros: 143879.55m,
            DataInicio: new DateTime(2025, 8, 10, 0, 0, 0, DateTimeKind.Utc),
            DiaVencimento: 10,
            SaldoDevedorRealAtual: 143879.55m
        ));

        var pagarParcela = new PagarParcelaDivida(dividaRepo, contaRepo, transacaoRepo, unitOfWork);
        var dataAmortizacao = new DateTime(2026, 12, 22, 12, 0, 0, DateTimeKind.Utc);

        var parcelaQuitada = await pagarParcela.Executar(new PagarParcelaDividaRequest(
            DividaId: divida.Id,
            NumeroParcela: 360,
            ValorPago: 190m,
            DataPagamento: dataAmortizacao,
            Antecipada: true,
            ContaId: conta.Id
        ));

        var listar = new ListarDividas(dividaRepo);
        var dividas = await listar.Executar();

        Assert.Equal(1810m, conta.Saldo);
        Assert.Equal(360, parcelaQuitada.NumeroParcela);
        Assert.Equal("AmortizadaAntecipadamente", parcelaQuitada.Status);
        Assert.Equal(356.26m, parcelaQuitada.ValorDesconto);
        Assert.Equal(dataAmortizacao, parcelaQuitada.DataPagamento);

        Assert.Equal(52774.05m, dividas[0].JurosTotaisPrevistos);
        Assert.Equal(356.26m, dividas[0].TotalEconomizadoEmDescontos);
        Assert.Equal(190m, dividas[0].TotalJaPago);
        Assert.Single(transacaoRepo.Transacoes);
        Assert.Equal(356.26m, transacaoRepo.Transacoes[0].ValorDesconto!.Valor);
    }
}
