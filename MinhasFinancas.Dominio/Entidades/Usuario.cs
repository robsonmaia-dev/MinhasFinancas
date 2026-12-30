namespace MinhasFinancas.Dominio.Entidades;

/// <summary>
/// Representa um usuário autenticado do sistema com permissões de administração e homologação.
/// </summary>
public class Usuario
{
    /// <summary>
    /// Identificador único do usuário.
    /// </summary>
    public Guid Id { get; private set; } = Guid.NewGuid();

    /// <summary>
    /// Nome de exibição do usuário.
    /// </summary>
    public string Nome { get; private set; }

    /// <summary>
    /// Endereço de e-mail normalizado usado no login.
    /// </summary>
    public string Email { get; private set; }

    /// <summary>
    /// Hash seguro da senha do usuário.
    /// </summary>
    public string SenhaHash { get; private set; }

    /// <summary>
    /// Indica se o usuário possui privilégios administrativos para gerenciar usuários.
    /// </summary>
    public bool Admin { get; private set; }

    /// <summary>
    /// Indica se o usuário pode alternar para o ambiente de Homologação.
    /// </summary>
    public bool PodeUsarHomologacao { get; private set; }

    /// <summary>
    /// Indica se o usuário está ativo para autenticar.
    /// </summary>
    public bool Ativo { get; private set; } = true;

    /// <summary>
    /// Data de criação do usuário em UTC.
    /// </summary>
    public DateTime CriadoEm { get; private set; } = DateTime.UtcNow;

    private Usuario()
    {
        Nome = string.Empty;
        Email = string.Empty;
        SenhaHash = string.Empty;
    }

    /// <summary>
    /// Inicializa uma nova instância de <see cref="Usuario"/>.
    /// </summary>
    public Usuario(
        string nome,
        string email,
        string senhaHash,
        bool admin = false,
        bool podeUsarHomologacao = false)
    {
        if (string.IsNullOrWhiteSpace(nome))
            throw new ArgumentException("O nome do usuário não pode estar vazio.", nameof(nome));

        if (string.IsNullOrWhiteSpace(email) || !email.Contains('@'))
            throw new ArgumentException("Informe um e-mail válido.", nameof(email));

        if (string.IsNullOrWhiteSpace(senhaHash))
            throw new ArgumentException("O hash da senha é obrigatório.", nameof(senhaHash));

        Nome = nome.Trim();
        Email = email.Trim().ToLowerInvariant();
        SenhaHash = senhaHash;
        Admin = admin;
        PodeUsarHomologacao = podeUsarHomologacao;
    }

    /// <summary>
    /// Atualiza o hash da senha do usuário.
    /// </summary>
    public void AlterarSenha(string novoSenhaHash)
    {
        if (string.IsNullOrWhiteSpace(novoSenhaHash))
            throw new ArgumentException("O novo hash da senha é obrigatório.", nameof(novoSenhaHash));

        SenhaHash = novoSenhaHash;
    }

    /// <summary>
    /// Atualiza as permissões administrativas e de homologação do usuário.
    /// </summary>
    public void AlterarPermissoes(bool admin, bool podeUsarHomologacao)
    {
        Admin = admin;
        PodeUsarHomologacao = podeUsarHomologacao;
    }

    /// <summary>
    /// Desativa o acesso do usuário.
    /// </summary>
    public void Desativar()
    {
        Ativo = false;
    }

    /// <summary>
    /// Reativa o acesso do usuário.
    /// </summary>
    public void Reativar()
    {
        Ativo = true;
    }
}
