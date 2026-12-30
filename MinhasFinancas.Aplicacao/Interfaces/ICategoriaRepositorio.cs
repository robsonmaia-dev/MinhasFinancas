using MinhasFinancas.Dominio.Entidades;

namespace MinhasFinancas.Aplicacao.Interfaces;

/// <summary>
/// Define o contrato de persistência para categorias financeiras.
/// </summary>
public interface ICategoriaRepositorio
{
    /// <summary>
    /// Salva uma nova categoria.
    /// </summary>
    Task Salvar(Categoria entidade, CancellationToken cancellationToken = default);

    /// <summary>
    /// Atualiza uma categoria existente.
    /// </summary>
    Task Atualizar(Categoria entidade, CancellationToken cancellationToken = default);

    /// <summary>
    /// Obtém uma categoria pelo seu identificador.
    /// </summary>
    Task<Categoria?> ObterPorId(Guid id, CancellationToken cancellationToken = default);

    /// <summary>
    /// Lista todas as categorias cadastradas.
    /// </summary>
    Task<List<Categoria>> ObterTodos(CancellationToken cancellationToken = default);
}
