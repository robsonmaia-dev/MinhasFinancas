using Microsoft.EntityFrameworkCore;
using MinhasFinancas.Aplicacao.Interfaces;
using MinhasFinancas.Dominio.Entidades;
using MinhasFinancas.Infraestrutura.Persistencia;

namespace MinhasFinancas.Infraestrutura.Servicos;

/// <summary>
/// Implementação EF Core transacional para clonar dados de Produção para Homologação.
/// </summary>
public class ServicoClonagemAmbienteEf(AppDbContext context) : IServicoClonagemAmbiente
{
    private readonly AppDbContext _context = context;

    /// <inheritdoc />
    public async Task<ClonagemAmbienteResultado> ClonarProducaoParaHomologacaoAsync(
        CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();

        var estrategia = _context.Database.CreateExecutionStrategy();
        return await estrategia.ExecuteAsync(async () =>
        {
            _context.ChangeTracker.Clear();

            await using var transacaoDb = await _context.Database
                .BeginTransactionAsync(cancellationToken)
                .ConfigureAwait(false);

            await _context.ParcelasDivida.IgnoreQueryFilters().Where(x => x.Ambiente == TipoAmbiente.Homologacao).ExecuteDeleteAsync(cancellationToken).ConfigureAwait(false);
            await _context.AportesInvestimento.IgnoreQueryFilters().Where(x => x.Ambiente == TipoAmbiente.Homologacao).ExecuteDeleteAsync(cancellationToken).ConfigureAwait(false);
            await _context.Transacoes.IgnoreQueryFilters().Where(x => x.Ambiente == TipoAmbiente.Homologacao).ExecuteDeleteAsync(cancellationToken).ConfigureAwait(false);
            await _context.Faturas.IgnoreQueryFilters().Where(x => x.Ambiente == TipoAmbiente.Homologacao).ExecuteDeleteAsync(cancellationToken).ConfigureAwait(false);
            await _context.Transferencias.IgnoreQueryFilters().Where(x => x.Ambiente == TipoAmbiente.Homologacao).ExecuteDeleteAsync(cancellationToken).ConfigureAwait(false);
            await _context.DespesasRecorrentes.IgnoreQueryFilters().Where(x => x.Ambiente == TipoAmbiente.Homologacao).ExecuteDeleteAsync(cancellationToken).ConfigureAwait(false);
            await _context.Dividas.IgnoreQueryFilters().Where(x => x.Ambiente == TipoAmbiente.Homologacao).ExecuteDeleteAsync(cancellationToken).ConfigureAwait(false);
            await _context.Investimentos.IgnoreQueryFilters().Where(x => x.Ambiente == TipoAmbiente.Homologacao).ExecuteDeleteAsync(cancellationToken).ConfigureAwait(false);
            await _context.Cartoes.IgnoreQueryFilters().Where(x => x.Ambiente == TipoAmbiente.Homologacao).ExecuteDeleteAsync(cancellationToken).ConfigureAwait(false);
            await _context.Categorias.IgnoreQueryFilters().Where(x => x.Ambiente == TipoAmbiente.Homologacao).ExecuteDeleteAsync(cancellationToken).ConfigureAwait(false);
            await _context.Contas.IgnoreQueryFilters().Where(x => x.Ambiente == TipoAmbiente.Homologacao).ExecuteDeleteAsync(cancellationToken).ConfigureAwait(false);

            var contasProd = await _context.Contas.IgnoreQueryFilters().AsNoTracking().Where(x => x.Ambiente == TipoAmbiente.Producao).ToListAsync(cancellationToken).ConfigureAwait(false);
            var categoriasProd = await _context.Categorias.IgnoreQueryFilters().AsNoTracking().Where(x => x.Ambiente == TipoAmbiente.Producao).ToListAsync(cancellationToken).ConfigureAwait(false);
            var cartoesProd = await _context.Cartoes.IgnoreQueryFilters().AsNoTracking().Where(x => x.Ambiente == TipoAmbiente.Producao).ToListAsync(cancellationToken).ConfigureAwait(false);
            var faturasProd = await _context.Faturas.IgnoreQueryFilters().AsNoTracking().Where(x => x.Ambiente == TipoAmbiente.Producao).ToListAsync(cancellationToken).ConfigureAwait(false);
            var recorrentesProd = await _context.DespesasRecorrentes.IgnoreQueryFilters().AsNoTracking().Where(x => x.Ambiente == TipoAmbiente.Producao).ToListAsync(cancellationToken).ConfigureAwait(false);
            var transacoesProd = await _context.Transacoes.IgnoreQueryFilters().AsNoTracking().Where(x => x.Ambiente == TipoAmbiente.Producao).ToListAsync(cancellationToken).ConfigureAwait(false);
            var transferenciasProd = await _context.Transferencias.IgnoreQueryFilters().AsNoTracking().Where(x => x.Ambiente == TipoAmbiente.Producao).ToListAsync(cancellationToken).ConfigureAwait(false);
            var investimentosProd = await _context.Investimentos.IgnoreQueryFilters().AsNoTracking().Where(x => x.Ambiente == TipoAmbiente.Producao).ToListAsync(cancellationToken).ConfigureAwait(false);
            var aportesProd = await _context.AportesInvestimento.IgnoreQueryFilters().AsNoTracking().Where(x => x.Ambiente == TipoAmbiente.Producao).ToListAsync(cancellationToken).ConfigureAwait(false);
            var dividasProd = await _context.Dividas.IgnoreQueryFilters().Include(d => d.Parcelas).AsNoTracking().Where(x => x.Ambiente == TipoAmbiente.Producao).ToListAsync(cancellationToken).ConfigureAwait(false);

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

            await _context.Contas.AddRangeAsync(
                contasProd.Select(c => c.ClonarParaAmbiente(TipoAmbiente.Homologacao, mapaContas[c.Id])),
                cancellationToken).ConfigureAwait(false);

            await _context.Categorias.AddRangeAsync(
                categoriasProd.Select(c => c.ClonarParaAmbiente(TipoAmbiente.Homologacao, mapaCategorias[c.Id])),
                cancellationToken).ConfigureAwait(false);

            await _context.Cartoes.AddRangeAsync(
                cartoesProd.Select(c => c.ClonarParaAmbiente(
                    TipoAmbiente.Homologacao,
                    mapaCartoes[c.Id],
                    MapearOpcional(c.ContaPagamentoPadraoId, mapaContas))),
                cancellationToken).ConfigureAwait(false);

            await _context.Faturas.AddRangeAsync(
                faturasProd.Select(f => f.ClonarParaAmbiente(
                    TipoAmbiente.Homologacao,
                    mapaFaturas[f.Id],
                    mapaCartoes[f.CartaoId],
                    MapearOpcional(f.ContaPagamentoId, mapaContas))),
                cancellationToken).ConfigureAwait(false);

            await _context.DespesasRecorrentes.AddRangeAsync(
                recorrentesProd.Select(r => r.ClonarParaAmbiente(
                    TipoAmbiente.Homologacao,
                    mapaRecorrentes[r.Id],
                    mapaCategorias.TryGetValue(r.CategoriaId, out var catId) ? catId : r.CategoriaId,
                    MapearOpcional(r.ContaPadraoId, mapaContas),
                    MapearOpcional(r.CartaoPadraoId, mapaCartoes))),
                cancellationToken).ConfigureAwait(false);

            await _context.Transacoes.AddRangeAsync(
                transacoesProd.Select(t => t.ClonarParaAmbiente(
                    TipoAmbiente.Homologacao,
                    mapaTransacoes[t.Id],
                    MapearOpcional(t.ContaId, mapaContas),
                    MapearOpcional(t.CartaoId, mapaCartoes),
                    MapearOpcional(t.CategoriaId, mapaCategorias),
                    MapearOpcional(t.FaturaId, mapaFaturas),
                    MapearOpcional(t.GrupoParcelamentoId, mapaGrupos),
                    MapearOpcional(t.DespesaRecorrenteId, mapaRecorrentes))),
                cancellationToken).ConfigureAwait(false);

            await _context.Transferencias.AddRangeAsync(
                transferenciasProd.Select(t => t.ClonarParaAmbiente(
                    TipoAmbiente.Homologacao,
                    Guid.NewGuid(),
                    mapaContas[t.ContaOrigemId],
                    mapaContas[t.ContaDestinoId])),
                cancellationToken).ConfigureAwait(false);

            await _context.Investimentos.AddRangeAsync(
                investimentosProd.Select(i => i.ClonarParaAmbiente(TipoAmbiente.Homologacao, mapaInvestimentos[i.Id])),
                cancellationToken).ConfigureAwait(false);

            await _context.AportesInvestimento.AddRangeAsync(
                aportesProd.Select(a => a.ClonarParaAmbiente(
                    TipoAmbiente.Homologacao,
                    Guid.NewGuid(),
                    mapaInvestimentos[a.InvestimentoId],
                    MapearOpcional(a.ContaId, mapaContas))),
                cancellationToken).ConfigureAwait(false);

            await _context.Dividas.AddRangeAsync(
                dividasProd.Select(d => d.ClonarParaAmbiente(
                    TipoAmbiente.Homologacao,
                    Guid.NewGuid(),
                    _ => Guid.NewGuid(),
                    txId => MapearOpcional(txId, mapaTransacoes))),
                cancellationToken).ConfigureAwait(false);

            await _context.SalvarAlteracoesPreservandoAmbienteAsync(cancellationToken).ConfigureAwait(false);
            await transacaoDb.CommitAsync(cancellationToken).ConfigureAwait(false);

            return new ClonagemAmbienteResultado(
                ContasClonadas: contasProd.Count,
                CartoesClonados: cartoesProd.Count,
                FaturasClonadas: faturasProd.Count,
                CategoriasClonadas: categoriasProd.Count,
                TransacoesClonadas: transacoesProd.Count,
                TransferenciasClonadas: transferenciasProd.Count,
                RecorrentesClonadas: recorrentesProd.Count,
                InvestimentosClonados: investimentosProd.Count,
                DividasClonadas: dividasProd.Count
            );
        }).ConfigureAwait(false);
    }
}
