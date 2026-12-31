using System.Text.RegularExpressions;
using MinhasFinancas.Aplicacao.Interfaces;
using MinhasFinancas.Dominio.Entidades;
using MinhasFinancas.Dominio.ObjetosValor;

namespace MinhasFinancas.Aplicacao.CasosDeUso.GerenciarTransacoes;

/// <summary>
/// Dados necessários para editar uma transação e opcionalmente suas ocorrências futuras do mesmo contrato.
/// </summary>
public record EditarTransacaoRequest(
    Guid TransacaoId,
    string Descricao,
    decimal Valor,
    DateTime Data,
    Guid? ContaId = null,
    Guid? CategoriaId = null,
    bool AplicarAosFuturos = false,
    int? QuantidadeMesesFrente = null
);

/// <summary>
/// Dados para exclusão segura de uma transação ou parcelas em aberto no cartão.
/// </summary>
public record ExcluirTransacaoRequest(
    Guid TransacaoId,
    bool ExcluirTodasParcelasEmAberto = false
);

/// <summary>
/// Resultado da exclusão de transações informando quantas foram excluídas e quantas preservadas por estarem em fatura paga.
/// </summary>
public record ExcluirTransacaoResponse(
    int QuantidadeExcluida,
    int QuantidadePreservadaPorFaturaPaga
);

