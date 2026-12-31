using System.Text;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.IdentityModel.Tokens;
using MinhasFinancas.Api.Fakes;
using MinhasFinancas.Api.Middlewares;
using MinhasFinancas.Api.Servicos;
using MinhasFinancas.Aplicacao.CasosDeUso.Autenticacao;
using MinhasFinancas.Aplicacao.CasosDeUso.ConfirmarEfetivacaoTransacao;
using MinhasFinancas.Aplicacao.CasosDeUso.GerenciarAmbiente;
using MinhasFinancas.Aplicacao.CasosDeUso.GerenciarCartoes;
using MinhasFinancas.Aplicacao.CasosDeUso.GerenciarCategorias;
using MinhasFinancas.Aplicacao.CasosDeUso.GerenciarContas;
using MinhasFinancas.Aplicacao.CasosDeUso.GerenciarDespesasRecorrentes;
using MinhasFinancas.Aplicacao.CasosDeUso.GerenciarDividas;
using MinhasFinancas.Aplicacao.CasosDeUso.GerenciarFaturas;
using MinhasFinancas.Aplicacao.CasosDeUso.GerenciarInvestimentos;
using MinhasFinancas.Aplicacao.CasosDeUso.GerenciarTransacoes;
using MinhasFinancas.Aplicacao.CasosDeUso.ListarFaturasCartao;
using MinhasFinancas.Aplicacao.CasosDeUso.ListarTransacoesDoMes;
using MinhasFinancas.Aplicacao.CasosDeUso.ObterResumoMensal;
using MinhasFinancas.Aplicacao.CasosDeUso.PagarFaturaCartao;
using MinhasFinancas.Aplicacao.CasosDeUso.RealizarTransferencia;
using MinhasFinancas.Aplicacao.CasosDeUso.RegistrarDespesaNoDebito;
using MinhasFinancas.Aplicacao.CasosDeUso.RegistrarGastoNoCartao;
using MinhasFinancas.Aplicacao.CasosDeUso.RegistrarReceita;
using MinhasFinancas.Aplicacao.CasosDeUso.Relatorios;
using MinhasFinancas.Aplicacao.Interfaces;
using MinhasFinancas.Infraestrutura;
using MinhasFinancas.Infraestrutura.Servicos;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddOpenApi();
builder.Services.AddControllers();
builder.Services.AddHttpContextAccessor();
builder.Services.AddSingleton<IContextoAmbiente, ContextoAmbienteHttp>();
builder.Services.AddSingleton<IServicoHashSenha, ServicoHashSenhaPbkdf2>();

var opcoesJwt = builder.Configuration.GetSection("Jwt").Get<OpcoesJwt>() ?? new OpcoesJwt();
if (string.IsNullOrWhiteSpace(opcoesJwt.ChaveSecreta) || opcoesJwt.ChaveSecreta.Length < 32)
{
    if (!builder.Environment.IsDevelopment())
        throw new InvalidOperationException("Jwt:ChaveSecreta com pelo menos 32 caracteres deve estar configurada fora do ambiente Development.");

    opcoesJwt.ChaveSecreta = "ChaveDesenvolvimentoTemporariaMinhasFinancas2026!!";
}

builder.Services.AddSingleton(opcoesJwt);
builder.Services.AddSingleton<IServicoTokenJwt, ServicoTokenJwt>();

builder.Services
    .AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
    .AddJwtBearer(options =>
    {
        options.TokenValidationParameters = new TokenValidationParameters
        {
            ValidateIssuer = true,
            ValidIssuer = opcoesJwt.Emissor,
            ValidateAudience = true,
            ValidAudience = opcoesJwt.Audiencia,
            ValidateIssuerSigningKey = true,
            IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(opcoesJwt.ChaveSecreta)),
            ValidateLifetime = true,
            ClockSkew = TimeSpan.FromMinutes(1)
        };
    });

builder.Services.AddAuthorizationBuilder()
    .AddPolicy("PodeHomologacao", policy =>
        policy.RequireClaim(ServicoTokenJwt.ClaimPodeHomologacao, "true"));

var origensCors = builder.Configuration.GetSection("Cors:OrigensPermitidas").Get<string[]>()
                  ?? ["http://localhost:4200"];

builder.Services.AddCors(options =>
{
    options.AddPolicy("PadraoFront", policy =>
    {
        policy.WithOrigins(origensCors)
            .AllowAnyHeader()
            .AllowAnyMethod();
    });
});

