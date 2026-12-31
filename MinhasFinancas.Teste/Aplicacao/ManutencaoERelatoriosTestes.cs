using MinhasFinancas.Aplicacao.CasosDeUso.GerenciarContas;
using MinhasFinancas.Aplicacao.CasosDeUso.GerenciarDespesasRecorrentes;
using MinhasFinancas.Aplicacao.CasosDeUso.GerenciarDividas;
using MinhasFinancas.Aplicacao.CasosDeUso.GerenciarFaturas;
using MinhasFinancas.Aplicacao.CasosDeUso.GerenciarTransacoes;
using MinhasFinancas.Aplicacao.CasosDeUso.ListarFaturasCartao;
using MinhasFinancas.Aplicacao.CasosDeUso.PagarFaturaCartao;
using MinhasFinancas.Aplicacao.CasosDeUso.RealizarTransferencia;
using MinhasFinancas.Aplicacao.CasosDeUso.RegistrarDespesaNoDebito;
using MinhasFinancas.Aplicacao.CasosDeUso.RegistrarGastoNoCartao;
using MinhasFinancas.Aplicacao.CasosDeUso.Relatorios;
using MinhasFinancas.Dominio.Entidades;
using MinhasFinancas.Dominio.ObjetosValor;
using MinhasFinancas.Testes.Fakes;

namespace MinhasFinancas.Testes.Aplicacao;

/// <summary>
/// Testes de unidade para manutenção (edição, exclusão, estorno, ajuste, edição futura) e relatórios.
/// </summary>
public class ManutencaoERelatoriosTestes
{
    [Fact]
    public async Task Deve_Editar_Despesa_Paga_Recalculando_Saldos_Entre_Contas()
    {
        var contaRepo = new ContaRepositorioFake();
        var transacaoRepo = new TransacaoRepositorioFake();
        var faturaRepo = new FaturaCartaoRepositorioFake();
        var recorrenteRepo = new DespesaRecorrenteRepositorioFake();
        var unitOfWork = new UnitOfWorkFake();

        var contaA = new Conta("Inter Rob", 500m);
        var contaB = new Conta("Reserva", 300m);
        await contaRepo.Salvar(contaA);
        await contaRepo.Salvar(contaB);

        var registrar = new RegistrarDespesaNoDebito(contaRepo, transacaoRepo, unitOfWork);
        var txId = await registrar.Executar(new RegistrarDespesaNoDebitoRequest(
            "Mercado", 100m, contaA.Id, Guid.NewGuid(), new DateTime(2026, 5, 10, 12, 0, 0, DateTimeKind.Utc)));

        var editar = new EditarTransacao(transacaoRepo, contaRepo, faturaRepo, recorrenteRepo, unitOfWork);
        await editar.Executar(new EditarTransacaoRequest(
            txId, "Mercado Corrigido", 120m, new DateTime(2026, 5, 10, 12, 0, 0, DateTimeKind.Utc), contaB.Id, null));

        Assert.Equal(500m, contaA.Saldo);
        Assert.Equal(180m, contaB.Saldo);
        Assert.Equal("Mercado Corrigido", transacaoRepo.Transacoes[0].Descricao.Valor);
    }

