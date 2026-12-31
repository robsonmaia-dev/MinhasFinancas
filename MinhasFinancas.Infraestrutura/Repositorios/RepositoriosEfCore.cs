using Microsoft.EntityFrameworkCore;
using MinhasFinancas.Aplicacao.Interfaces;
using MinhasFinancas.Dominio.Entidades;
using MinhasFinancas.Dominio.Servicos;
using MinhasFinancas.Infraestrutura.Persistencia;

namespace MinhasFinancas.Infraestrutura.Repositorios;

/// <summary>
/// Implementação EF Core de <see cref="IContaRepositorio"/>.
/// </summary>
public class ContaRepositorioEf(AppDbContext context) : IContaRepositorio
{
    private readonly AppDbContext _context = context;

    public async Task Salvar(Conta conta, CancellationToken cancellationToken = default)
    {
        await _context.Contas.AddAsync(conta, cancellationToken).ConfigureAwait(false);
    }

    public Task Atualizar(Conta conta, CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        if (_context.Entry(conta).State == EntityState.Detached)
            _context.Contas.Update(conta);
        return Task.CompletedTask;
    }

    public async Task<Conta?> ObterPorId(Guid id, CancellationToken cancellationToken = default)
    {
        return await _context.Contas.FirstOrDefaultAsync(c => c.Id == id, cancellationToken).ConfigureAwait(false);
    }

    public async Task<List<Conta>> ObterTodas(CancellationToken cancellationToken = default)
    {
        return await _context.Contas.OrderBy(c => c.Nome).ToListAsync(cancellationToken).ConfigureAwait(false);
    }
}

/// <summary>
/// Implementação EF Core de <see cref="ICartaoRepositorio"/>.
/// </summary>
public class CartaoRepositorioEf(AppDbContext context) : ICartaoRepositorio
{
    private readonly AppDbContext _context = context;

    public async Task Salvar(CartaoCredito cartao, CancellationToken cancellationToken = default)
    {
        await _context.Cartoes.AddAsync(cartao, cancellationToken).ConfigureAwait(false);
    }

    public async Task<CartaoCredito?> ObterPorId(Guid id, CancellationToken cancellationToken = default)
    {
        return await _context.Cartoes.FirstOrDefaultAsync(c => c.Id == id, cancellationToken).ConfigureAwait(false);
    }

    public async Task<List<CartaoCredito>> ObterTodos(CancellationToken cancellationToken = default)
    {
        return await _context.Cartoes.OrderBy(c => c.Nome).ToListAsync(cancellationToken).ConfigureAwait(false);
    }

    public Task Atualizar(CartaoCredito cartao, CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        if (_context.Entry(cartao).State == EntityState.Detached)
            _context.Cartoes.Update(cartao);
        return Task.CompletedTask;
    }
}

/// <summary>
/// Implementação EF Core de <see cref="IFaturaCartaoRepositorio"/>.
/// </summary>
public class FaturaCartaoRepositorioEf(AppDbContext context) : IFaturaCartaoRepositorio
{
    private readonly AppDbContext _context = context;

    public async Task Salvar(FaturaCartao fatura, CancellationToken cancellationToken = default)
    {
        await _context.Faturas.AddAsync(fatura, cancellationToken).ConfigureAwait(false);
    }

    public Task Atualizar(FaturaCartao fatura, CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        if (_context.Entry(fatura).State == EntityState.Detached)
            _context.Faturas.Update(fatura);
        return Task.CompletedTask;
    }

    public async Task<FaturaCartao?> ObterPorId(Guid id, CancellationToken cancellationToken = default)
    {
        return await _context.Faturas.FirstOrDefaultAsync(f => f.Id == id, cancellationToken).ConfigureAwait(false);
    }

    public async Task<FaturaCartao?> ObterPorCompetencia(Guid cartaoId, int ano, int mes, CancellationToken cancellationToken = default)
    {
        return await _context.Faturas
            .FirstOrDefaultAsync(f => f.CartaoId == cartaoId && f.Ano == ano && f.Mes == mes, cancellationToken)
            .ConfigureAwait(false);
    }

