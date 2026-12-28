using Microsoft.EntityFrameworkCore.Storage.ValueConversion;
using MinhasFinancas.Dominio.ObjetosValor;

namespace MinhasFinancas.Infraestrutura.Persistencia.Conversores;

/// <summary>
/// Conversores entre objetos de valor do domínio e tipos nativos do PostgreSQL.
/// </summary>
public static class ConversoresDominio
{
    public static readonly ValueConverter<ValorMonetario, decimal> ValorMonetario =
        new(v => v.Valor, v => new ValorMonetario(v));

    public static readonly ValueConverter<ValorMonetario?, decimal?> ValorMonetarioOpcional =
        new(
            v => v == null ? null : v.Valor,
            v => v.HasValue ? new ValorMonetario(v.Value) : null);

    public static readonly ValueConverter<Texto, string> Texto =
        new(t => t.Valor, s => new Texto(s));

    public static readonly ValueConverter<DiaMes, int> DiaMes =
        new(d => d.Valor, i => new DiaMes(i));
}
