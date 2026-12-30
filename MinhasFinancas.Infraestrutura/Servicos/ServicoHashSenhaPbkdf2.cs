using System.Security.Cryptography;
using MinhasFinancas.Aplicacao.Interfaces;

namespace MinhasFinancas.Infraestrutura.Servicos;

/// <summary>
/// Implementação de hash de senha usando PBKDF2-SHA256 com salt aleatório.
/// </summary>
public class ServicoHashSenhaPbkdf2 : IServicoHashSenha
{
    private const int TamanhoSalt = 16;
    private const int TamanhoHash = 32;
    private const int Iteracoes = 100_000;

    /// <inheritdoc />
    public string GerarHash(string senha)
    {
        if (string.IsNullOrWhiteSpace(senha))
            throw new ArgumentException("A senha não pode estar vazia.", nameof(senha));

        byte[] salt = RandomNumberGenerator.GetBytes(TamanhoSalt);
        byte[] hash = Rfc2898DeriveBytes.Pbkdf2(senha, salt, Iteracoes, HashAlgorithmName.SHA256, TamanhoHash);

        return $"PBKDF2.{Iteracoes}.{Convert.ToBase64String(salt)}.{Convert.ToBase64String(hash)}";
    }

    /// <inheritdoc />
    public bool VerificarSenha(string senha, string hashArmazenado)
    {
        if (string.IsNullOrWhiteSpace(senha) || string.IsNullOrWhiteSpace(hashArmazenado))
            return false;

        var partes = hashArmazenado.Split('.');
        if (partes.Length != 4 || partes[0] != "PBKDF2")
            return false;

        if (!int.TryParse(partes[1], out int iteracoes) || iteracoes <= 0)
            return false;

        byte[] salt;
        byte[] hashEsperado;
        try
        {
            salt = Convert.FromBase64String(partes[2]);
            hashEsperado = Convert.FromBase64String(partes[3]);
        }
        catch (FormatException)
        {
            return false;
        }

        byte[] hashCalculado = Rfc2898DeriveBytes.Pbkdf2(
            senha,
            salt,
            iteracoes,
            HashAlgorithmName.SHA256,
            hashEsperado.Length);

        return CryptographicOperations.FixedTimeEquals(hashCalculado, hashEsperado);
    }
}