    [Fact]
    public async Task Deve_Editar_Por_Quantidade_De_Meses_Frente_Preservando_Sufixo_E_Passado()
    {
        var recorrenteRepo = new DespesaRecorrenteRepositorioFake();
        var transacaoRepo = new TransacaoRepositorioFake();
        var cartaoRepo = new CartaoRepositorioFake();
        var faturaRepo = new FaturaCartaoRepositorioFake();
        var contaRepo = new ContaRepositorioFake();
        var unitOfWork = new UnitOfWorkFake();

        var conta = new Conta("Caixa AP", 5000m);
        await contaRepo.Salvar(conta);

        var criar = new CriarDespesaRecorrente(recorrenteRepo, unitOfWork);
        var rec = await criar.Executar(new CriarDespesaRecorrenteRequest(
            "Financiamento AP", 549.30m, 10, Guid.NewGuid(), conta.Id, MetodoPagamento.Debito, null, 360, 2026, 1));

        var gerar = new GerarDespesasDoMes(recorrenteRepo, transacaoRepo, cartaoRepo, faturaRepo, unitOfWork);
        await gerar.Executar(new GerarDespesasDoMesRequest(1, 2026));
        await gerar.Executar(new GerarDespesasDoMesRequest(2, 2026));
        await gerar.Executar(new GerarDespesasDoMesRequest(3, 2026));
        await gerar.Executar(new GerarDespesasDoMesRequest(4, 2026));

        var editar = new EditarTransacao(transacaoRepo, contaRepo, faturaRepo, recorrenteRepo, unitOfWork);
        int qtd = await editar.Executar(new EditarTransacaoRequest(
            transacaoRepo.Transacoes[1].Id,
            "Financiamento AP FGTS",
            450m,
            transacaoRepo.Transacoes[1].Data,
            conta.Id,
            null,
            AplicarAosFuturos: true,
            QuantidadeMesesFrente: 2));

        Assert.Equal(2, qtd);
        Assert.Equal(549.30m, transacaoRepo.Transacoes[0].Valor.Valor);
        Assert.Equal(450m, transacaoRepo.Transacoes[1].Valor.Valor);
        Assert.Equal(450m, transacaoRepo.Transacoes[2].Valor.Valor);
        Assert.Equal("Financiamento AP FGTS (3/360)", transacaoRepo.Transacoes[2].Descricao.Valor);
        Assert.Equal(549.30m, transacaoRepo.Transacoes[3].Valor.Valor);
        Assert.Equal(549.30m, recorrenteRepo.Recorrentes.First(r => r.Id == rec.Id).ValorEstimado.Valor);
    }

    [Fact]
    public async Task Deve_Atualizar_Tambem_DespesaRecorrente_Quando_Editar_Todos_Os_Meses_Futuros()
    {
        var recorrenteRepo = new DespesaRecorrenteRepositorioFake();
        var transacaoRepo = new TransacaoRepositorioFake();
        var cartaoRepo = new CartaoRepositorioFake();
        var faturaRepo = new FaturaCartaoRepositorioFake();
        var contaRepo = new ContaRepositorioFake();
        var unitOfWork = new UnitOfWorkFake();

        var conta = new Conta("Inter Rob", 2000m);
        await contaRepo.Salvar(conta);

        var criar = new CriarDespesaRecorrente(recorrenteRepo, unitOfWork);
        var rec = await criar.Executar(new CriarDespesaRecorrenteRequest(
            "Internet", 99m, 20, Guid.NewGuid(), conta.Id, MetodoPagamento.Debito));

        var gerar = new GerarDespesasDoMes(recorrenteRepo, transacaoRepo, cartaoRepo, faturaRepo, unitOfWork);
        await gerar.Executar(new GerarDespesasDoMesRequest(8, 2027));
        await gerar.Executar(new GerarDespesasDoMesRequest(9, 2027));

        var editar = new EditarTransacao(transacaoRepo, contaRepo, faturaRepo, recorrenteRepo, unitOfWork);
        int qtd = await editar.Executar(new EditarTransacaoRequest(
            transacaoRepo.Transacoes[0].Id,
            "Internet Fibra",
            119.90m,
            transacaoRepo.Transacoes[0].Data,
            conta.Id,
            null,
            AplicarAosFuturos: true,
            QuantidadeMesesFrente: null));

        Assert.Equal(2, qtd);
        Assert.All(transacaoRepo.Transacoes, t => Assert.Equal(119.90m, t.Valor.Valor));
        Assert.Equal(119.90m, recorrenteRepo.Recorrentes.First(r => r.Id == rec.Id).ValorEstimado.Valor);
        Assert.Equal("Internet Fibra", recorrenteRepo.Recorrentes.First(r => r.Id == rec.Id).Descricao.Valor);
    }