var connectionString = builder.Configuration.GetConnectionString("DefaultConnection");
if (!string.IsNullOrWhiteSpace(connectionString))
{
    builder.Services.AddInfraestruturaPostgres(connectionString);
}
else
{
    builder.Services.AddSingleton<IUnitOfWork, UnitOfWorkFake>();
    builder.Services.AddSingleton<IUsuarioRepositorio, UsuarioRepositorioFake>();
    builder.Services.AddSingleton<IRefreshTokenRepositorio, RefreshTokenRepositorioFake>();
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

builder.Services.AddScoped<RealizarLogin>();
builder.Services.AddScoped<RenovarToken>();
builder.Services.AddScoped<FazerLogout>();
builder.Services.AddScoped<CadastrarUsuario>();
builder.Services.AddScoped<AlterarSenhaUsuario>();
builder.Services.AddScoped<ListarUsuarios>();
builder.Services.AddScoped<InicializarUsuarioAdmin>();

builder.Services.AddScoped<ObterResumoMensal>();
builder.Services.AddScoped<ListarTransacoesDoMes>();
builder.Services.AddScoped<RegistrarDespesaNoDebito>();
builder.Services.AddScoped<RegistrarReceita>();
builder.Services.AddScoped<ConfirmarEfetivacaoTransacao>();
builder.Services.AddScoped<EditarTransacao>();
builder.Services.AddScoped<EstornarEfetivacaoTransacao>();
builder.Services.AddScoped<ExcluirTransacao>();
builder.Services.AddScoped<RegistrarGastoNoCartao>();
builder.Services.AddScoped<FecharFaturaCartao>();
builder.Services.AddScoped<PagarFaturaCartao>();
builder.Services.AddScoped<EstornarPagamentoFaturaCartao>();
builder.Services.AddScoped<ListarFaturasCartao>();
builder.Services.AddScoped<RealizarTransferencia>();
builder.Services.AddScoped<ListarTransferencias>();
builder.Services.AddScoped<ExcluirTransferencia>();
builder.Services.AddScoped<CriarConta>();
builder.Services.AddScoped<EditarConta>();
builder.Services.AddScoped<AjustarSaldoConta>();
builder.Services.AddScoped<ListarContas>();
builder.Services.AddScoped<CriarCartao>();
builder.Services.AddScoped<EditarCartao>();
builder.Services.AddScoped<AlterarLimiteCartao>();
builder.Services.AddScoped<ListarCartoes>();
builder.Services.AddScoped<CriarCategoria>();
builder.Services.AddScoped<EditarCategoria>();
builder.Services.AddScoped<DesativarCategoria>();
builder.Services.AddScoped<ReativarCategoria>();
builder.Services.AddScoped<ListarCategorias>();
builder.Services.AddScoped<CriarDespesaRecorrente>();
builder.Services.AddScoped<EditarDespesaRecorrente>();
builder.Services.AddScoped<ListarDespesasRecorrentes>();
builder.Services.AddScoped<DesativarDespesaRecorrente>();
builder.Services.AddScoped<ReativarDespesaRecorrente>();
builder.Services.AddScoped<GerarDespesasDoMes>();
builder.Services.AddScoped<CriarInvestimento>();
builder.Services.AddScoped<EditarInvestimento>();
builder.Services.AddScoped<ExcluirInvestimento>();
builder.Services.AddScoped<RegistrarAporteInvestimento>();
builder.Services.AddScoped<ResgatarInvestimento>();
builder.Services.AddScoped<AtualizarSaldoInvestimento>();
builder.Services.AddScoped<ListarInvestimentos>();
builder.Services.AddScoped<CriarDivida>();
builder.Services.AddScoped<PagarParcelaDivida>();
builder.Services.AddScoped<AtualizarSaldoRealDivida>();
builder.Services.AddScoped<ListarDividas>();
builder.Services.AddScoped<ObterRelatorioAnual>();
builder.Services.AddScoped<ObterRelatorioDividas>();
builder.Services.AddScoped<ClonarProducaoParaHomologacao>();

var app = builder.Build();

var adminNome = builder.Configuration["AdminInicial:Nome"] ?? "Robson";
var adminEmail = builder.Configuration["AdminInicial:Email"];
var adminSenha = builder.Configuration["AdminInicial:Senha"];

if (!string.IsNullOrWhiteSpace(adminEmail) && !string.IsNullOrWhiteSpace(adminSenha))
{
    using var escopo = app.Services.CreateScope();
    var inicializador = escopo.ServiceProvider.GetRequiredService<InicializarUsuarioAdmin>();
    await inicializador.Executar(new InicializarUsuarioAdminRequest(adminNome, adminEmail, adminSenha));
}

app.UseMiddleware<TratamentoExcecoesMiddleware>();

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
}

app.UseCors("PadraoFront");
app.UseAuthentication();
app.UseAuthorization();

app.MapControllers();

app.MapGet("/ping", (IContextoAmbiente contexto) => new
{
    status = "A API ESTA VIVA E FUNCIONANDO!",
    persistencia = string.IsNullOrWhiteSpace(connectionString) ? "FakesEmMemoria" : "PostgreSQL",
    ambiente = contexto.AmbienteAtual.ToString()
}).AllowAnonymous();

app.Run();
