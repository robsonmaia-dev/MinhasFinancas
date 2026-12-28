using MinhasFinancas.Dominio.Entidades;

namespace MinhasFinancas.Testes.Dominio;

/// <summary>
/// Testes de unidade para marcação de ambiente lógico nas entidades de domínio.
/// </summary>
public class AmbienteTestes
{
    [Fact]
    public void Entidades_Devem_Nascer_No_Ambiente_Producao_Por_Padrao()
    {
        var conta = new Conta("Inter Rob", 100m);
        var cartao = new CartaoCredito("Inter", 1000m);

        Assert.Equal(TipoAmbiente.Producao, conta.Ambiente);
        Assert.Equal(TipoAmbiente.Producao, cartao.Ambiente);
    }

    [Fact]
    public void Deve_Permitir_Alterar_Ambiente_Da_Entidade_Para_Homologacao()
    {
        var conta = new Conta("Inter Rob", 100m);
        conta.DefinirAmbiente(TipoAmbiente.Homologacao);

        Assert.Equal(TipoAmbiente.Homologacao, conta.Ambiente);
    }
}