    [Fact]
    public async Task Deve_Preservar_Parcela_Paga_E_Excluir_Somente_Parcelas_Em_Aberto()
    {
        var cartaoRepo = new CartaoRepositorioFake();
        var faturaRepo = new FaturaCartaoRepositorioFake();
        var transacaoRepo = new TransacaoRepositorioFake();
        var contaRepo = new ContaRepositorioFake();
        var unitOfWork = new UnitOfWorkFake();

        var conta = new Conta("Inter Rob", 1000m);
        await contaRepo.Salvar(conta);

        var cartao = new CartaoCredito("Inter", 3000m, new DiaMes(5), new DiaMes(10));
        await cartaoRepo.Salvar(cartao);

        var registrarGasto = new RegistrarGastoNoCartao(cartaoRepo, faturaRepo, transacaoRepo, unitOfWork);
        var gasto = await registrarGasto.Executar(new RegistrarGastoNoCartaoRequest(
            "Geladeira", 300m, cartao.Id, Guid.NewGuid(), new DateTime(2026, 1, 2, 12, 0, 0, DateTimeKind.Utc), Parcelas: 3));

        var pagarFatura = new PagarFaturaCartao(faturaRepo, contaRepo, transacaoRepo, unitOfWork);
        await pagarFatura.Executar(new PagarFaturaCartaoRequest(gasto.FaturasAfetadasIds[0], conta.Id));

        var excluir = new ExcluirTransacao(transacaoRepo, contaRepo, faturaRepo, unitOfWork);
        var resultado = await excluir.Executar(new ExcluirTransacaoRequest(gasto.TransacoesIds[1], ExcluirTodasParcelasEmAberto: true));

        Assert.Equal(2, resultado.QuantidadeExcluida);
        Assert.Equal(1, resultado.QuantidadePreservadaPorFaturaPaga);
        Assert.Single(transacaoRepo.Transacoes);
        Assert.Equal(100m, faturaRepo.Faturas[0].ValorTotal.Valor);
        Assert.Equal(0m, faturaRepo.Faturas[1].ValorTotal.Valor);
        Assert.Equal(0m, faturaRepo.Faturas[2].ValorTotal.Valor);
    }

    [Fact]
    public async Task Deve_Estornar_Pagamento_De_Fatura_Devolvendo_Saldo_Para_Conta()
    {
        var cartaoRepo = new CartaoRepositorioFake();
        var faturaRepo = new FaturaCartaoRepositorioFake();
        var transacaoRepo = new TransacaoRepositorioFake();
        var contaRepo = new ContaRepositorioFake();
        var unitOfWork = new UnitOfWorkFake();

        var conta = new Conta("Inter Rob", 1000m);
        await contaRepo.Salvar(conta);

        var cartao = new CartaoCredito("Inter", 2000m, new DiaMes(3), new DiaMes(10));
        await cartaoRepo.Salvar(cartao);

        var registrarGasto = new RegistrarGastoNoCartao(cartaoRepo, faturaRepo, transacaoRepo, unitOfWork);
        var gasto = await registrarGasto.Executar(new RegistrarGastoNoCartaoRequest(
            "Farmácia", 150m, cartao.Id, Guid.NewGuid(), new DateTime(2026, 6, 2, 12, 0, 0, DateTimeKind.Utc)));

        var pagarFatura = new PagarFaturaCartao(faturaRepo, contaRepo, transacaoRepo, unitOfWork);
        await pagarFatura.Executar(new PagarFaturaCartaoRequest(gasto.FaturasAfetadasIds[0], conta.Id));

        var estornar = new EstornarPagamentoFaturaCartao(faturaRepo, contaRepo, transacaoRepo, unitOfWork);
        await estornar.Executar(gasto.FaturasAfetadasIds[0]);

        Assert.Equal(1000m, conta.Saldo);
        Assert.Equal(StatusFatura.Fechada, faturaRepo.Faturas[0].Status);
        Assert.False(transacaoRepo.Transacoes[0].EstaPago);
    }

