namespace MinhasFinancas.Dominio.Entidades;

/// <summary>
/// Define os tipos de transação financeira do sistema.
/// </summary>
public enum TipoTransacao
{
    Receita,
    Despesa,
    Transferencia,
    Ajuste
}

/// <summary>
/// Define os métodos de pagamento suportados nas transações.
/// </summary>
public enum MetodoPagamento
{
    Dinheiro,
    Debito,
    CartaoCredito
}

/// <summary>
/// Define o ciclo de vida de uma fatura de cartão de crédito.
/// </summary>
public enum StatusFatura
{
    Aberta,
    Fechada,
    Paga
}

/// <summary>
/// Define o ambiente lógico de isolamento dos dados.
/// </summary>
public enum TipoAmbiente
{
    Producao = 1,
    Homologacao = 2
}

/// <summary>
/// Define os tipos de movimentação registrados em um investimento.
/// </summary>
public enum TipoMovimentacaoInvestimento
{
    Aporte = 1,
    Resgate = 2,
    Rendimento = 3,
    AjusteSaldo = 4
}

/// <summary>
/// Define a situação de cada parcela de uma dívida.
/// </summary>
public enum StatusParcelaDivida
{
    Pendente = 1,
    Paga = 2,
    AmortizadaAntecipadamente = 3
}
