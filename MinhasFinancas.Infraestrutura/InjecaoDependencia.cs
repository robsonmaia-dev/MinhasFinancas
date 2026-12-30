using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using MinhasFinancas.Aplicacao.Interfaces;
using MinhasFinancas.Infraestrutura.Persistencia;
using MinhasFinancas.Infraestrutura.Repositorios;
using MinhasFinancas.Infraestrutura.Servicos;

namespace MinhasFinancas.Infraestrutura;

/// <summary>
/// Métodos de extensão para registro da camada de infraestrutura PostgreSQL.
/// </summary>
public static class InjecaoDependencia
{
    /// <summary>
    /// Registra o <see cref="AppDbContext"/> com PostgreSQL (Supabase ou local) e os repositórios EF Core.
    /// </summary>
    public static IServiceCollection AddInfraestruturaPostgres(this IServiceCollection services, string connectionString)
    {
        if (string.IsNullOrWhiteSpace(connectionString))
            throw new ArgumentException("A connection string do PostgreSQL não pode estar vazia.", nameof(connectionString));

        services.AddDbContext<AppDbContext>(options =>
            options.UseNpgsql(connectionString, npgsql =>
            {
                npgsql.MigrationsAssembly(typeof(AppDbContext).Assembly.FullName);
                npgsql.EnableRetryOnFailure(maxRetryCount: 3);
            }));

        services.AddScoped<IUnitOfWork>(sp => sp.GetRequiredService<AppDbContext>());
        services.AddScoped<IServicoClonagemAmbiente, ServicoClonagemAmbienteEf>();
        services.AddScoped<IUsuarioRepositorio, UsuarioRepositorioEf>();
        services.AddScoped<IRefreshTokenRepositorio, RefreshTokenRepositorioEf>();
        services.AddScoped<IContaRepositorio, ContaRepositorioEf>();
        services.AddScoped<ICartaoRepositorio, CartaoRepositorioEf>();
        services.AddScoped<IFaturaCartaoRepositorio, FaturaCartaoRepositorioEf>();
        services.AddScoped<ICategoriaRepositorio, CategoriaRepositorioEf>();
        services.AddScoped<ITransacaoRepositorio, TransacaoRepositorioEf>();
        services.AddScoped<ITransferenciaRepositorio, TransferenciaRepositorioEf>();
        services.AddScoped<IDespesaRecorrenteRepositorio, DespesaRecorrenteRepositorioEf>();
        services.AddScoped<IInvestimentoRepositorio, InvestimentoRepositorioEf>();
        services.AddScoped<IDividaRepositorio, DividaRepositorioEf>();

        return services;
    }
}
