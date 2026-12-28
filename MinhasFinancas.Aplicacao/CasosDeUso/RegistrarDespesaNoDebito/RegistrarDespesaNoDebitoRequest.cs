using MinhasFinancas.Dominio.Entidades;

namespace MinhasFinancas.Aplicacao.CasosDeUso.RegistrarDespesaNoDebito;

/// <summary>
/// Dados necessários para registrar ou agendar uma despesa em conta.
/// </summary>
public record RegistrarDespesaNoDebitoRequest(
    string Descricao,
    decimal Valor,
    Guid ContaId,
    Guid CategoriaId,
    DateTime Data,
    bool EstaPago = true,
    MetodoPagamento Metodo = MetodoPagamento.Debito
);
