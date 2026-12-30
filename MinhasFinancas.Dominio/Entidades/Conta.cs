using MinhasFinancas.Dominio.ObjetosValor;

namespace MinhasFinancas.Dominio.Entidades;

/// <summary>
/// Representa uma conta financeira ou reserva de caixa.
/// </summary>
public class Conta : IEntidadeComAmbiente
{
    /// <summary>
    /// Identificador único da conta.
    /// </summary>
    public Guid Id { get; private set; } = Guid.NewGuid();

    /// <summary>
    /// Nome identificador da conta.
    /// </summary>
    public string Nome { get; private set; }

    /// <summary>
    /// Saldo atual da conta.
    /// </summary>
    public decimal Saldo { get; private set; }

    /// <summary>
    /// Indica se a conta permite saldo negativo em operações de débito.
    /// </summary>
    public bool PermiteSaldoNegativo { get; private set; }

    /// <summary>
    /// Ambiente lógico ao qual a conta pertence.
    /// </summary>
    public TipoAmbiente Ambiente { get; private set; } = TipoAmbiente.Producao;

    private Conta()
    {
        Nome = string.Empty;
    }

    /// <summary>
    /// Inicializa uma nova instância de <see cref="Conta"/>.
    /// </summary>
    public Conta(string nome, decimal saldoInicial, bool permiteSaldoNegativo = false)
    {
        if (string.IsNullOrWhiteSpace(nome))
            throw new ArgumentException("O nome da conta não pode estar vazio.", nameof(nome));

        if (!permiteSaldoNegativo && saldoInicial < 0)
            throw new ArgumentException("O saldo inicial não pode ser negativo quando a conta não permite saldo negativo.", nameof(saldoInicial));

        Nome = nome.Trim();
        Saldo = saldoInicial;
        PermiteSaldoNegativo = permiteSaldoNegativo;
    }

    /// <summary>
    /// Atualiza o nome e a política de saldo negativo da conta.
    /// </summary>
    public void AtualizarDados(string nome, bool permiteSaldoNegativo)
    {
        if (string.IsNullOrWhiteSpace(nome))
            throw new ArgumentException("O nome da conta não pode estar vazio.", nameof(nome));

        AlterarPermissaoSaldoNegativo(permiteSaldoNegativo);
        Nome = nome.Trim();
    }

    /// <summary>
    /// Credita um valor positivo no saldo da conta.
    /// </summary>
    public void Creditar(ValorMonetario valor)
    {
        Saldo += valor.Valor;
    }

    /// <summary>
    /// Debita um valor positivo da conta respeitando a política de saldo negativo.
    /// </summary>
    public void Debitar(ValorMonetario valor)
    {
        if (!PermiteSaldoNegativo && valor > Saldo)
            throw new InvalidOperationException("Saldo insuficiente");

        Saldo -= valor.Valor;
    }

    /// <summary>
    /// Ajusta manualmente o saldo da conta para um valor específico.
    /// </summary>
    public void AjustarSaldo(ValorMonetario novoSaldo)
    {
        Saldo = novoSaldo.Valor;
    }

    /// <summary>
    /// Altera a permissão de saldo negativo da conta.
    /// </summary>
    public void AlterarPermissaoSaldoNegativo(bool permite)
    {
        if (!permite && Saldo < 0)
            throw new InvalidOperationException("Não é possível bloquear saldo negativo enquanto a conta estiver com saldo menor que zero.");

        PermiteSaldoNegativo = permite;
    }

    /// <summary>
    /// Define o ambiente lógico da conta.
    /// </summary>
    public void DefinirAmbiente(TipoAmbiente ambiente)
    {
        Ambiente = ambiente;
    }

    internal Conta ClonarParaAmbiente(TipoAmbiente ambiente, Guid novoId)
    {
        var copia = new Conta(Nome, Saldo, PermiteSaldoNegativo)
        {
            Id = novoId
        };
        copia.DefinirAmbiente(ambiente);
        return copia;
    }
}
