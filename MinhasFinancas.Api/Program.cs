using MinhasFinancas.Api.Fakes;
using MinhasFinancas.Api.Middlewares;
using MinhasFinancas.Api.Servicos;
using MinhasFinancas.Aplicacao.CasosDeUso.ConfirmarEfetivacaoTransacao;
using MinhasFinancas.Aplicacao.CasosDeUso.GerenciarAmbiente;
using MinhasFinancas.Aplicacao.CasosDeUso.GerenciarCartoes;
using MinhasFinancas.Aplicacao.CasosDeUso.GerenciarCategorias;
using MinhasFinancas.Aplicacao.CasosDeUso.GerenciarContas;
using MinhasFinancas.Aplicacao.CasosDeUso.GerenciarDespesasRecorrentes;
using MinhasFinancas.Aplicacao.CasosDeUso.GerenciarDividas;
using MinhasFinancas.Aplicacao.CasosDeUso.GerenciarInvestimentos;
using MinhasFinancas.Aplicacao.CasosDeUso.ListarFaturasCartao;
using MinhasFinancas.Aplicacao.CasosDeUso.ListarTransacoesDoMes;
using MinhasFinancas.Aplicacao.CasosDeUso.ObterResumoMensal;
using MinhasFinancas.Aplicacao.CasosDeUso.PagarFaturaCartao;
using MinhasFinancas.Aplicacao.CasosDeUso.RealizarTransferencia;
using MinhasFinancas.Aplicacao.CasosDeUso.RegistrarDespesaNoDebito;
using MinhasFinancas.Aplicacao.CasosDeUso.RegistrarGastoNoCartao;
using MinhasFinancas.Aplicacao.CasosDeUso.RegistrarReceita;
using MinhasFinancas.Aplicacao.Interfaces;
using MinhasFinancas.Infraestrutura;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddOpenApi();
builder.Services.AddControllers();
builder.Services.AddHttpContextAccessor();
builder.Services.AddSingleton<IContextoAmbiente, ContextoAmbienteHttp>();

var connectionString = builder.Configuration.GetConnectionString("DefaultConnection");
if (!string.IsNullOrWhiteSpace(connectionString))
{
    builder.Services.AddInfraestruturaPostgres(connectionString);
}
else
{
    builder.Services.AddSingleton<IUnitOfWork, UnitOfWorkFake>();
    builder.Services.AddSingleton<ITransacaoRepositorio, TransacaoRepositorioFake>();
    builder.Services.AddSingleton<IContaRepositorio, ContaRepositorioFake>();
    builder.Services.AddSingleton<ICartaoRepositorio, CartaoRepositorioFake>();
    builder.Services.AddSingleton<IFaturaCartaoRepositorio, FaturaCartaoRepositorioFake>();
    builder.Services.AddSingleton<ICategoriaRepositorio, CategoriaRepositorioFake>();
    builder.Services.AddSingleton<ITransferenciaRepositorio, TransferenciaRepositorioFake>();
    builder.Services.AddSingleton<IDespesaRecorrenteRepositorio, DespesaRecorrenteRepositorioFake>();
    builder.Services.AddSingleton<IInvestimentoRepositorio, InvestimentoRepositorioFake>();
    builder.Services.AddSingleton<IDividaRepositorio, DividaRepositorioFake>();
    builder.Services.AddSingleton<IServicoClonagemAmbiente, ServicoClonagemAmbienteFake>();
}

builder.Services.AddScoped<ObterResumoMensal>();
builder.Services.AddScoped<ListarTransacoesDoMes>();
builder.Services.AddScoped<RegistrarDespesaNoDebito>();
builder.Services.AddScoped<RegistrarReceita>();
builder.Services.AddScoped<ConfirmarEfetivacaoTransacao>();
builder.Services.AddScoped<RegistrarGastoNoCartao>();
builder.Services.AddScoped<PagarFaturaCartao>();
builder.Services.AddScoped<ListarFaturasCartao>();
builder.Services.AddScoped<RealizarTransferencia>();
builder.Services.AddScoped<CriarConta>();
builder.Services.AddScoped<ListarContas>();
builder.Services.AddScoped<CriarCartao>();
builder.Services.AddScoped<AlterarLimiteCartao>();
builder.Services.AddScoped<ListarCartoes>();
builder.Services.AddScoped<CriarCategoria>();
builder.Services.AddScoped<ListarCategorias>();
builder.Services.AddScoped<CriarDespesaRecorrente>();
builder.Services.AddScoped<ListarDespesasRecorrentes>();
builder.Services.AddScoped<DesativarDespesaRecorrente>();
builder.Services.AddScoped<GerarDespesasDoMes>();
builder.Services.AddScoped<CriarInvestimento>();
builder.Services.AddScoped<RegistrarAporteInvestimento>();
builder.Services.AddScoped<ResgatarInvestimento>();
builder.Services.AddScoped<AtualizarSaldoInvestimento>();
builder.Services.AddScoped<ListarInvestimentos>();
builder.Services.AddScoped<CriarDivida>();
builder.Services.AddScoped<PagarParcelaDivida>();
builder.Services.AddScoped<AtualizarSaldoRealDivida>();
builder.Services.AddScoped<ListarDividas>();
builder.Services.AddScoped<ClonarProducaoParaHomologacao>();

var app = builder.Build();

app.UseMiddleware<TratamentoExcecoesMiddleware>();

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
}

app.MapControllers();

app.MapGet("/ping", (IContextoAmbiente contexto) => new
{
    status = "A API ESTA VIVA E FUNCIONANDO!",
    persistencia = string.IsNullOrWhiteSpace(connectionString) ? "FakesEmMemoria" : "PostgreSQL",
    ambiente = contexto.AmbienteAtual.ToString()
});

app.Run();