    public async Task<List<FaturaCartao>> ObterEmAbertoPorCartao(Guid cartaoId, CancellationToken cancellationToken = default)
    {
        return await _context.Faturas
            .Where(f => f.CartaoId == cartaoId && f.Status != StatusFatura.Paga)
            .ToListAsync(cancellationToken)
            .ConfigureAwait(false);
    }

    public async Task<List<FaturaCartao>> ObterPorCartao(Guid cartaoId, CancellationToken cancellationToken = default)
    {
        return await _context.Faturas
            .Where(f => f.CartaoId == cartaoId)
            .OrderBy(f => f.Ano)
            .ThenBy(f => f.Mes)
            .ToListAsync(cancellationToken)
            .ConfigureAwait(false);
    }

    public async Task<List<FaturaCartao>> ObterPorVencimentoNoMes(int ano, int mes, CancellationToken cancellationToken = default)
    {
        var inicioMes = new DateTime(ano, mes, 1, 0, 0, 0, DateTimeKind.Utc);
        var fimMes = inicioMes.AddMonths(1).AddTicks(-1);

        return await _context.Faturas
            .Where(f => f.DataVencimento >= inicioMes && f.DataVencimento <= fimMes)
            .ToListAsync(cancellationToken)
            .ConfigureAwait(false);
    }

    public async Task<List<FaturaCartao>> ObterTodas(CancellationToken cancellationToken = default)
    {
        return await _context.Faturas.ToListAsync(cancellationToken).ConfigureAwait(false);
    }
}

/// <summary>
/// Implementação EF Core de <see cref="ICategoriaRepositorio"/>.
/// </summary>
public class CategoriaRepositorioEf(AppDbContext context) : ICategoriaRepositorio
{
    private readonly AppDbContext _context = context;

    public async Task Salvar(Categoria entidade, CancellationToken cancellationToken = default)
    {
        await _context.Categorias.AddAsync(entidade, cancellationToken).ConfigureAwait(false);
    }

    public Task Atualizar(Categoria entidade, CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        if (_context.Entry(entidade).State == EntityState.Detached)
            _context.Categorias.Update(entidade);
        return Task.CompletedTask;
    }

    public async Task<Categoria?> ObterPorId(Guid id, CancellationToken cancellationToken = default)
    {
        return await _context.Categorias.FirstOrDefaultAsync(c => c.Id == id, cancellationToken).ConfigureAwait(false);
    }

    public async Task<List<Categoria>> ObterTodos(CancellationToken cancellationToken = default)
    {
        return await _context.Categorias.ToListAsync(cancellationToken).ConfigureAwait(false);
    }
}

/// <summary>
/// Implementação EF Core de <see cref="ITransacaoRepositorio"/>.
/// </summary>
public class TransacaoRepositorioEf(AppDbContext context) : ITransacaoRepositorio
{
    private readonly AppDbContext _context = context;

    public async Task Adicionar(Transacao transacao, CancellationToken cancellationToken = default)
    {
        await _context.Transacoes.AddAsync(transacao, cancellationToken).ConfigureAwait(false);
    }

    public Task Atualizar(Transacao transacao, CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        if (_context.Entry(transacao).State == EntityState.Detached)
            _context.Transacoes.Update(transacao);
        return Task.CompletedTask;
    }

    public Task Remover(Transacao transacao, CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        _context.Transacoes.Remove(transacao);
        return Task.CompletedTask;
    }

    public async Task<Transacao?> ObterPorId(Guid id, CancellationToken cancellationToken = default)
    {
        return await _context.Transacoes.FirstOrDefaultAsync(t => t.Id == id, cancellationToken).ConfigureAwait(false);
    }

    public async Task<List<Transacao>> ObterPorPeriodo(DateTime inicio, DateTime fim, CancellationToken cancellationToken = default)
    {
        var inicioUtc = NormalizadorData.ParaUtc(inicio);
        var fimUtc = NormalizadorData.ParaUtc(fim);

        return await _context.Transacoes
            .Where(t => t.Data >= inicioUtc && t.Data <= fimUtc)
            .OrderBy(t => t.Data)
            .ToListAsync(cancellationToken)
            .ConfigureAwait(false);
    }

