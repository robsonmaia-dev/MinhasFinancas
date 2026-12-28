using MinhasFinancas.Aplicacao.Interfaces;
using MinhasFinancas.Dominio.Entidades;

namespace MinhasFinancas.Api.Fakes;

/// <summary>
/// Implementação em memória para clonar os dados de Produção para Homologação nos repositórios Fakes.
/// </summary>
public class ServicoClonagemAmbienteFake(
    IContaRepositorio contaRepo,
    ICartaoRepositorio cartaoRepo,
    IFaturaCartaoRepositorio faturaRepo,
    ICategoriaRepositorio categoriaRepo,
    ITransacaoRepositorio transacaoRepo,
    ITransferenciaRepositorio transferenciaRepo,
    IDespesaRecorrenteRepositorio recorrenteRepo,
    IInvestimentoRepositorio investimentoRepo,
    IDividaRepositorio dividaRepo) : IServicoClonagemAmbiente
{
    private readonly ContaRepositorioFake _contas = (ContaRepositorioFake)contaRepo;
    private readonly CartaoRepositorioFake _cartoes = (CartaoRepositorioFake)cartaoRepo;
    private readonly FaturaCartaoRepositorioFake _faturas = (FaturaCartaoRepositorioFake)faturaRepo;
    private readonly CategoriaRepositorioFake _categorias = (CategoriaRepositorioFake)categoriaRepo;
    private readonly TransacaoRepositorioFake _transacoes = (TransacaoRepositorioFake)transacaoRepo;
    private readonly TransferenciaRepositorioFake _transferencias = (TransferenciaRepositorioFake)transferenciaRepo;
    private readonly DespesaRecorrenteRepositorioFake _recorrentes = (DespesaRecorrenteRepositorioFake)recorrenteRepo;
    private readonly InvestimentoRepositorioFake _investimentos = (InvestimentoRepositorioFake)investimentoRepo;
    private readonly DividaRepositorioFake _dividas = (DividaRepositorioFake)dividaRepo;

    public Task<ClonagemAmbienteResultado> ClonarProducaoParaHomologacaoAsync(CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();

        _contas.Contas.RemoveAll(x => x.Ambiente == TipoAmbiente.Homologacao);
        _cartoes.Cartoes.RemoveAll(x => x.Ambiente == TipoAmbiente.Homologacao);
        _faturas.Faturas.RemoveAll(x => x.Ambiente == TipoAmbiente.Homologacao);
        _categorias.Categorias.RemoveAll(x => x.Ambiente == TipoAmbiente.Homologacao);
        _transacoes.Transacoes.RemoveAll(x => x.Ambiente == TipoAmbiente.Homologacao);
        _transferencias.Transferencias.RemoveAll(x => x.Ambiente == TipoAmbiente.Homologacao);
        _recorrentes.Recorrentes.RemoveAll(x => x.Ambiente == TipoAmbiente.Homologacao);
        _investimentos.Movimentacoes.RemoveAll(x => x.Ambiente == TipoAmbiente.Homologacao);
        _investimentos.Investimentos.RemoveAll(x => x.Ambiente == TipoAmbiente.Homologacao);
        _dividas.Dividas.RemoveAll(x => x.Ambiente == TipoAmbiente.Homologacao);

        var contasProd = _contas.Contas.Where(x => x.Ambiente == TipoAmbiente.Producao).ToList();
        var categoriasProd = _categorias.Categorias.Where(x => x.Ambiente == TipoAmbiente.Producao).ToList();
        var cartoesProd = _cartoes.Cartoes.Where(x => x.Ambiente == TipoAmbiente.Producao).ToList();
        var faturasProd = _faturas.Faturas.Where(x => x.Ambiente == TipoAmbiente.Producao).ToList();
        var recorrentesProd = _recorrentes.Recorrentes.Where(x => x.Ambiente == TipoAmbiente.Producao).ToList();
        var transacoesProd = _transacoes.Transacoes.Where(x => x.Ambiente == TipoAmbiente.Producao).ToList();
        var transferenciasProd = _transferencias.Transferencias.Where(x => x.Ambiente == TipoAmbiente.Producao).ToList();
        var investimentosProd = _investimentos.Investimentos.Where(x => x.Ambiente == TipoAmbiente.Producao).ToList();
        var aportesProd = _investimentos.Movimentacoes.Where(x => x.Ambiente == TipoAmbiente.Producao).ToList();
        var dividasProd = _dividas.Dividas.Where(x => x.Ambiente == TipoAmbiente.Producao).ToList();

        var mapaContas = contasProd.ToDictionary(x => x.Id, _ => Guid.NewGuid());
        var mapaCategorias = categoriasProd.ToDictionary(x => x.Id, _ => Guid.NewGuid());
        var mapaCartoes = cartoesProd.ToDictionary(x => x.Id, _ => Guid.NewGuid());
        var mapaFaturas = faturasProd.ToDictionary(x => x.Id, _ => Guid.NewGuid());
        var mapaRecorrentes = recorrentesProd.ToDictionary(x => x.Id, _ => Guid.NewGuid());
        var mapaInvestimentos = investimentosProd.ToDictionary(x => x.Id, _ => Guid.NewGuid());
        var mapaTransacoes = transacoesProd.ToDictionary(x => x.Id, _ => Guid.NewGuid());
        var mapaGrupos = transacoesProd
            .Where(t => t.GrupoParcelamentoId.HasValue)
            .Select(t => t.GrupoParcelamentoId!.Value)
            .Distinct()
            .ToDictionary(id => id, _ => Guid.NewGuid());

        Guid? MapearOpcional(Guid? antigo, Dictionary<Guid, Guid> mapa) =>
            antigo.HasValue && mapa.TryGetValue(antigo.Value, out var novo) ? novo : null;

        _contas.Contas.AddRange(contasProd.Select(c => c.ClonarParaAmbiente(TipoAmbiente.Homologacao, mapaContas[c.Id])));
        _categorias.Categorias.AddRange(categoriasProd.Select(c => c.ClonarParaAmbiente(TipoAmbiente.Homologacao, mapaCategorias[c.Id])));
        _cartoes.Cartoes.AddRange(cartoesProd.Select(c => c.ClonarParaAmbiente(
            TipoAmbiente.Homologacao,
            mapaCartoes[c.Id],
            MapearOpcional(c.ContaPagamentoPadraoId, mapaContas))));
        _faturas.Faturas.AddRange(faturasProd.Select(f => f.ClonarParaAmbiente(
            TipoAmbiente.Homologacao,
            mapaFaturas[f.Id],
            mapaCartoes[f.CartaoId],
            MapearOpcional(f.ContaPagamentoId, mapaContas))));
        _recorrentes.Recorrentes.AddRange(recorrentesProd.Select(r => r.ClonarParaAmbiente(
            TipoAmbiente.Homologacao,
            mapaRecorrentes[r.Id],
            mapaCategorias.TryGetValue(r.CategoriaId, out var catId) ? catId : r.CategoriaId,
            MapearOpcional(r.ContaPadraoId, mapaContas),
            MapearOpcional(r.CartaoPadraoId, mapaCartoes))));
        _transacoes.Transacoes.AddRange(transacoesProd.Select(t => t.ClonarParaAmbiente(
            TipoAmbiente.Homologacao,
            mapaTransacoes[t.Id],
            MapearOpcional(t.ContaId, mapaContas),
            MapearOpcional(t.CartaoId, mapaCartoes),
            MapearOpcional(t.CategoriaId, mapaCategorias),
            MapearOpcional(t.FaturaId, mapaFaturas),
            MapearOpcional(t.GrupoParcelamentoId, mapaGrupos),
            MapearOpcional(t.DespesaRecorrenteId, mapaRecorrentes))));
        _transferencias.Transferencias.AddRange(transferenciasProd.Select(t => t.ClonarParaAmbiente(
            TipoAmbiente.Homologacao,
            Guid.NewGuid(),
            mapaContas[t.ContaOrigemId],
            mapaContas[t.ContaDestinoId])));
        _investimentos.Investimentos.AddRange(investimentosProd.Select(i => i.ClonarParaAmbiente(TipoAmbiente.Homologacao, mapaInvestimentos[i.Id])));
        _investimentos.Movimentacoes.AddRange(aportesProd.Select(a => a.ClonarParaAmbiente(
            TipoAmbiente.Homologacao,
            Guid.NewGuid(),
            mapaInvestimentos[a.InvestimentoId],
            MapearOpcional(a.ContaId, mapaContas))));
        _dividas.Dividas.AddRange(dividasProd.Select(d => d.ClonarParaAmbiente(
            TipoAmbiente.Homologacao,
            Guid.NewGuid(),
            _ => Guid.NewGuid(),
            txId => MapearOpcional(txId, mapaTransacoes))));

        return Task.FromResult(new ClonagemAmbienteResultado(
            ContasClonadas: contasProd.Count,
            CartoesClonados: cartoesProd.Count,
            FaturasClonadas: faturasProd.Count,
            CategoriasClonadas: categoriasProd.Count,
            TransacoesClonadas: transacoesProd.Count,
            TransferenciasClonadas: transferenciasProd.Count,
            RecorrentesClonadas: recorrentesProd.Count,
            InvestimentosClonados: investimentosProd.Count,
            DividasClonadas: dividasProd.Count
        ));
    }
}
