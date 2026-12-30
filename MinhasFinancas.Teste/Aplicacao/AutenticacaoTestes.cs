using MinhasFinancas.Aplicacao.CasosDeUso.Autenticacao;
using MinhasFinancas.Aplicacao.Excecoes;
using MinhasFinancas.Testes.Fakes;

namespace MinhasFinancas.Testes.Aplicacao;

/// <summary>
/// Testes de unidade para inicialização de admin, login, rotação de refresh token e gestão de usuários.
/// </summary>
public class AutenticacaoTestes
{
    [Fact]
    public async Task Deve_Inicializar_Admin_Apenas_Uma_Vez_De_Forma_Idempotente()
    {
        var usuarioRepo = new UsuarioRepositorioFake();
        var hash = new ServicoHashSenhaFake();
        var uow = new UnitOfWorkFake();

        var init = new InicializarUsuarioAdmin(usuarioRepo, hash, uow);

        bool criouPrimeira = await init.Executar(new InicializarUsuarioAdminRequest("Robson", "robson@teste.com", "123456"));
        bool criouSegunda = await init.Executar(new InicializarUsuarioAdminRequest("Robson", "robson@teste.com", "123456"));

        Assert.True(criouPrimeira);
        Assert.False(criouSegunda);
        Assert.Single(usuarioRepo.Usuarios);
        Assert.True(usuarioRepo.Usuarios[0].Admin);
        Assert.True(usuarioRepo.Usuarios[0].PodeUsarHomologacao);
    }

    [Fact]
    public async Task Deve_Autenticar_E_Rotacionar_Refresh_Token_Bloqueando_Reuso()
    {
        var usuarioRepo = new UsuarioRepositorioFake();
        var refreshRepo = new RefreshTokenRepositorioFake();
        var hash = new ServicoHashSenhaFake();
        var jwt = new ServicoTokenJwtFake();
        var uow = new UnitOfWorkFake();

        var init = new InicializarUsuarioAdmin(usuarioRepo, hash, uow);
        await init.Executar(new InicializarUsuarioAdminRequest("Robson", "robson@teste.com", "senha123"));

        var login = new RealizarLogin(usuarioRepo, refreshRepo, hash, jwt, uow);
        var sessao1 = await login.Executar(new RealizarLoginRequest("ROBSON@teste.com", "senha123"));

        Assert.NotEmpty(sessao1.AccessToken);
        Assert.NotEmpty(sessao1.RefreshToken);
        Assert.Single(refreshRepo.Tokens);

        var renovar = new RenovarToken(refreshRepo, usuarioRepo, jwt, uow);
        var sessao2 = await renovar.Executar(new RenovarTokenRequest(sessao1.RefreshToken));

        Assert.NotEqual(sessao1.RefreshToken, sessao2.RefreshToken);
        Assert.Equal(2, refreshRepo.Tokens.Count);

        await Assert.ThrowsAsync<UnauthorizedAccessException>(() =>
            renovar.Executar(new RenovarTokenRequest(sessao1.RefreshToken)));
    }

    [Fact]
    public async Task Deve_Bloquear_Login_Com_Senha_Incorreta_Ou_Usuario_Desativado()
    {
        var usuarioRepo = new UsuarioRepositorioFake();
        var refreshRepo = new RefreshTokenRepositorioFake();
        var hash = new ServicoHashSenhaFake();
        var jwt = new ServicoTokenJwtFake();
        var uow = new UnitOfWorkFake();

        var init = new InicializarUsuarioAdmin(usuarioRepo, hash, uow);
        await init.Executar(new InicializarUsuarioAdminRequest("Robson", "robson@teste.com", "senha123"));

        var login = new RealizarLogin(usuarioRepo, refreshRepo, hash, jwt, uow);
        await Assert.ThrowsAsync<UnauthorizedAccessException>(() =>
            login.Executar(new RealizarLoginRequest("robson@teste.com", "errada")));

        usuarioRepo.Usuarios[0].Desativar();
        await Assert.ThrowsAsync<AcessoNegadoException>(() =>
            login.Executar(new RealizarLoginRequest("robson@teste.com", "senha123")));
    }

    [Fact]
    public async Task Deve_Permitir_Admin_Cadastrar_Esposa_Sem_Homologacao_E_Bloquear_Nao_Admin()
    {
        var usuarioRepo = new UsuarioRepositorioFake();
        var hash = new ServicoHashSenhaFake();
        var uow = new UnitOfWorkFake();

        var cadastrar = new CadastrarUsuario(usuarioRepo, hash, uow);

        await Assert.ThrowsAsync<AcessoNegadoException>(() =>
            cadastrar.Executar(
                new CadastrarUsuarioRequest("Bia", "bia@teste.com", "123456"),
                solicitanteEhAdmin: false));

        var bia = await cadastrar.Executar(
            new CadastrarUsuarioRequest("Bia", "bia@teste.com", "123456", Admin: false, PodeUsarHomologacao: false),
            solicitanteEhAdmin: true);

        Assert.False(bia.Admin);
        Assert.False(bia.PodeUsarHomologacao);

        await Assert.ThrowsAsync<InvalidOperationException>(() =>
            cadastrar.Executar(
                new CadastrarUsuarioRequest("Bia 2", "BIA@teste.com", "123456"),
                solicitanteEhAdmin: true));
    }

    [Fact]
    public async Task Deve_Alterar_Senha_Validando_Atual_E_Revogando_Sessoes()
    {
        var usuarioRepo = new UsuarioRepositorioFake();
        var refreshRepo = new RefreshTokenRepositorioFake();
        var hash = new ServicoHashSenhaFake();
        var jwt = new ServicoTokenJwtFake();
        var uow = new UnitOfWorkFake();

        var init = new InicializarUsuarioAdmin(usuarioRepo, hash, uow);
        await init.Executar(new InicializarUsuarioAdminRequest("Robson", "robson@teste.com", "antiga123"));

        var login = new RealizarLogin(usuarioRepo, refreshRepo, hash, jwt, uow);
        var sessao = await login.Executar(new RealizarLoginRequest("robson@teste.com", "antiga123"));

        var alterar = new AlterarSenhaUsuario(usuarioRepo, refreshRepo, hash, uow);
        await Assert.ThrowsAsync<UnauthorizedAccessException>(() =>
            alterar.Executar(new AlterarSenhaRequest(sessao.Usuario.Id, "errada", "nova123")));

        await alterar.Executar(new AlterarSenhaRequest(sessao.Usuario.Id, "antiga123", "nova123"));

        var renovar = new RenovarToken(refreshRepo, usuarioRepo, jwt, uow);
        await Assert.ThrowsAsync<UnauthorizedAccessException>(() =>
            renovar.Executar(new RenovarTokenRequest(sessao.RefreshToken)));
    }
}
