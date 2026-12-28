namespace MinhasFinancas.Aplicacao.Interfaces;

/// <summary>
/// Define o contrato de unidade de trabalho para confirmação atômica das alterações.
/// </summary>
public interface IUnitOfWork
{
    /// <summary>
    /// Persiste todas as alterações pendentes de forma atômica.
    /// </summary>
    Task<int> SalvarAlteracoesAsync(CancellationToken cancellationToken = default);
}