    [Fact]
    public async Task Deve_Ajustar_Saldo_Da_Conta_Com_Transacao_De_Ajuste_E_Permitir_Exclusao()
    {
        var contaRepo = new ContaRepositorioFake();
        var transacaoRepo = new TransacaoRepositorioFake();
        var faturaRepo = new FaturaCartaoRepositorioFake();
        var unitOfWork = new UnitOfWorkFake();

        var conta = new Conta("Investimento", 100m);
        await contaRepo.Salvar(conta);

        var ajustar = new AjustarSaldoConta(contaRepo, transacaoRepo, unitOfWork);
        var ajuste = await ajustar.Executar(new AjustarSaldoContaRequest(
            conta.Id, 102.39m, "Ajuste rendimento centavos", new DateTime(2026, 4, 30, 12, 0, 0, DateTimeKind.Utc)));

        Assert.Equal(102.39m, conta.Saldo);
        Assert.Equal(2.39m, ajuste.DiferencaAplicada);
        Assert.Equal(TipoTransacao.Ajuste, transacaoRepo.Transacoes[0].Tipo);

        var excluir = new ExcluirTransacao(transacaoRepo, contaRepo, faturaRepo, unitOfWork);
        await excluir.Executar(new ExcluirTransacaoRequest(ajuste.TransacaoAjusteId!.Value));

        Assert.Equal(100m, conta.Saldo);
        Assert.Empty(transacaoRepo.Transacoes);
    }

    [Fact]
    public async Task Deve_Estornar_E_Excluir_Transferencia()
    {
        var contaRepo = new ContaRepositorioFake();
        var transfRepo = new TransferenciaRepositorioFake();
        var unitOfWork = new UnitOfWorkFake();

        var origem = new Conta("Inter Rob", 1000m);
        var destino = new Conta("Reserva", 200m);
        await contaRepo.Salvar(origem);
        await contaRepo.Salvar(destino);

        var realizar = new RealizarTransferencia(contaRepo, transfRepo, unitOfWork);
        var transfId = await realizar.Executar(new RealizarTransferenciaRequest(
            "Guardar", 300m, origem.Id, destino.Id, DateTime.UtcNow));

        var excluir = new ExcluirTransferencia(transfRepo, contaRepo, unitOfWork);
        await excluir.Executar(transfId);

        Assert.Equal(1000m, origem.Saldo);
        Assert.Equal(200m, destino.Saldo);
        Assert.Empty(transfRepo.Transferencias);
    }

    [Fact]
    public async Task Deve_Exibir_Parcelado_No_Vencimento_Da_Fatura_E_AVista_Na_Compra()
    {
        var cartaoRepo = new CartaoRepositorioFake();
        var faturaRepo = new FaturaCartaoRepositorioFake();
        var transacaoRepo = new TransacaoRepositorioFake();
        var categoriaRepo = new CategoriaRepositorioFake();
        var unitOfWork = new UnitOfWorkFake();

        var categoriaMercado = new Categoria(new Texto("Mercado"), new ValorMonetario(300m));
        await categoriaRepo.Salvar(categoriaMercado);

        var cartao = new CartaoCredito("Inter", 2000m, new DiaMes(3), new DiaMes(10));
        await cartaoRepo.Salvar(cartao);

        var registrarGasto = new RegistrarGastoNoCartao(cartaoRepo, faturaRepo, transacaoRepo, unitOfWork);

        await registrarGasto.Executar(new RegistrarGastoNoCartaoRequest(
            "Mercado À Vista", 50m, cartao.Id, categoriaMercado.Id, new DateTime(2026, 2, 10, 12, 0, 0, DateTimeKind.Utc), Parcelas: 1));

        await registrarGasto.Executar(new RegistrarGastoNoCartaoRequest(
            "Rancho", 300m, cartao.Id, categoriaMercado.Id, new DateTime(2026, 2, 10, 12, 0, 0, DateTimeKind.Utc), Parcelas: 3));

        var relatorioUseCase = new ObterRelatorioAnual(transacaoRepo, categoriaRepo);
        var relatorio = await relatorioUseCase.Executar(2026, new DateTime(2026, 6, 1, 0, 0, 0, DateTimeKind.Utc));

        var cat = Assert.Single(relatorio.Categorias);
        Assert.Equal(350m, cat.TotalAnual);
        Assert.Equal(50m, cat.ValoresPorMes.First(m => m.Mes == 2).Valor);
        Assert.Equal(100m, cat.ValoresPorMes.First(m => m.Mes == 3).Valor);
        Assert.Equal(100m, cat.ValoresPorMes.First(m => m.Mes == 4).Valor);
        Assert.Equal(100m, cat.ValoresPorMes.First(m => m.Mes == 5).Valor);
    }

