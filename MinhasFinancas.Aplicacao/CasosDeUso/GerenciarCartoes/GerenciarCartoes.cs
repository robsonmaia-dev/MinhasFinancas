using MinhasFinancas.Aplicacao.Interfaces;
using MinhasFinancas.Dominio.Entidades;
using MinhasFinancas.Dominio.ObjetosValor;
using MinhasFinancas.Dominio.Servicos;

namespace MinhasFinancas.Aplicacao.CasosDeUso.GerenciarCartoes;

/// <summary>
/// Dados necessários para cadastrar um novo cartão de crédito.
/// </summary>
public record CriarCartaoRequest(
    string Nome,
    decimal Limite,
    int DiaFechamento,
    int DiaVencimento,
    Guid? ContaPagamentoPadraoId = null
);

/// <summary>
/// Dados necessários para editar os dados cadastrais e ciclo de um cartão de crédito.
/// </summary>
public record EditarCartaoRequest(
    Guid CartaoId,
    string Nome,
    int DiaFechamento,
    int DiaVencimento,
    Guid? ContaPagamentoPadraoId = null
);

/// <summary>
/// Dados necessários para alterar o limite vigente de um cartão de crédito.
/// </summary>
public record AlterarLimiteCartaoRequest(Guid CartaoId, decimal NovoLimite);

/// <summary>
/// Representação resumida de um cartão com seu limite disponível atual.
/// </summary>
public record CartaoDto(
    Guid Id,
    string Nome,
    decimal Limite,
    decimal LimiteDisponivel,
    int DiaFechamento,
    int DiaVencimento,
    Guid? ContaPagamentoPadraoId
);

/// <summary>
/// Caso de uso responsável por cadastrar um novo cartão de crédito.
/// </summary>
public class CriarCartao(ICartaoRepositorio cartaoRepositorio, IUnitOfWork unitOfWork)
{
    private readonly ICartaoRepositorio _cartaoRepositorio = cartaoRepositorio;
    private readonly IUnitOfWork _unitOfWork = unitOfWork;

    /// <summary>
    /// Cria e persiste um cartão de crédito.
    /// </summary>
    public async Task<CartaoDto> Executar(CriarCartaoRequest request, CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();

        var cartao = new CartaoCredito(
            nome: request.Nome,
            limite: request.Limite,
            diaFechamento: new DiaMes(request.DiaFechamento),
            diaVencimento: new DiaMes(request.DiaVencimento),
            contaPagamentoPadraoId: request.ContaPagamentoPadraoId
        );

        await _cartaoRepositorio.Salvar(cartao, cancellationToken).ConfigureAwait(false);
        await _unitOfWork.SalvarAlteracoesAsync(cancellationToken).ConfigureAwait(false);

        return new CartaoDto(
            cartao.Id,
            cartao.Nome,
            cartao.Limite.Valor,
            cartao.Limite.Valor,
            cartao.DiaFechamento.Valor,
            cartao.DiaVencimento.Valor,
            cartao.ContaPagamentoPadraoId
        );
    }
}

/// <summary>
/// Caso de uso responsável por editar dados de identificação e ciclo de um cartão de crédito.
/// </summary>
public class EditarCartao(ICartaoRepositorio cartaoRepositorio, IUnitOfWork unitOfWork)
{
    private readonly ICartaoRepositorio _cartaoRepositorio = cartaoRepositorio;
    private readonly IUnitOfWork _unitOfWork = unitOfWork;

    /// <summary>
    /// Atualiza o cartão informado.
    /// </summary>
    public async Task Executar(EditarCartaoRequest request, CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();

        var cartao = await _cartaoRepositorio.ObterPorId(request.CartaoId, cancellationToken).ConfigureAwait(false)
                     ?? throw new KeyNotFoundException("Cartão não encontrado!");

        cartao.AtualizarDados(
            request.Nome,
            new DiaMes(request.DiaFechamento),
            new DiaMes(request.DiaVencimento),
            request.ContaPagamentoPadraoId);

        await _cartaoRepositorio.Atualizar(cartao, cancellationToken).ConfigureAwait(false);
        await _unitOfWork.SalvarAlteracoesAsync(cancellationToken).ConfigureAwait(false);
    }
}

/// <summary>
/// Caso de uso responsável por alterar o limite de crédito vigente de um cartão.
/// </summary>
public class AlterarLimiteCartao(ICartaoRepositorio cartaoRepositorio, IUnitOfWork unitOfWork)
{
    private readonly ICartaoRepositorio _cartaoRepositorio = cartaoRepositorio;
    private readonly IUnitOfWork _unitOfWork = unitOfWork;

    /// <summary>
    /// Atualiza o limite vigente do cartão informado.
    /// </summary>
    public async Task Executar(AlterarLimiteCartaoRequest request, CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();

        var cartao = await _cartaoRepositorio.ObterPorId(request.CartaoId, cancellationToken).ConfigureAwait(false)
                     ?? throw new KeyNotFoundException("Cartão não encontrado!");

        cartao.AlterarLimite(new ValorMonetario(request.NovoLimite));
        await _cartaoRepositorio.Atualizar(cartao, cancellationToken).ConfigureAwait(false);
        await _unitOfWork.SalvarAlteracoesAsync(cancellationToken).ConfigureAwait(false);
    }
}

/// <summary>
/// Caso de uso responsável por listar os cartões e seus limites disponíveis.
/// </summary>
public class ListarCartoes(ICartaoRepositorio cartaoRepositorio, IFaturaCartaoRepositorio faturaCartaoRepositorio)
{
    private readonly ICartaoRepositorio _cartaoRepositorio = cartaoRepositorio;
    private readonly IFaturaCartaoRepositorio _faturaCartaoRepositorio = faturaCartaoRepositorio;

    /// <summary>
    /// Retorna os cartões cadastrados com o limite disponível recalculado pelas faturas em aberto.
    /// </summary>
    public async Task<List<CartaoDto>> Executar(CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();

        var cartoes = await _cartaoRepositorio.ObterTodos(cancellationToken).ConfigureAwait(false);
        var faturas = await _faturaCartaoRepositorio.ObterTodas(cancellationToken).ConfigureAwait(false);

        return cartoes
            .Select(c => new CartaoDto(
                c.Id,
                c.Nome,
                c.Limite.Valor,
                CalculadoraFinanceira.CalcularLimiteDisponivelCartao(c, faturas),
                c.DiaFechamento.Valor,
                c.DiaVencimento.Valor,
                c.ContaPagamentoPadraoId))
            .ToList();
    }
}
