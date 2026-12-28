namespace MinhasFinancas.Aplicacao.CasosDeUso.RegistrarReceita;

/// <summary>
/// Dados necessários para registrar ou agendar uma receita em conta.
/// </summary>
public record RegistrarReceitaRequest(
    string Descricao,
    decimal Valor,
    Guid ContaId,
    DateTime Data,
    bool EstaRecebido = true,
    Guid? CategoriaId = null
);