/// <summary>
/// Caso de uso responsável por editar transações ajustando saldos de conta, faturas abertas, parcelas futuras e recorrência base.
/// </summary>
public class EditarTransacao(
    ITransacaoRepositorio transacaoRepositorio,
    IContaRepositorio contaRepositorio,
    IFaturaCartaoRepositorio faturaCartaoRepositorio,
    IDespesaRecorrenteRepositorio despesaRecorrenteRepositorio,
    IUnitOfWork unitOfWork)
{
    private static readonly Regex RegexSufixoParcela = new(@"\s*\(\d+/\d+\)$", RegexOptions.Compiled);

    private readonly ITransacaoRepositorio _transacaoRepositorio = transacaoRepositorio;
    private readonly IContaRepositorio _contaRepositorio = contaRepositorio;
    private readonly IFaturaCartaoRepositorio _faturaCartaoRepositorio = faturaCartaoRepositorio;
    private readonly IDespesaRecorrenteRepositorio _despesaRecorrenteRepositorio = despesaRecorrenteRepositorio;
    private readonly IUnitOfWork _unitOfWork = unitOfWork;

    /// <summary>
    /// Executa a edição da transação e, quando solicitado, replica para os meses futuros pendentes do mesmo vínculo.
    /// </summary>
    public async Task<int> Executar(EditarTransacaoRequest request, CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();

        if (request.QuantidadeMesesFrente.HasValue && request.QuantidadeMesesFrente.Value < 1)
            throw new ArgumentException("A quantidade de meses deve ser maior ou igual a 1.", nameof(request));

        var transacao = await _transacaoRepositorio.ObterPorId(request.TransacaoId, cancellationToken).ConfigureAwait(false)
                        ?? throw new KeyNotFoundException("Transação não encontrada!");

        if (transacao.Tipo == TipoTransacao.Ajuste)
            throw new InvalidOperationException("Ajustes de saldo devem ser excluídos e refeitos, não editados diretamente.");

        var dataOriginal = transacao.Data;
        var novoValor = new ValorMonetario(request.Valor);

        await AtualizarTransacaoUnica(
            transacao,
            new Texto(request.Descricao),
            novoValor,
            request.Data,
            request.ContaId,
            request.CategoriaId,
            cancellationToken).ConfigureAwait(false);

        int quantidadeAtualizada = 1;

        if (request.AplicarAosFuturos && (!request.QuantidadeMesesFrente.HasValue || request.QuantidadeMesesFrente.Value > 1))
        {
            List<Transacao> relacionadas = new();
            if (transacao.GrupoParcelamentoId.HasValue)
            {
                relacionadas = await _transacaoRepositorio
                    .ObterPorGrupoParcelamento(transacao.GrupoParcelamentoId.Value, cancellationToken)
                    .ConfigureAwait(false);
            }
            else if (transacao.DespesaRecorrenteId.HasValue)
            {
                relacionadas = await _transacaoRepositorio
                    .ObterPorDespesaRecorrente(transacao.DespesaRecorrenteId.Value, cancellationToken)
                    .ConfigureAwait(false);
            }

            var futurasElegiveis = relacionadas
                .Where(t => t.Id != transacao.Id && !t.EstaPago && t.Data > dataOriginal)
                .OrderBy(t => t.Data)
                .AsEnumerable();

            if (request.QuantidadeMesesFrente.HasValue)
                futurasElegiveis = futurasElegiveis.Take(request.QuantidadeMesesFrente.Value - 1);

            string descricaoBase = RegexSufixoParcela.Replace(request.Descricao.Trim(), string.Empty).Trim();

            foreach (var futura in futurasElegiveis)
            {
                if (futura.Metodo == MetodoPagamento.CartaoCredito && futura.FaturaId.HasValue)
                {
                    var fatura = await _faturaCartaoRepositorio.ObterPorId(futura.FaturaId.Value, cancellationToken).ConfigureAwait(false);
                    if (fatura is not null && fatura.Status == StatusFatura.Paga)
                        continue;

                    if (fatura is not null)
                    {
                        fatura.RemoverLancamento(futura.Valor);
                        fatura.AdicionarLancamento(novoValor);
                        await _faturaCartaoRepositorio.Atualizar(fatura, cancellationToken).ConfigureAwait(false);
                    }
                }

                string descFutura = (futura.NumeroParcela.HasValue && futura.TotalParcelas.HasValue)
                    ? $"{descricaoBase} ({futura.NumeroParcela}/{futura.TotalParcelas})"
                    : request.Descricao.Trim();

                Guid? contaFutura = futura.Metodo == MetodoPagamento.CartaoCredito
                    ? null
                    : (request.ContaId ?? futura.ContaId);

                futura.AtualizarDados(
                    new Texto(descFutura),
                    novoValor,
                    futura.Data,
                    contaFutura,
                    request.CategoriaId ?? futura.CategoriaId);

                await _transacaoRepositorio.Atualizar(futura, cancellationToken).ConfigureAwait(false);
                quantidadeAtualizada++;
            }

            if (!request.QuantidadeMesesFrente.HasValue && transacao.DespesaRecorrenteId.HasValue)
            {
                var recorrente = await _despesaRecorrenteRepositorio
                    .ObterPorId(transacao.DespesaRecorrenteId.Value, cancellationToken)
                    .ConfigureAwait(false);

                if (recorrente is not null)
                {
                    recorrente.AtualizarDados(
                        new Texto(descricaoBase),
                        novoValor,
                        recorrente.DiaVencimento,
                        request.CategoriaId ?? recorrente.CategoriaId,
                        recorrente.Metodo == MetodoPagamento.CartaoCredito ? null : (request.ContaId ?? recorrente.ContaPadraoId),
                        recorrente.Metodo,
                        recorrente.CartaoPadraoId);

                    await _despesaRecorrenteRepositorio.Atualizar(recorrente, cancellationToken).ConfigureAwait(false);
                }
            }
        }

        await _unitOfWork.SalvarAlteracoesAsync(cancellationToken).ConfigureAwait(false);
        return quantidadeAtualizada;
    }

    private async Task AtualizarTransacaoUnica(
        Transacao transacao,
        Texto descricao,
        ValorMonetario novoValor,
        DateTime novaData,
        Guid? contaIdInformada,
        Guid? categoriaId,
        CancellationToken cancellationToken)
    {
        var valorAntigo = transacao.Valor;

        if (transacao.Metodo == MetodoPagamento.CartaoCredito)
        {
            if (transacao.FaturaId.HasValue)
            {
                var fatura = await _faturaCartaoRepositorio.ObterPorId(transacao.FaturaId.Value, cancellationToken).ConfigureAwait(false)
                             ?? throw new KeyNotFoundException("Fatura vinculada à transação não encontrada!");

                if (fatura.Status == StatusFatura.Paga)
                    throw new InvalidOperationException("Não é possível editar lançamento de uma fatura já paga. Estorne o pagamento da fatura antes.");

                fatura.RemoverLancamento(valorAntigo);
                fatura.AdicionarLancamento(novoValor);
                await _faturaCartaoRepositorio.Atualizar(fatura, cancellationToken).ConfigureAwait(false);
            }

            transacao.AtualizarDados(descricao, novoValor, novaData, null, categoriaId);
            await _transacaoRepositorio.Atualizar(transacao, cancellationToken).ConfigureAwait(false);
            return;
        }

        Guid? contaDestinoId = contaIdInformada ?? transacao.ContaId;
        if (transacao.EstaPago)
        {
            if (transacao.ContaId.HasValue)
            {
                var contaAntiga = await _contaRepositorio.ObterPorId(transacao.ContaId.Value, cancellationToken).ConfigureAwait(false)
                                  ?? throw new KeyNotFoundException("Conta original da transação não encontrada!");

                if (transacao.Tipo == TipoTransacao.Despesa)
                    contaAntiga.Creditar(valorAntigo);
                else if (transacao.Tipo == TipoTransacao.Receita)
                    contaAntiga.Debitar(valorAntigo);

                await _contaRepositorio.Atualizar(contaAntiga, cancellationToken).ConfigureAwait(false);
            }

            if (contaDestinoId.HasValue)
            {
                var contaNova = await _contaRepositorio.ObterPorId(contaDestinoId.Value, cancellationToken).ConfigureAwait(false)
                                ?? throw new KeyNotFoundException("Conta informada não encontrada!");

                if (transacao.Tipo == TipoTransacao.Despesa)
                    contaNova.Debitar(novoValor);
                else if (transacao.Tipo == TipoTransacao.Receita)
                    contaNova.Creditar(novoValor);

                await _contaRepositorio.Atualizar(contaNova, cancellationToken).ConfigureAwait(false);
            }
        }

        transacao.AtualizarDados(descricao, novoValor, novaData, contaDestinoId, categoriaId);
        await _transacaoRepositorio.Atualizar(transacao, cancellationToken).ConfigureAwait(false);
    }
}