    public async Task<List<Transacao>> ObterPorFaturaId(Guid faturaId, CancellationToken cancellationToken = default)
    {
        return await _context.Transacoes
            .Where(t => t.FaturaId == faturaId)
            .OrderBy(t => t.Data)
            .ToListAsync(cancellationToken)
            .ConfigureAwait(false);
    }

    public async Task<List<Transacao>> ObterPorGrupoParcelamento(
        Guid grupoParcelamentoId,
        CancellationToken cancellationToken = default)
    {
        return await _context.Transacoes
            .Where(t => t.GrupoParcelamentoId == grupoParcelamentoId)
            .OrderBy(t => t.NumeroParcela)
            .ToListAsync(cancellationToken)
            .ConfigureAwait(false);
    }

    public async Task<List<Transacao>> ObterPorDespesaRecorrente(
        Guid despesaRecorrenteId,
        CancellationToken cancellationToken = default)
    {
        return await _context.Transacoes
            .Where(t => t.DespesaRecorrenteId == despesaRecorrenteId)
            .OrderBy(t => t.Data)
            .ToListAsync(cancellationToken)
            .ConfigureAwait(false);
    }

    public async Task<bool> ExisteRecorrenteNaCompetencia(
        Guid despesaRecorrenteId,
        int ano,
        int mes,
        CancellationToken cancellationToken = default)
    {
        var inicioMes = new DateTime(ano, mes, 1, 0, 0, 0, DateTimeKind.Utc);
        var fimMes = inicioMes.AddMonths(1).AddTicks(-1);

        return await _context.Transacoes
            .AnyAsync(
                t => t.DespesaRecorrenteId == despesaRecorrenteId && t.Data >= inicioMes && t.Data <= fimMes,
                cancellationToken)
            .ConfigureAwait(false);
    }

    public async Task<List<Transacao>> ObterTodas(CancellationToken cancellationToken = default)
    {
        return await _context.Transacoes.OrderBy(t => t.Data).ToListAsync(cancellationToken).ConfigureAwait(false);
    }
}

/// <summary>
/// Implementação EF Core de <see cref="ITransferenciaRepositorio"/>.
/// </summary>
public class TransferenciaRepositorioEf(AppDbContext context) : ITransferenciaRepositorio
{
    private readonly AppDbContext _context = context;

    public async Task Salvar(Transferencia entidade, CancellationToken cancellationToken = default)
    {
        await _context.Transferencias.AddAsync(entidade, cancellationToken).ConfigureAwait(false);
    }

    public async Task<Transferencia?> ObterPorId(Guid id, CancellationToken cancellationToken = default)
    {
        return await _context.Transferencias.FirstOrDefaultAsync(t => t.Id == id, cancellationToken).ConfigureAwait(false);
    }

    public Task Remover(Transferencia entidade, CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        _context.Transferencias.Remove(entidade);
        return Task.CompletedTask;
    }

    public async Task<List<Transferencia>> ObterTodos(CancellationToken cancellationToken = default)
    {
        return await _context.Transferencias.OrderBy(t => t.Data).ToListAsync(cancellationToken).ConfigureAwait(false);
    }
}

/// <summary>
/// Implementação EF Core de <see cref="IDespesaRecorrenteRepositorio"/>.
/// </summary>
public class DespesaRecorrenteRepositorioEf(AppDbContext context) : IDespesaRecorrenteRepositorio
{
    private readonly AppDbContext _context = context;

    public async Task Salvar(DespesaRecorrente entidade, CancellationToken cancellationToken = default)
    {
        await _context.DespesasRecorrentes.AddAsync(entidade, cancellationToken).ConfigureAwait(false);
    }

    public Task Atualizar(DespesaRecorrente entidade, CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        if (_context.Entry(entidade).State == EntityState.Detached)
            _context.DespesasRecorrentes.Update(entidade);
        return Task.CompletedTask;
    }

