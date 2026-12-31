using MinhasFinancas.Dominio.ObjetosValor;

namespace MinhasFinancas.Dominio.Entidades;

/// <summary>
/// Representa o modelo de uma despesa ou receita recorrente mensal ou finita.
/// </summary>
public class DespesaRecorrente : IEntidadeComAmbiente
{
    /// <summary>
    /// Identificador único da recorrência.
    /// </summary>
    public Guid Id { get; private set; } = Guid.NewGuid();

    /// <summary>
    /// Tipo do lançamento gerado (Despesa ou Receita).
    /// </summary>
    public TipoTransacao Tipo { get; private set; } = TipoTransacao.Despesa;

    /// <summary>
    /// Descrição da recorrência.
    /// </summary>
    public Texto Descricao { get; private set; }

    /// <summary>
    /// Valor estimado da ocorrência mensal.
    /// </summary>
    public ValorMonetario ValorEstimado { get; private set; }

    /// <summary>
    /// Dia previsto de vencimento ou recebimento no mês.
    /// </summary>
    public DiaMes DiaVencimento { get; private set; }

    /// <summary>
    /// Identificador da categoria associada (obrigatório para despesas, opcional para receitas).
    /// </summary>
    public Guid? CategoriaId { get; private set; }

    /// <summary>
    /// Identificador da conta padrão quando não for no cartão.
    /// </summary>
    public Guid? ContaPadraoId { get; private set; }

    /// <summary>
    /// Método de pagamento padrão da recorrência.
    /// </summary>
    public MetodoPagamento Metodo { get; private set; } = MetodoPagamento.Debito;

    /// <summary>
    /// Identificador do cartão padrão quando a despesa recorrente for assinatura no crédito.
    /// </summary>
    public Guid? CartaoPadraoId { get; private set; }

    /// <summary>
    /// Indica se a recorrência está ativa para geração nos próximos meses.
    /// </summary>
    public bool Ativa { get; private set; } = true;

    /// <summary>
    /// Quantidade total de parcelas para recorrências finitas, ou nulo quando contínua.
    /// </summary>
    public int? TotalParcelas { get; private set; }

    /// <summary>
    /// Ano de início para cálculo de parcelas ou vigência.
    /// </summary>
    public int? AnoInicio { get; private set; }

    /// <summary>
    /// Mês de início (1 a 12) para cálculo de parcelas ou vigência.
    /// </summary>
    public int? MesInicio { get; private set; }

    /// <summary>
    /// Ambiente lógico ao qual a recorrência pertence.
    /// </summary>
    public TipoAmbiente Ambiente { get; private set; } = TipoAmbiente.Producao;

    private DespesaRecorrente()
    {
        Descricao = null!;
        ValorEstimado = 0m;
        DiaVencimento = new DiaMes(1);
    }

    /// <summary>
    /// Inicializa uma nova instância de <see cref="DespesaRecorrente"/> suportando despesas e receitas.
    /// </summary>
    public DespesaRecorrente(
        Texto descricao,
        ValorMonetario valor,
        DiaMes dia,
        Guid? categoriaId,
        Guid? contaId,
        MetodoPagamento metodo = MetodoPagamento.Debito,
        Guid? cartaoPadraoId = null,
        int? totalParcelas = null,
        int? anoInicio = null,
        int? mesInicio = null,
        TipoTransacao tipo = TipoTransacao.Despesa)
    {
        ValidarRegras(tipo, categoriaId, contaId, metodo, cartaoPadraoId);

        if (totalParcelas.HasValue)
        {
            if (totalParcelas.Value < 1)
                throw new ArgumentException("O total de parcelas deve ser maior ou igual a 1.");

            if (!anoInicio.HasValue || !mesInicio.HasValue)
                throw new ArgumentException("Recorrências finitas exigem ano e mês de início.");
        }

        if (mesInicio.HasValue && (mesInicio.Value < 1 || mesInicio.Value > 12))
            throw new ArgumentOutOfRangeException(nameof(mesInicio), "O mês de início deve estar entre 1 e 12.");

        Tipo = tipo;
        Descricao = descricao;
        ValorEstimado = valor;
        DiaVencimento = dia;
        CategoriaId = categoriaId;
        ContaPadraoId = contaId;
        Metodo = metodo;
        CartaoPadraoId = cartaoPadraoId;
        TotalParcelas = totalParcelas;
        AnoInicio = anoInicio;
        MesInicio = mesInicio;
    }