    [Fact]
    public async Task Deve_Listar_Faturas_Futuras_Mesmo_Sem_Lancamentos_Quando_Solicitado()
    {
        var cartaoRepo = new CartaoRepositorioFake();
        var faturaRepo = new FaturaCartaoRepositorioFake();
        var transacaoRepo = new TransacaoRepositorioFake();
        var categoriaRepo = new CategoriaRepositorioFake();

        var cartao = new CartaoCredito("Inter", 2000m, new DiaMes(3), new DiaMes(10));
        await cartaoRepo.Salvar(cartao);

        var listar = new ListarFaturasCartao(cartaoRepo, faturaRepo, transacaoRepo, categoriaRepo);
        var faturas = await listar.Executar(new ListarFaturasCartaoRequest(cartao.Id, IncluirFuturasVazias: true, MesesFuturos: 6));

        Assert.Equal(6, faturas.Count);
        Assert.All(faturas, f => Assert.Equal("Aberta", f.Status));
    }

    [Fact]
    public async Task Deve_Gerar_Relatorio_De_Dividas_Com_Descontos_E_Projecao_12_Meses()
    {
        var dividaRepo = new DividaRepositorioFake();
        var contaRepo = new ContaRepositorioFake();
        var transacaoRepo = new TransacaoRepositorioFake();
        var unitOfWork = new UnitOfWorkFake();

        var criar = new CriarDivida(dividaRepo, unitOfWork);
        var divida = await criar.Executar(new CriarDividaRequest(
            Nome: "Carro",
            ValorTotalComJuros: 12000m,
            TotalParcelas: 24,
            ValorParcela: 500m,
            ValorRealSemJuros: 10000m,
            DataInicio: new DateTime(2026, 1, 10, 0, 0, 0, DateTimeKind.Utc),
            DiaVencimento: 10
        ));

        var pagar = new PagarParcelaDivida(dividaRepo, contaRepo, transacaoRepo, unitOfWork);
        await pagar.Executar(new PagarParcelaDividaRequest(
            divida.Id, 24, 300m, new DateTime(2026, 1, 15, 0, 0, 0, DateTimeKind.Utc), Antecipada: true));

        var relatorioUseCase = new ObterRelatorioDividas(dividaRepo);
        var relatorio = await relatorioUseCase.Executar(new DateTime(2026, 1, 15, 0, 0, 0, DateTimeKind.Utc));

        Assert.Equal(1, relatorio.QuantidadeDividas);
        Assert.Equal(2000m, relatorio.TotalJurosPrevistos);
        Assert.Equal(200m, relatorio.TotalEconomizadoEmDescontos);
        Assert.Equal(12, relatorio.ProjecaoProximos12Meses.Count);
        Assert.Equal(500m, relatorio.ProjecaoProximos12Meses[0].ValorTotalPrevisto);
    }
}
