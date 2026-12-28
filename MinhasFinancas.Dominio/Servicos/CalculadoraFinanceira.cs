using MinhasFinancas.Dominio.Entidades;

namespace MinhasFinancas.Dominio.Servicos;

/// <summary>
/// Reúne cálculos financeiros consolidados do domínio.
/// </summary>
public class CalculadoraFinanceira
{
    /// <summary>
    /// Calcula o saldo disponível descontando faturas legadas dos cartões.
    /// </summary>
    public static decimal CalcularSaldoDisponivelParaGastar(List<Conta> contas, List<CartaoCredito> cartoes)
    {
        decimal dinheiroNasContas = contas.Sum(c => c.Saldo);
        decimal dividaDosCartoes = cartoes.Sum(c => c.FaturaAtual);

        return dinheiroNasContas - dividaDosCartoes;
    }

    /// <summary>
    /// Calcula o patrimônio total somando contas e investimentos e subtraindo faturas legadas.
    /// </summary>
    public static decimal CalcularPatrimonioTotal(List<Conta> contas, List<Investimento> investimentos, List<CartaoCredito> cartoes)
    {
        decimal total = contas.Sum(c => c.Saldo) + investimentos.Sum(i => i.Saldo);
        return total - cartoes.Sum(c => c.FaturaAtual);
    }

    /// <summary>
    /// Calcula o saldo total somado entre todas as contas informadas.
    /// </summary>
    public static decimal CalcularSaldoTotalContas(IEnumerable<Conta> contas)
    {
        return contas.Sum(c => c.Saldo);
    }

    /// <summary>
    /// Calcula o limite disponível de um cartão descontando faturas ainda não pagas.
    /// </summary>
    public static decimal CalcularLimiteDisponivelCartao(CartaoCredito cartao, IEnumerable<FaturaCartao> faturasEmAberto)
    {
        decimal totalComprometido = faturasEmAberto
            .Where(f => f.CartaoId == cartao.Id && f.Status != StatusFatura.Paga)
            .Sum(f => f.ValorTotal.Valor);

        return cartao.Limite.Valor - totalComprometido;
    }

    /// <summary>
    /// Calcula a projeção de saldo ao final do mês considerando pendências em conta, faturas e metas.
    /// </summary>
    public static decimal CalcularSaldoFimDoMes(
        decimal saldoTotalContas,
        decimal receitasPendentes,
        decimal despesasPendentesEmConta,
        decimal faturasNaoPagasNoMes,
        decimal restanteMetasVariaveis = 0m)
    {
        return saldoTotalContas
            + receitasPendentes
            - despesasPendentesEmConta
            - faturasNaoPagasNoMes
            - restanteMetasVariaveis;
    }
}