/// <summary>
/// Caso de uso responsável por estornar a efetivação de uma transação em conta retornando-a para pendente.
/// </summary>
public class EstornarEfetivacaoTransacao(
    ITransacaoRepositorio transacaoRepositorio,
    IContaRepositorio contaRepositorio,
    IUnitOfWork unitOfWork)
{
    private readonly ITransacaoRepositorio _transacaoRepositorio = transacaoRepositorio;
    private readonly IContaRepositorio _contaRepositorio = contaRepositorio;
    private readonly IUnitOfWork _unitOfWork = unitOfWork;

    /// <summary>
    /// Desfaz o impacto no saldo da conta e retorna a transação para pendente.
    /// </summary>
    public async Task Executar(Guid transacaoId, CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();

        var transacao = await _transacaoRepositorio.ObterPorId(transacaoId, cancellationToken).ConfigureAwait(false)
                        ?? throw new KeyNotFoundException("Transação não encontrada!");

        if (transacao.Metodo == MetodoPagamento.CartaoCredito)
            throw new InvalidOperationException("Lançamentos de cartão devem ser estornados pelo estorno do pagamento da fatura.");

        if (transacao.Tipo != TipoTransacao.Despesa && transacao.Tipo != TipoTransacao.Receita)
            throw new InvalidOperationException("Apenas receitas e despesas em conta podem ter efetivação estornada.");

        if (transacao.ContaId is null)
            throw new InvalidOperationException("A transação não possui conta vinculada.");

        var conta = await _contaRepositorio.ObterPorId(transacao.ContaId.Value, cancellationToken).ConfigureAwait(false)
                    ?? throw new KeyNotFoundException("Conta vinculada não encontrada!");

        transacao.EstornarPagamento();

        if (transacao.Tipo == TipoTransacao.Despesa)
            conta.Creditar(transacao.Valor);
        else
            conta.Debitar(transacao.Valor);

        await _contaRepositorio.Atualizar(conta, cancellationToken).ConfigureAwait(false);
        await _transacaoRepositorio.Atualizar(transacao, cancellationToken).ConfigureAwait(false);
        await _unitOfWork.SalvarAlteracoesAsync(cancellationToken).ConfigureAwait(false);
    }
}

