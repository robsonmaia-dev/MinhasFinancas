using Microsoft.EntityFrameworkCore;
using MinhasFinancas.Aplicacao.Interfaces;
using MinhasFinancas.Dominio.Entidades;

namespace MinhasFinancas.Infraestrutura.Persistencia;

/// <summary>
/// Contexto principal do Entity Framework Core com isolamento automático por ambiente.
/// </summary>
public class AppDbContext(
    DbContextOptions<AppDbContext> options,
    IContextoAmbiente contextoAmbiente) : DbContext(options), IUnitOfWork
{
    private readonly IContextoAmbiente _contextoAmbiente = contextoAmbiente;

    /// <summary>
    /// Ambiente lógico ativo usado pelos filtros globais de consulta.
    /// </summary>
    public TipoAmbiente AmbienteAtual => _contextoAmbiente.AmbienteAtual;

    public DbSet<Usuario> Usuarios => Set<Usuario>();
    public DbSet<RefreshToken> RefreshTokens => Set<RefreshToken>();
    public DbSet<Conta> Contas => Set<Conta>();
    public DbSet<CartaoCredito> Cartoes => Set<CartaoCredito>();
    public DbSet<FaturaCartao> Faturas => Set<FaturaCartao>();
    public DbSet<Categoria> Categorias => Set<Categoria>();
    public DbSet<Transacao> Transacoes => Set<Transacao>();
    public DbSet<Transferencia> Transferencias => Set<Transferencia>();
    public DbSet<DespesaRecorrente> DespesasRecorrentes => Set<DespesaRecorrente>();
    public DbSet<Divida> Dividas => Set<Divida>();
    public DbSet<ParcelaDivida> ParcelasDivida => Set<ParcelaDivida>();
    public DbSet<Investimento> Investimentos => Set<Investimento>();
    public DbSet<AporteInvestimento> AportesInvestimento => Set<AporteInvestimento>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(AppDbContext).Assembly);

        modelBuilder.Entity<Conta>().HasQueryFilter(e => e.Ambiente == AmbienteAtual);
        modelBuilder.Entity<CartaoCredito>().HasQueryFilter(e => e.Ambiente == AmbienteAtual);
        modelBuilder.Entity<FaturaCartao>().HasQueryFilter(e => e.Ambiente == AmbienteAtual);
        modelBuilder.Entity<Categoria>().HasQueryFilter(e => e.Ambiente == AmbienteAtual);
        modelBuilder.Entity<Transacao>().HasQueryFilter(e => e.Ambiente == AmbienteAtual);
        modelBuilder.Entity<Transferencia>().HasQueryFilter(e => e.Ambiente == AmbienteAtual);
        modelBuilder.Entity<DespesaRecorrente>().HasQueryFilter(e => e.Ambiente == AmbienteAtual);
        modelBuilder.Entity<Divida>().HasQueryFilter(e => e.Ambiente == AmbienteAtual);
        modelBuilder.Entity<ParcelaDivida>().HasQueryFilter(e => e.Ambiente == AmbienteAtual);
        modelBuilder.Entity<Investimento>().HasQueryFilter(e => e.Ambiente == AmbienteAtual);
        modelBuilder.Entity<AporteInvestimento>().HasQueryFilter(e => e.Ambiente == AmbienteAtual);
    }

    /// <inheritdoc />
    public async Task<int> SalvarAlteracoesAsync(CancellationToken cancellationToken = default)
    {
        foreach (var entry in ChangeTracker.Entries<IEntidadeComAmbiente>())
        {
            if (entry.State == EntityState.Added)
                entry.Entity.DefinirAmbiente(AmbienteAtual);
        }

        return await base.SaveChangesAsync(cancellationToken).ConfigureAwait(false);
    }

    internal Task<int> SalvarAlteracoesPreservandoAmbienteAsync(CancellationToken cancellationToken = default)
    {
        return base.SaveChangesAsync(cancellationToken);
    }
}
