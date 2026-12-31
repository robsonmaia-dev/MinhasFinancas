using MinhasFinancas.Aplicacao.Interfaces;
using MinhasFinancas.Dominio.Entidades;
using MinhasFinancas.Dominio.ObjetosValor;

namespace MinhasFinancas.Aplicacao.CasosDeUso.GerenciarCategorias;

/// <summary>
/// Dados necessários para cadastrar uma nova categoria financeira.
/// </summary>
public record CriarCategoriaRequest(string Nome, decimal? MetaMensal = null);

/// <summary>
/// Dados necessários para editar o nome e a meta mensal de uma categoria.
/// </summary>
public record EditarCategoriaRequest(Guid CategoriaId, string Nome, decimal? MetaMensal = null);

/// <summary>
/// Representação resumida de uma categoria cadastrada.
/// </summary>
public record CategoriaDto(Guid Id, string Nome, decimal? MetaMensal, bool Ativa = true);

/// <summary>
/// Caso de uso responsável por cadastrar uma categoria.
/// </summary>
public class CriarCategoria(ICategoriaRepositorio categoriaRepositorio, IUnitOfWork unitOfWork)
{
    private readonly ICategoriaRepositorio _categoriaRepositorio = categoriaRepositorio;
    private readonly IUnitOfWork _unitOfWork = unitOfWork;

    /// <summary>
    /// Cria e persiste uma nova categoria.
    /// </summary>
    public async Task<CategoriaDto> Executar(CriarCategoriaRequest request, CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();

        ValorMonetario? meta = request.MetaMensal.HasValue ? new ValorMonetario(request.MetaMensal.Value) : null;
        var categoria = new Categoria(new Texto(request.Nome), meta);

        await _categoriaRepositorio.Salvar(categoria, cancellationToken).ConfigureAwait(false);
        await _unitOfWork.SalvarAlteracoesAsync(cancellationToken).ConfigureAwait(false);

        return new CategoriaDto(categoria.Id, categoria.Nome.Valor, categoria.MetaMensal?.Valor, categoria.Ativa);
    }
}

/// <summary>
/// Caso de uso responsável por editar nome e meta mensal de uma categoria existente.
/// </summary>
public class EditarCategoria(ICategoriaRepositorio categoriaRepositorio, IUnitOfWork unitOfWork)
{
    private readonly ICategoriaRepositorio _categoriaRepositorio = categoriaRepositorio;
    private readonly IUnitOfWork _unitOfWork = unitOfWork;

    /// <summary>
    /// Atualiza a categoria informada.
    /// </summary>
    public async Task<CategoriaDto> Executar(EditarCategoriaRequest request, CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();

        var categoria = await _categoriaRepositorio.ObterPorId(request.CategoriaId, cancellationToken).ConfigureAwait(false)
                        ?? throw new KeyNotFoundException("Categoria não encontrada!");

        ValorMonetario? novaMeta = request.MetaMensal.HasValue ? new ValorMonetario(request.MetaMensal.Value) : null;
        categoria.AtualizarDados(new Texto(request.Nome), novaMeta);

        await _categoriaRepositorio.Atualizar(categoria, cancellationToken).ConfigureAwait(false);
        await _unitOfWork.SalvarAlteracoesAsync(cancellationToken).ConfigureAwait(false);

        return new CategoriaDto(categoria.Id, categoria.Nome.Valor, categoria.MetaMensal?.Valor, categoria.Ativa);
    }
}

/// <summary>
/// Caso de uso responsável por desativar uma categoria preservando o histórico antigo.
/// </summary>
public class DesativarCategoria(ICategoriaRepositorio categoriaRepositorio, IUnitOfWork unitOfWork)
{
    private readonly ICategoriaRepositorio _categoriaRepositorio = categoriaRepositorio;
    private readonly IUnitOfWork _unitOfWork = unitOfWork;

    /// <summary>
    /// Desativa a categoria informada.
    /// </summary>
    public async Task Executar(Guid id, CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();

        var categoria = await _categoriaRepositorio.ObterPorId(id, cancellationToken).ConfigureAwait(false)
                        ?? throw new KeyNotFoundException("Categoria não encontrada!");

        categoria.Desativar();
        await _categoriaRepositorio.Atualizar(categoria, cancellationToken).ConfigureAwait(false);
        await _unitOfWork.SalvarAlteracoesAsync(cancellationToken).ConfigureAwait(false);
    }
}

/// <summary>
/// Caso de uso responsável por reativar uma categoria desativada.
/// </summary>
public class ReativarCategoria(ICategoriaRepositorio categoriaRepositorio, IUnitOfWork unitOfWork)
{
    private readonly ICategoriaRepositorio _categoriaRepositorio = categoriaRepositorio;
    private readonly IUnitOfWork _unitOfWork = unitOfWork;

    /// <summary>
    /// Reativa a categoria informada.
    /// </summary>
    public async Task Executar(Guid id, CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();

        var categoria = await _categoriaRepositorio.ObterPorId(id, cancellationToken).ConfigureAwait(false)
                        ?? throw new KeyNotFoundException("Categoria não encontrada!");

        categoria.Reativar();
        await _categoriaRepositorio.Atualizar(categoria, cancellationToken).ConfigureAwait(false);
        await _unitOfWork.SalvarAlteracoesAsync(cancellationToken).ConfigureAwait(false);
    }
}

/// <summary>
/// Caso de uso responsável por listar todas as categorias cadastradas.
/// </summary>
public class ListarCategorias(ICategoriaRepositorio categoriaRepositorio)
{
    private readonly ICategoriaRepositorio _categoriaRepositorio = categoriaRepositorio;

    /// <summary>
    /// Retorna a lista de categorias cadastradas.
    /// </summary>
    public async Task<List<CategoriaDto>> Executar(CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();

        var categorias = await _categoriaRepositorio.ObterTodos(cancellationToken).ConfigureAwait(false);
        return categorias
            .Select(c => new CategoriaDto(c.Id, c.Nome.Valor, c.MetaMensal?.Valor, c.Ativa))
            .ToList();
    }
}