/// <summary>
/// Caso de uso responsável por excluir transações de forma segura preservando integridade de contas e faturas pagas.
/// </summary>
public class ExcluirTransacao(
    ITransacaoRepositorio transacaoRepositorio,
    IContaRepositorio contaRepositorio,
    IFaturaCartaoRepositorio faturaCartaoRepositorio,
    IUnitOfWork unitOfWork)
{
    private readonly ITransacaoRepositorio _transacaoRepositorio = transacaoRepositorio;
    private readonly IContaRepositorio _contaRepositorio = contaRepositorio;
    private readonly IFaturaCartaoRepositorio _faturaCartaoRepositorio = faturaCartaoRepositorio;
    private readonly IUnitOfWork _unitOfWork = unitOfWork;

    /// <summary>
    /// Exclui a transação (ou parcelas em aberto do grupo) revertendo o impacto financeiro correspondente.
    /// </summary>
    public async Task<ExcluirTransacaoResponse> Executar(
        ExcluirTransacaoRequest request,
        CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();

        var transacao = await _transacaoRepositorio.ObterPorId(request.TransacaoId, cancellationToken).ConfigureAwait(false)
                        ?? throw new KeyNotFoundException("Transação não encontrada!");

        if (transacao.Metodo == MetodoPagamento.CartaoCredito)
        {
            if (!request.ExcluirTodasParcelasEmAberto || !transacao.GrupoParcelamentoId.HasValue)
            {
                if (transacao.FaturaId.HasValue)
                {
                    var fatura = await _faturaCartaoRepositorio.ObterPorId(transacao.FaturaId.Value, cancellationToken).ConfigureAwait(false)
                                 ?? throw new KeyNotFoundException("Fatura vinculada não encontrada!");

                    if (fatura.Status == StatusFatura.Paga)
                        throw new InvalidOperationException("Não é possível excluir lançamento de uma fatura já paga.");

                    fatura.RemoverLancamento(transacao.Valor);
                    await _faturaCartaoRepositorio.Atualizar(fatura, cancellationToken).ConfigureAwait(false);
                }

                await _transacaoRepositorio.Remover(transacao, cancellationToken).ConfigureAwait(false);
                await _unitOfWork.SalvarAlteracoesAsync(cancellationToken).ConfigureAwait(false);
                return new ExcluirTransacaoResponse(1, 0);
            }

            var parcelasGrupo = await _transacaoRepositorio
                .ObterPorGrupoParcelamento(transacao.GrupoParcelamentoId.Value, cancellationToken)
                .ConfigureAwait(false);

            int excluidas = 0;
            int preservadas = 0;

            foreach (var parcela in parcelasGrupo)
            {
                if (parcela.FaturaId.HasValue)
                {
                    var fatura = await _faturaCartaoRepositorio.ObterPorId(parcela.FaturaId.Value, cancellationToken).ConfigureAwait(false);
                    if (fatura is not null && fatura.Status == StatusFatura.Paga)
                    {
                        preservadas++;
                        continue;
                    }

                    if (fatura is not null)
                    {
                        fatura.RemoverLancamento(parcela.Valor);
                        await _faturaCartaoRepositorio.Atualizar(fatura, cancellationToken).ConfigureAwait(false);
                    }
                }

                await _transacaoRepositorio.Remover(parcela, cancellationToken).ConfigureAwait(false);
                excluidas++;
            }

            if (excluidas > 0)
                await _unitOfWork.SalvarAlteracoesAsync(cancellationToken).ConfigureAwait(false);

            return new ExcluirTransacaoResponse(excluidas, preservadas);
        }

        if (transacao.EstaPago && transacao.ContaId.HasValue)
        {
            var conta = await _contaRepositorio.ObterPorId(transacao.ContaId.Value, cancellationToken).ConfigureAwait(false)
                        ?? throw new KeyNotFoundException("Conta vinculada não encontrada!");

            if (transacao.Tipo == TipoTransacao.Despesa)
                conta.Creditar(transacao.Valor);
            else if (transacao.Tipo == TipoTransacao.Receita)
                conta.Debitar(transacao.Valor);
            else if (transacao.Tipo == TipoTransacao.Ajuste)
            {
                if (transacao.AjustePositivo)
                    conta.Debitar(transacao.Valor);
                else
                    conta.Creditar(transacao.Valor);
            }

            await _contaRepositorio.Atualizar(conta, cancellationToken).ConfigureAwait(false);
        }

        await _transacaoRepositorio.Remover(transacao, cancellationToken).ConfigureAwait(false);
        await _unitOfWork.SalvarAlteracoesAsync(cancellationToken).ConfigureAwait(false);
        return new ExcluirTransacaoResponse(1, 0);
    }
}
