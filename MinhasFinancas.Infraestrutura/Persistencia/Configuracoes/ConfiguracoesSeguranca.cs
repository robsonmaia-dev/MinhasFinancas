using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using MinhasFinancas.Dominio.Entidades;

namespace MinhasFinancas.Infraestrutura.Persistencia.Configuracoes;

/// <summary>
/// Configuração Fluent API da entidade <see cref="Usuario"/>.
/// </summary>
public class UsuarioConfiguracao : IEntityTypeConfiguration<Usuario>
{
    public void Configure(EntityTypeBuilder<Usuario> builder)
    {
        builder.ToTable("usuarios");
        builder.HasKey(u => u.Id);
        builder.Property(u => u.Nome).HasMaxLength(150).IsRequired();
        builder.Property(u => u.Email).HasMaxLength(200).IsRequired();
        builder.Property(u => u.SenhaHash).HasMaxLength(300).IsRequired();
        builder.Property(u => u.Admin).IsRequired();
        builder.Property(u => u.PodeUsarHomologacao).IsRequired();
        builder.Property(u => u.Ativo).IsRequired();
        builder.Property(u => u.CriadoEm).IsRequired();

        builder.HasIndex(u => u.Email).IsUnique();
    }
}

/// <summary>
/// Configuração Fluent API da entidade <see cref="RefreshToken"/>.
/// </summary>
public class RefreshTokenConfiguracao : IEntityTypeConfiguration<RefreshToken>
{
    public void Configure(EntityTypeBuilder<RefreshToken> builder)
    {
        builder.ToTable("refresh_tokens");
        builder.HasKey(r => r.Id);
        builder.Property(r => r.UsuarioId).IsRequired();
        builder.Property(r => r.TokenHash).HasMaxLength(128).IsRequired();
        builder.Property(r => r.CriadoEm).IsRequired();
        builder.Property(r => r.ExpiraEm).IsRequired();
        builder.Property(r => r.RevogadoEm);
        builder.Property(r => r.SubstituidoPorTokenHash).HasMaxLength(128);

        builder.HasOne<Usuario>()
            .WithMany()
            .HasForeignKey(r => r.UsuarioId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasIndex(r => r.TokenHash).IsUnique();
        builder.HasIndex(r => r.UsuarioId);
    }
}
