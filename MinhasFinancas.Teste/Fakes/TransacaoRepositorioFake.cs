using MinhasFinancas.Aplicacao.Interfaces;
using MinhasFinancas.Dominio.Entidades;

namespace MinhasFinancas.Testes.Fakes;

/// <summary>
/// Repositório em memória de transações para testes unitários.
/// </summary>
public class TransacaoRepositorioFake : ITransacaoRepositorio
{
    public List<Transacao> Transacoes = new();

    public Task Adicionar(Transacao transacao, CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        Transacoes.Add(transacao);
        return Task.CompletedTask;
    }

    public Task Atualizar(Transacao transacao, CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        return Task.CompletedTask;
    }

    public Task Remover(Transacao transacao, CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        Transacoes.Remove(transacao);
        return Task.CompletedTask;
    }

    public Task<Transacao?> ObterPorId(Guid id, CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        return Task.FromResult(Transacoes.FirstOrDefault(t => t.Id == id));
    }

    public Task<List<Transacao>> ObterPorPeriodo(DateTime inicio, DateTime fim, CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        var filtradas = Transacoes.Where(t => t.Data >= inicio && t.Data <= fim).ToList();
        return Task.FromResult(filtradas);
    }

    public Task<List<Transacao>> ObterPorFaturaId(Guid faturaId, CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        return Task.FromResult(Transacoes.Where(t => t.FaturaId == faturaId).ToList());
    }

    public Task<List<Transacao>> ObterPorGrupoParcelamento(
        Guid grupoParcelamentoId,
        CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        var filtradas = Transacoes
            .Where(t => t.GrupoParcelamentoId == grupoParcelamentoId)
            .OrderBy(t => t.NumeroParcela)
            .ToList();
        return Task.FromResult(filtradas);
    }

    public Task<List<Transacao>> ObterPorDespesaRecorrente(
        Guid despesaRecorrenteId,
        CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        var filtradas = Transacoes
            .Where(t => t.DespesaRecorrenteId == despesaRecorrenteId)
            .OrderBy(t => t.Data)
            .ToList();
        return Task.FromResult(filtradas);
    }

    public Task<bool> ExisteRecorrenteNaCompetencia(
        Guid despesaRecorrenteId,
        int ano,
        int mes,
        CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        bool existe = Transacoes.Any(t =>
            t.DespesaRecorrenteId == despesaRecorrenteId &&
            t.Data.Year == ano &&
            t.Data.Month == mes);
        return Task.FromResult(existe);
    }

    public Task<List<Transacao>> ObterTodas(CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        return Task.FromResult(Transacoes.ToList());
    }
}
