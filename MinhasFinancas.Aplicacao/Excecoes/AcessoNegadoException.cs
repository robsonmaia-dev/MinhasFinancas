namespace MinhasFinancas.Aplicacao.Excecoes;

/// <summary>
/// Exceção lançada quando um usuário autenticado não possui permissão para o recurso ou ambiente solicitado.
/// </summary>
public class AcessoNegadoException(string mensagem) : Exception(mensagem)
{
}