    /// <summary>
    /// Atualiza os dados principais da recorrência.
    /// </summary>
    public void AtualizarDados(
        Texto descricao,
        ValorMonetario valorEstimado,
        DiaMes diaVencimento,
        Guid? categoriaId,
        Guid? contaPadraoId,
        MetodoPagamento metodo,
        Guid? cartaoPadraoId,
        TipoTransacao? tipo = null)
    {
        var tipoEfetivo = tipo ?? Tipo;
        ValidarRegras(tipoEfetivo, categoriaId, contaPadraoId, metodo, cartaoPadraoId);

        Tipo = tipoEfetivo;
        Descricao = descricao;
        ValorEstimado = valorEstimado;
        DiaVencimento = diaVencimento;
        CategoriaId = categoriaId;
        ContaPadraoId = contaPadraoId;
        Metodo = metodo;
        CartaoPadraoId = cartaoPadraoId;
    }

    private static void ValidarRegras(
        TipoTransacao tipo,
        Guid? categoriaId,
        Guid? contaId,
        MetodoPagamento metodo,
        Guid? cartaoPadraoId)
    {
        if (tipo != TipoTransacao.Despesa && tipo != TipoTransacao.Receita)
            throw new ArgumentException("A recorrência deve ser do tipo Despesa ou Receita.");

        if (tipo == TipoTransacao.Receita && metodo == MetodoPagamento.CartaoCredito)
            throw new ArgumentException("Receitas recorrentes não podem usar cartão de crédito.");

        if (tipo == TipoTransacao.Despesa && categoriaId is null)
            throw new ArgumentException("Despesas recorrentes exigem uma categoria.");

        if (metodo == MetodoPagamento.CartaoCredito && cartaoPadraoId is null)
            throw new ArgumentException("Recorrências no cartão de crédito exigem um cartão padrão.");

        if (metodo != MetodoPagamento.CartaoCredito && contaId is null)
            throw new ArgumentException("Recorrências em conta exigem uma conta padrão.");
    }

    /// <summary>
    /// Verifica se a recorrência deve gerar lançamento na competência informada e calcula o número da parcela quando finita.
    /// </summary>
    public bool EhElegivelNaCompetencia(int ano, int mes, out int? numeroParcela)
    {
        numeroParcela = null;
        if (!Ativa)
            return false;

        if (AnoInicio.HasValue && MesInicio.HasValue)
        {
            int indice = ((ano - AnoInicio.Value) * 12) + (mes - MesInicio.Value) + 1;
            if (indice < 1)
                return false;

            if (TotalParcelas.HasValue)
            {
                if (indice > TotalParcelas.Value)
                    return false;

                numeroParcela = indice;
            }
        }

        return true;
    }

    /// <summary>
    /// Atualiza o valor estimado da recorrência.
    /// </summary>
    public void AtualizarValorEstimado(ValorMonetario novoValor)
    {
        ValorEstimado = novoValor;
    }

    /// <summary>
    /// Desativa a recorrência para os próximos meses.
    /// </summary>
    public void Desativar()
    {
        Ativa = false;
    }

    /// <summary>
    /// Reativa uma recorrência desativada.
    /// </summary>
    public void Reativar()
    {
        Ativa = true;
    }

    /// <summary>
    /// Define o ambiente lógico da recorrência.
    /// </summary>
    public void DefinirAmbiente(TipoAmbiente ambiente)
    {
        Ambiente = ambiente;
    }

    internal DespesaRecorrente ClonarParaAmbiente(
        TipoAmbiente ambiente,
        Guid novoId,
        Guid? novaCategoriaId,
        Guid? novaContaId,
        Guid? novoCartaoId)
    {
        var copia = new DespesaRecorrente(
            descricao: Descricao,
            valor: ValorEstimado,
            dia: DiaVencimento,
            categoriaId: novaCategoriaId,
            contaId: novaContaId,
            metodo: Metodo,
            cartaoPadraoId: novoCartaoId,
            totalParcelas: TotalParcelas,
            anoInicio: AnoInicio,
            mesInicio: MesInicio,
            tipo: Tipo)
        {
            Id = novoId,
            Ativa = Ativa
        };
        copia.DefinirAmbiente(ambiente);
        return copia;
    }
}
