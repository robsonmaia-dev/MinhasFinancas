using MinhasFinancas.Dominio.Entidades;

namespace MinhasFinancas.Testes.Dominio;

/// <summary>
/// Testes de unidade para regras de saldo e permissão de saldo negativo da entidade Conta.
/// </summary>
public class ContaTestes
{
    [Fact]
    public void Deve_Bloquear_Debito_Maior_Que_Saldo_Por_Padrao()
    {
        var conta = new Conta("Inter Rob", 100m);

        Assert.False(conta.PermiteSaldoNegativo);
        Assert.Throws<InvalidOperationException>(() => conta.Debitar(150m));
    }

    [Fact]
    public void Deve_Permitir_Saldo_Negativo_Quando_Habilitado()
    {
        var conta = new Conta("Inter Rob", 100m, permiteSaldoNegativo: true);

        conta.Debitar(150m);

        Assert.Equal(-50m, conta.Saldo);
    }
}
