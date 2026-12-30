using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Security.Cryptography;
using System.Text;
using Microsoft.IdentityModel.Tokens;
using MinhasFinancas.Aplicacao.Interfaces;
using MinhasFinancas.Dominio.Entidades;

namespace MinhasFinancas.Api.Servicos;

/// <summary>
/// Opções de configuração para assinatura e validação de tokens JWT.
/// </summary>
public class OpcoesJwt
{
    public string ChaveSecreta { get; set; } = string.Empty;
    public string Emissor { get; set; } = "MinhasFinancas.Api";
    public string Audiencia { get; set; } = "MinhasFinancas.Clientes";
    public int ExpiracaoMinutos { get; set; } = 60;
    public int RefreshTokenDias { get; set; } = 30;
}

/// <summary>
/// Implementação de emissão de Access Token JWT e Refresh Token seguro.
/// </summary>
public class ServicoTokenJwt(OpcoesJwt opcoes) : IServicoTokenJwt
{
    public const string ClaimPodeHomologacao = "pode_homologacao";
    private readonly OpcoesJwt _opcoes = opcoes;

    /// <inheritdoc />
    public ParTokensGerado GerarTokens(Usuario usuario)
    {
        var agoraUtc = DateTime.UtcNow;
        var accessExpiraEm = agoraUtc.AddMinutes(_opcoes.ExpiracaoMinutos);
        var refreshExpiraEm = agoraUtc.AddDays(_opcoes.RefreshTokenDias);

        var claims = new List<Claim>
        {
            new(JwtRegisteredClaimNames.Sub, usuario.Id.ToString()),
            new(JwtRegisteredClaimNames.Email, usuario.Email),
            new(JwtRegisteredClaimNames.Name, usuario.Nome),
            new(ClaimTypes.NameIdentifier, usuario.Id.ToString()),
            new(ClaimTypes.Role, usuario.Admin ? "Admin" : "Padrao"),
            new(ClaimPodeHomologacao, usuario.PodeUsarHomologacao ? "true" : "false"),
            new(JwtRegisteredClaimNames.Jti, Guid.NewGuid().ToString())
        };

        var chave = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(_opcoes.ChaveSecreta));
        var credenciais = new SigningCredentials(chave, SecurityAlgorithms.HmacSha256);

        var token = new JwtSecurityToken(
            issuer: _opcoes.Emissor,
            audience: _opcoes.Audiencia,
            claims: claims,
            notBefore: agoraUtc,
            expires: accessExpiraEm,
            signingCredentials: credenciais);

        var accessToken = new JwtSecurityTokenHandler().WriteToken(token);
        var refreshPlano = Convert.ToBase64String(RandomNumberGenerator.GetBytes(32));
        var refreshHash = CalcularHashRefreshToken(refreshPlano);

        return new ParTokensGerado(accessToken, accessExpiraEm, refreshPlano, refreshHash, refreshExpiraEm);
    }

    /// <inheritdoc />
    public string CalcularHashRefreshToken(string refreshTokenPlano)
    {
        byte[] bytes = Encoding.UTF8.GetBytes(refreshTokenPlano);
        byte[] hash = SHA256.HashData(bytes);
        return Convert.ToHexString(hash);
    }
}