    public async Task<DespesaRecorrente?> ObterPorId(Guid id, CancellationToken cancellationToken = default)
    {
        return await _context.DespesasRecorrentes.FirstOrDefaultAsync(d => d.Id == id, cancellationToken).ConfigureAwait(false);
    }

    public async Task<List<DespesaRecorrente>> ObterAtivas(CancellationToken cancellationToken = default)
    {
        return await _context.DespesasRecorrentes.Where(d => d.Ativa).ToListAsync(cancellationToken).ConfigureAwait(false);
    }

    public async Task<List<DespesaRecorrente>> ObterTodos(CancellationToken cancellationToken = default)
    {
        return await _context.DespesasRecorrentes.ToListAsync(cancellationToken).ConfigureAwait(false);
    }
}

/// <summary>
/// Implementação EF Core de <see cref="IInvestimentoRepositorio"/>.
/// </summary>
public class InvestimentoRepositorioEf(AppDbContext context) : IInvestimentoRepositorio
{
    private readonly AppDbContext _context = context;

    public async Task Salvar(Investimento entidade, CancellationToken cancellationToken = default)
    {
        await _context.Investimentos.AddAsync(entidade, cancellationToken).ConfigureAwait(false);
    }

    public Task Atualizar(Investimento entidade, CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        if (_context.Entry(entidade).State == EntityState.Detached)
            _context.Investimentos.Update(entidade);
        return Task.CompletedTask;
    }

    public async Task Remover(Investimento entidade, CancellationToken cancellationToken = default)
    {
        var movs = await _context.AportesInvestimento
            .Where(a => a.InvestimentoId == entidade.Id)
            .ToListAsync(cancellationToken)
            .ConfigureAwait(false);
        if (movs.Count > 0)
            _context.AportesInvestimento.RemoveRange(movs);
        _context.Investimentos.Remove(entidade);
    }

    public async Task<Investimento?> ObterPorId(Guid id, CancellationToken cancellationToken = default)
    {
        return await _context.Investimentos.FirstOrDefaultAsync(i => i.Id == id, cancellationToken).ConfigureAwait(false);
    }

    public async Task<List<Investimento>> ObterTodos(CancellationToken cancellationToken = default)
    {
        return await _context.Investimentos.ToListAsync(cancellationToken).ConfigureAwait(false);
    }

    public async Task SalvarMovimentacao(AporteInvestimento movimentacao, CancellationToken cancellationToken = default)
    {
        await _context.AportesInvestimento.AddAsync(movimentacao, cancellationToken).ConfigureAwait(false);
    }

    public async Task<List<AporteInvestimento>> ObterMovimentacoesPorInvestimento(
        Guid investimentoId,
        CancellationToken cancellationToken = default)
    {
        return await _context.AportesInvestimento
            .Where(a => a.InvestimentoId == investimentoId)
            .OrderByDescending(a => a.Data)
            .ToListAsync(cancellationToken)
            .ConfigureAwait(false);
    }
}

/// <summary>
/// Implementação EF Core de <see cref="IDividaRepositorio"/>.
/// </summary>
public class DividaRepositorioEf(AppDbContext context) : IDividaRepositorio
{
    private readonly AppDbContext _context = context;

    public async Task Salvar(Divida entidade, CancellationToken cancellationToken = default)
    {
        await _context.Dividas.AddAsync(entidade, cancellationToken).ConfigureAwait(false);
    }

    public Task Atualizar(Divida entidade, CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        if (_context.Entry(entidade).State == EntityState.Detached)
            _context.Dividas.Update(entidade);
        return Task.CompletedTask;
    }

    public async Task<Divida?> ObterPorId(Guid id, CancellationToken cancellationToken = default)
    {
        return await _context.Dividas
            .Include(d => d.Parcelas)
            .FirstOrDefaultAsync(d => d.Id == id, cancellationToken)
            .ConfigureAwait(false);
    }

    public async Task<List<Divida>> ObterTodos(CancellationToken cancellationToken = default)
    {
        return await _context.Dividas
            .Include(d => d.Parcelas)
            .ToListAsync(cancellationToken)
            .ConfigureAwait(false);
    }
}
