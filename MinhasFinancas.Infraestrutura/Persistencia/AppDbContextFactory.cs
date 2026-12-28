using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;
using MinhasFinancas.Aplicacao.Interfaces;
using MinhasFinancas.Dominio.Entidades;

namespace MinhasFinancas.Infraestrutura.Persistencia;

/// <summary>
/// Fábrica em tempo de design para geração e aplicação de migrations via dotnet ef.
/// </summary>
public class AppDbContextFactory : IDesignTimeDbContextFactory<AppDbContext>
{
    public AppDbContext CreateDbContext(string[] args)
    {
        var connectionString = Environment.GetEnvironmentVariable("ConnectionStrings__DefaultConnection")
                               ?? "Host=localhost;Database=minhas_financas_design;Username=postgres;Password=postgres";

        var optionsBuilder = new DbContextOptionsBuilder<AppDbContext>();
        optionsBuilder.UseNpgsql(connectionString);

        return new AppDbContext(optionsBuilder.Options, new ContextoAmbienteDesignTime());
    }

    private sealed class ContextoAmbienteDesignTime : IContextoAmbiente
    {
        public TipoAmbiente AmbienteAtual => TipoAmbiente.Producao;
    }
}
