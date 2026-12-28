using MinhasFinancas.Aplicacao.CasosDeUso.GerenciarDespesasRecorrentes;
using MinhasFinancas.Dominio.Entidades;
using MinhasFinancas.Dominio.ObjetosValor;
using MinhasFinancas.Testes.Fakes;

namespace MinhasFinancas.Testes.Aplicacao;

/// <summary>
/// Testes de unidade para cadastro e geração mensal idempotente de despesas recorrentes.
/// </summary>
public class DespesaRecorrenteTestes
{
    [Fact]
    public async Task Deve_Gerar_Despesas_Do_Mes_Sem_Duplicar_E_Lancar_Assinatura_No_Cartao()
    {
        var recorrenteRepo = new DespesaRecorrenteRepositorioFake();
        var transacaoRepo = new TransacaoRepositorioFake();
        var cartaoRepo = new CartaoRepositorioFake();
        var faturaRepo = new FaturaCartaoRepositorioFake();
        var unitOfWork = new UnitOfWorkFake();

        var contaId = Guid.NewGuid();
        var categoriaId = Guid.NewGuid();
        var cartao = new CartaoCredito("Inter Rob", 2000m, new DiaMes(3), new DiaMes(10));
        await cartaoRepo.Salvar(cartao);

        var criar = new CriarDespesaRecorrente(recorrenteRepo, unitOfWork);
        await criar.Executar(new CriarDespesaRecorrenteRequest(
            Descricao: "Financiamento AP",
            ValorEstimado: 546.26m,
            DiaVencimento: 10,
            CategoriaId: categoriaId,
            ContaPadraoId: contaId,
            Metodo: MetodoPagamento.Debito,
            TotalParcelas: 360,
            AnoInicio: 2025,
            MesInicio: 8
        ));

        await criar.Executar(new CriarDespesaRecorrenteRequest(
            Descricao: "Netflix",
            ValorEstimado: 25.90m,
            DiaVencimento: 10,
            CategoriaId: categoriaId,
            Metodo: MetodoPagamento.CartaoCredito,
            CartaoPadraoId: cartao.Id
        ));

        var gerar = new GerarDespesasDoMes(recorrenteRepo, transacaoRepo, cartaoRepo, faturaRepo, unitOfWork);

        var primeiraExecucao = await gerar.Executar(new GerarDespesasDoMesRequest(12, 2026));
        var segundaExecucao = await gerar.Executar(new GerarDespesasDoMesRequest(12, 2026));

        Assert.Equal(2, primeiraExecucao.QuantidadeGerada);
        Assert.Equal(0, primeiraExecucao.QuantidadeIgnoradaPorDuplicidade);
        Assert.Equal(0, segundaExecucao.QuantidadeGerada);
        Assert.Equal(2, segundaExecucao.QuantidadeIgnoradaPorDuplicidade);

        Assert.Contains(transacaoRepo.Transacoes, t => t.Descricao.Valor == "Financiamento AP (17/360)" && !t.EstaPago);
        Assert.Single(faturaRepo.Faturas);
        Assert.Equal(25.90m, faturaRepo.Faturas[0].ValorTotal.Valor);
    }

    [Fact]
    public async Task Nao_Deve_Gerar_Recorrencia_Finita_Apos_Termino_Das_Parcelas()
    {
        var recorrenteRepo = new DespesaRecorrenteRepositorioFake();
        var transacaoRepo = new TransacaoRepositorioFake();
        var cartaoRepo = new CartaoRepositorioFake();
        var faturaRepo = new FaturaCartaoRepositorioFake();
        var unitOfWork = new UnitOfWorkFake();

        var criar = new CriarDespesaRecorrente(recorrenteRepo, unitOfWork);
        await criar.Executar(new CriarDespesaRecorrenteRequest(
            Descricao: "Curso Curto",
            ValorEstimado: 100m,
            DiaVencimento: 5,
            CategoriaId: Guid.NewGuid(),
            ContaPadraoId: Guid.NewGuid(),
            TotalParcelas: 2,
            AnoInicio: 2026,
            MesInicio: 10
        ));

        var gerar = new GerarDespesasDoMes(recorrenteRepo, transacaoRepo, cartaoRepo, faturaRepo, unitOfWork);
        var dez = await gerar.Executar(new GerarDespesasDoMesRequest(12, 2026));

        Assert.Equal(0, dez.QuantidadeGerada);
        Assert.Empty(transacaoRepo.Transacoes);
    }
}
