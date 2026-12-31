using MinhasFinancas.Aplicacao.Interfaces;

namespace MinhasFinancas.Aplicacao.CasosDeUso.ListarTransacoesDoMes;

/// <summary>
/// Caso de uso responsável por listar as transações do mês separadas por efetivação.
/// </summary>
public class ListarTransacoesDoMes(
    ITransacaoRepositorio transacaoRepositorio,
    ICategoriaRepositorio categoriaRepositorio)
{
    private readonly ITransacaoRepositorio _transacaoRepositorio = transacaoRepositorio;
    private readonly ICategoriaRepositorio _categoriaRepositorio = categoriaRepositorio;

    /// <summary>
    /// Lista todas as transações do mês e ano informados.
    /// </summary>
    public async Task<ListarTransacoesDoMesResponse> Executar(
        ListarTransacoesDoMesRequest request,
        CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();

        var dataInicio = new DateTime(request.Ano, request.Mes, 1, 0, 0, 0, DateTimeKind.Utc);
        var dataFim = dataInicio.AddMonths(1).AddTicks(-1);

        var transacoes = await _transacaoRepositorio.ObterPorPeriodo(dataInicio, dataFim, cancellationToken).ConfigureAwait(false);
        var categorias = await _categoriaRepositorio.ObterTodos(cancellationToken).ConfigureAwait(false);

        var listaJaPago = transacoes.Where(t => t.EstaPago).Select(t => MapearDto(t, categorias)).ToList();
        var listaPendente = transacoes.Where(t => !t.EstaPago).Select(t => MapearDto(t, categorias)).ToList();

        return new ListarTransacoesDoMesResponse(JaPago: listaJaPago, Pendente: listaPendente);
    }

    private static TransacaoDto MapearDto(Dominio.Entidades.Transacao transacao, List<Dominio.Entidades.Categoria> categorias)
    {
        return new TransacaoDto(
            Id: transacao.Id,
            Descricao: transacao.Descricao.ToString(),
            Valor: transacao.Valor.Valor,
            Data: transacao.Data,
            Tipo: transacao.Tipo.ToString(),
            MetodoPagamento: transacao.Metodo.ToString(),
            EstaPago: transacao.EstaPago,
            CategoriaNome: categorias.FirstOrDefault(c => c.Id == transacao.CategoriaId)?.Nome.Valor ?? "Categoria não encontrada",
            ContaId: transacao.ContaId,
            CartaoId: transacao.CartaoId,
            FaturaId: transacao.FaturaId,
            NumeroParcela: transacao.NumeroParcela,
            TotalParcelas: transacao.TotalParcelas,
            DataCompraOriginal: transacao.DataCompraOriginal,
            GrupoParcelamentoId: transacao.GrupoParcelamentoId,
            DespesaRecorrenteId: transacao.DespesaRecorrenteId
        );
    }
}

/// <summary>
/// Representação de saída de uma transação listada no mês.
/// </summary>
public record TransacaoDto(
    Guid Id,
    string Descricao,
    decimal Valor,
    DateTime Data,
    string Tipo,
    string MetodoPagamento,
    bool EstaPago,
    string CategoriaNome,
    Guid? ContaId = null,
    Guid? CartaoId = null,
    Guid? FaturaId = null,
    int? NumeroParcela = null,
    int? TotalParcelas = null,
    DateTime? DataCompraOriginal = null,
    Guid? GrupoParcelamentoId = null,
    Guid? DespesaRecorrenteId = null
);
