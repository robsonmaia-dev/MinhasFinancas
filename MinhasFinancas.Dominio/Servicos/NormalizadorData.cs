namespace MinhasFinancas.Dominio.Servicos;

/// <summary>
/// Fornece utilitários para normalização de datas em UTC.
/// </summary>
public static class NormalizadorData
{
    /// <summary>
    /// Converte uma data para UTC preservando a data informada quando o tipo for não especificado.
    /// </summary>
    public static DateTime ParaUtc(DateTime data)
    {
        return data.Kind switch
        {
            DateTimeKind.Utc => data,
            DateTimeKind.Local => data.ToUniversalTime(),
            _ => DateTime.SpecifyKind(data, DateTimeKind.Utc)
        };
    }
}
