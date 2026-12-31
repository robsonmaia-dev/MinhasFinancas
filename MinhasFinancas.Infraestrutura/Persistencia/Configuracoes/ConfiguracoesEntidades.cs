using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using MinhasFinancas.Dominio.Entidades;
using MinhasFinancas.Infraestrutura.Persistencia.Conversores;

namespace MinhasFinancas.Infraestrutura.Persistencia.Configuracoes;

/// <summary>
/// Configuração Fluent API da entidade <see cref="Conta"/>.
/// </summary>
public class ContaConfiguracao : IEntityTypeConfiguration<Conta>
{
    public void Configure(EntityTypeBuilder<Conta> builder)
    {
        builder.ToTable("contas");
        builder.HasKey(c => c.Id);
        builder.Property(c => c.Nome).HasMaxLength(150).IsRequired();
        builder.Property(c => c.Saldo).HasPrecision(18, 2).IsRequired();
        builder.Property(c => c.PermiteSaldoNegativo).IsRequired();
        builder.Property(c => c.Ambiente).HasConversion<int>().IsRequired();
        builder.HasIndex(c => c.Ambiente);
    }
}

/// <summary>
/// Configuração Fluent API da entidade <see cref="CartaoCredito"/>.
/// </summary>
public class CartaoCreditoConfiguracao : IEntityTypeConfiguration<CartaoCredito>
{
    public void Configure(EntityTypeBuilder<CartaoCredito> builder)
    {
        builder.ToTable("cartoes_credito");
        builder.HasKey(c => c.Id);
        builder.Property(c => c.Nome).HasMaxLength(150).IsRequired();
        builder.Property(c => c.Limite).HasConversion(ConversoresDominio.ValorMonetario).HasPrecision(18, 2).IsRequired();
        builder.Property(c => c.FaturaAtual).HasConversion(ConversoresDominio.ValorMonetario).HasPrecision(18, 2).IsRequired();
        builder.Property(c => c.DiaFechamento).HasConversion(ConversoresDominio.DiaMes).IsRequired();
        builder.Property(c => c.DiaVencimento).HasConversion(ConversoresDominio.DiaMes).IsRequired();
        builder.Property(c => c.ContaPagamentoPadraoId);
        builder.Property(c => c.Ambiente).HasConversion<int>().IsRequired();
        builder.HasIndex(c => c.Ambiente);
    }
}

/// <summary>
/// Configuração Fluent API da entidade <see cref="FaturaCartao"/>.
/// </summary>
public class FaturaCartaoConfiguracao : IEntityTypeConfiguration<FaturaCartao>
{
    public void Configure(EntityTypeBuilder<FaturaCartao> builder)
    {
        builder.ToTable("faturas_cartao");
        builder.HasKey(f => f.Id);
        builder.Property(f => f.CartaoId).IsRequired();
        builder.Property(f => f.Ano).IsRequired();
        builder.Property(f => f.Mes).IsRequired();
        builder.Property(f => f.DataFechamento).IsRequired();
        builder.Property(f => f.DataVencimento).IsRequired();
        builder.Property(f => f.Status).HasConversion<int>().IsRequired();
        builder.Property(f => f.ValorTotal).HasConversion(ConversoresDominio.ValorMonetario).HasPrecision(18, 2).IsRequired();
        builder.Property(f => f.ValorPago).HasConversion(ConversoresDominio.ValorMonetarioOpcional).HasPrecision(18, 2);
        builder.Property(f => f.DataPagamento);
        builder.Property(f => f.ContaPagamentoId);
        builder.Property(f => f.Ambiente).HasConversion<int>().IsRequired();

        builder.HasIndex(f => new { f.CartaoId, f.Ano, f.Mes, f.Ambiente }).IsUnique();
        builder.HasIndex(f => new { f.Ambiente, f.DataVencimento });
    }
}

/// <summary>
/// Configuração Fluent API da entidade <see cref="Categoria"/>.
/// </summary>
public class CategoriaConfiguracao : IEntityTypeConfiguration<Categoria>
{
    public void Configure(EntityTypeBuilder<Categoria> builder)
    {
        builder.ToTable("categorias");
        builder.HasKey(c => c.Id);
        builder.Property(c => c.Nome).HasConversion(ConversoresDominio.Texto).HasMaxLength(150).IsRequired();
        builder.Property(c => c.MetaMensal).HasConversion(ConversoresDominio.ValorMonetarioOpcional).HasPrecision(18, 2);
        builder.Property(c => c.Ativa).HasDefaultValue(true).IsRequired();
        builder.Property(c => c.Ambiente).HasConversion<int>().IsRequired();
        builder.HasIndex(c => c.Ambiente);
    }
}

/// <summary>
/// Configuração Fluent API da entidade <see cref="Transacao"/>.
/// </summary>
public class TransacaoConfiguracao : IEntityTypeConfiguration<Transacao>
{
    public void Configure(EntityTypeBuilder<Transacao> builder)
    {
        builder.ToTable("transacoes");
        builder.HasKey(t => t.Id);
        builder.Property(t => t.Descricao).HasConversion(ConversoresDominio.Texto).HasMaxLength(250).IsRequired();
        builder.Property(t => t.Valor).HasConversion(ConversoresDominio.ValorMonetario).HasPrecision(18, 2).IsRequired();
        builder.Property(t => t.ValorDesconto).HasConversion(ConversoresDominio.ValorMonetarioOpcional).HasPrecision(18, 2);
        builder.Property(t => t.Data).IsRequired();
        builder.Property(t => t.DataCompraOriginal);
        builder.Property(t => t.Tipo).HasConversion<int>().IsRequired();
        builder.Property(t => t.Metodo).HasConversion<int>().IsRequired();
        builder.Property(t => t.EstaPago).IsRequired();
        builder.Property(t => t.AjustePositivo).IsRequired();
        builder.Property(t => t.DataEfetivacao);
        builder.Property(t => t.ContaId);
        builder.Property(t => t.CartaoId);
        builder.Property(t => t.CategoriaId);
        builder.Property(t => t.FaturaId);
        builder.Property(t => t.NumeroParcela);
        builder.Property(t => t.TotalParcelas);
        builder.Property(t => t.GrupoParcelamentoId);
        builder.Property(t => t.DespesaRecorrenteId);
        builder.Property(t => t.Ambiente).HasConversion<int>().IsRequired();

        builder.HasIndex(t => new { t.Ambiente, t.Data });
        builder.HasIndex(t => t.FaturaId);
        builder.HasIndex(t => t.ContaId);
        builder.HasIndex(t => t.GrupoParcelamentoId);
        builder.HasIndex(t => t.DespesaRecorrenteId);
    }
}

/// <summary>
/// Configuração Fluent API da entidade <see cref="Transferencia"/>.
/// </summary>
public class TransferenciaConfiguracao : IEntityTypeConfiguration<Transferencia>
{
    public void Configure(EntityTypeBuilder<Transferencia> builder)
    {
        builder.ToTable("transferencias");
        builder.HasKey(t => t.Id);
        builder.Property(t => t.Descricao).HasConversion(ConversoresDominio.Texto).HasMaxLength(250).IsRequired();
        builder.Property(t => t.Valor).HasConversion(ConversoresDominio.ValorMonetario).HasPrecision(18, 2).IsRequired();
        builder.Property(t => t.Data).IsRequired();
        builder.Property(t => t.ContaOrigemId).IsRequired();
        builder.Property(t => t.ContaDestinoId).IsRequired();
        builder.Property(t => t.Ambiente).HasConversion<int>().IsRequired();
        builder.HasIndex(t => new { t.Ambiente, t.Data });
    }
}

/// <summary>
/// Configuração Fluent API da entidade <see cref="DespesaRecorrente"/>.
/// </summary>
public class DespesaRecorrenteConfiguracao : IEntityTypeConfiguration<DespesaRecorrente>
{
    public void Configure(EntityTypeBuilder<DespesaRecorrente> builder)
    {
        builder.ToTable("despesas_recorrentes");
        builder.HasKey(d => d.Id);
        builder.Property(d => d.Tipo).HasConversion<int>().HasDefaultValue(TipoTransacao.Despesa).IsRequired();
        builder.Property(d => d.Descricao).HasConversion(ConversoresDominio.Texto).HasMaxLength(250).IsRequired();
        builder.Property(d => d.ValorEstimado).HasConversion(ConversoresDominio.ValorMonetario).HasPrecision(18, 2).IsRequired();
        builder.Property(d => d.DiaVencimento).HasConversion(ConversoresDominio.DiaMes).IsRequired();
        builder.Property(d => d.CategoriaId);
        builder.Property(d => d.ContaPadraoId);
        builder.Property(d => d.Metodo).HasConversion<int>().IsRequired();
        builder.Property(d => d.CartaoPadraoId);
        builder.Property(d => d.Ativa).IsRequired();
        builder.Property(d => d.TotalParcelas);
        builder.Property(d => d.AnoInicio);
        builder.Property(d => d.MesInicio);
        builder.Property(d => d.Ambiente).HasConversion<int>().IsRequired();
        builder.HasIndex(d => d.Ambiente);
    }
}

/// <summary>
/// Configuração Fluent API da entidade <see cref="Divida"/>.
/// </summary>
public class DividaConfiguracao : IEntityTypeConfiguration<Divida>
{
    public void Configure(EntityTypeBuilder<Divida> builder)
    {
        builder.ToTable("dividas");
        builder.HasKey(d => d.Id);
        builder.Property(d => d.Nome).HasConversion(ConversoresDominio.Texto).HasMaxLength(200).IsRequired();
        builder.Property(d => d.ValorTotalOriginal).HasConversion(ConversoresDominio.ValorMonetario).HasPrecision(18, 2).IsRequired();
        builder.Property(d => d.ValorRealSemJuros).HasConversion(ConversoresDominio.ValorMonetario).HasPrecision(18, 2).IsRequired();
        builder.Property(d => d.SaldoDevedorRealAtual).HasConversion(ConversoresDominio.ValorMonetarioOpcional).HasPrecision(18, 2);
        builder.Property(d => d.TotalParcelas).IsRequired();
        builder.Property(d => d.ParcelasPagas).IsRequired();
        builder.Property(d => d.ValorParcela).HasConversion(ConversoresDominio.ValorMonetario).HasPrecision(18, 2).IsRequired();
        builder.Property(d => d.DiaVencimento).HasConversion(ConversoresDominio.DiaMes).IsRequired();
        builder.Property(d => d.DataInicio).IsRequired();
        builder.Property(d => d.Ambiente).HasConversion<int>().IsRequired();

        builder.HasMany(d => d.Parcelas)
            .WithOne()
            .HasForeignKey(p => p.DividaId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.Navigation(d => d.Parcelas)
            .HasField("_parcelas")
            .UsePropertyAccessMode(PropertyAccessMode.Field);

        builder.HasIndex(d => d.Ambiente);
    }
}

/// <summary>
/// Configuração Fluent API da entidade <see cref="ParcelaDivida"/>.
/// </summary>
public class ParcelaDividaConfiguracao : IEntityTypeConfiguration<ParcelaDivida>
{
    public void Configure(EntityTypeBuilder<ParcelaDivida> builder)
    {
        builder.ToTable("parcelas_divida");
        builder.HasKey(p => p.Id);
        builder.Property(p => p.DividaId).IsRequired();
        builder.Property(p => p.NumeroParcela).IsRequired();
        builder.Property(p => p.DataVencimentoOriginal).IsRequired();
        builder.Property(p => p.ValorOriginal).HasConversion(ConversoresDominio.ValorMonetario).HasPrecision(18, 2).IsRequired();
        builder.Property(p => p.Status).HasConversion<int>().IsRequired();
        builder.Property(p => p.ValorPago).HasConversion(ConversoresDominio.ValorMonetarioOpcional).HasPrecision(18, 2);
        builder.Property(p => p.ValorDesconto).HasConversion(ConversoresDominio.ValorMonetarioOpcional).HasPrecision(18, 2);
        builder.Property(p => p.ValorAcrescimo).HasConversion(ConversoresDominio.ValorMonetarioOpcional).HasPrecision(18, 2);
        builder.Property(p => p.DataPagamento);
        builder.Property(p => p.TransacaoId);
        builder.Property(p => p.Ambiente).HasConversion<int>().IsRequired();

        builder.HasIndex(p => new { p.DividaId, p.NumeroParcela }).IsUnique();
        builder.HasIndex(p => p.Ambiente);
    }
}

/// <summary>
/// Configuração Fluent API da entidade <see cref="Investimento"/>.
/// </summary>
public class InvestimentoConfiguracao : IEntityTypeConfiguration<Investimento>
{
    public void Configure(EntityTypeBuilder<Investimento> builder)
    {
        builder.ToTable("investimentos");
        builder.HasKey(i => i.Id);
        builder.Property(i => i.Nome).HasConversion(ConversoresDominio.Texto).HasMaxLength(200).IsRequired();
        builder.Property(i => i.Descricao).HasMaxLength(300);
        builder.Property(i => i.ValorInicial).HasConversion(ConversoresDominio.ValorMonetario).HasPrecision(18, 2).IsRequired();
        builder.Property(i => i.TotalAportado).HasConversion(ConversoresDominio.ValorMonetario).HasPrecision(18, 2).IsRequired();
        builder.Property(i => i.TotalResgatado).HasConversion(ConversoresDominio.ValorMonetario).HasPrecision(18, 2).IsRequired();
        builder.Property(i => i.Saldo).HasConversion(ConversoresDominio.ValorMonetario).HasPrecision(18, 2).IsRequired();
        builder.Property(i => i.Meta).HasConversion(ConversoresDominio.ValorMonetarioOpcional).HasPrecision(18, 2);
        builder.Property(i => i.DataMeta);
        builder.Property(i => i.Ambiente).HasConversion<int>().IsRequired();
        builder.Ignore(i => i.ValorInvestidoLiquido);
        builder.Ignore(i => i.RendimentoAcumulado);
        builder.HasIndex(i => i.Ambiente);
    }
}

/// <summary>
/// Configuração Fluent API da entidade <see cref="AporteInvestimento"/>.
/// </summary>
public class AporteInvestimentoConfiguracao : IEntityTypeConfiguration<AporteInvestimento>
{
    public void Configure(EntityTypeBuilder<AporteInvestimento> builder)
    {
        builder.ToTable("aportes_investimento");
        builder.HasKey(a => a.Id);
        builder.Property(a => a.InvestimentoId).IsRequired();
        builder.Property(a => a.Data).IsRequired();
        builder.Property(a => a.Valor).HasConversion(ConversoresDominio.ValorMonetario).HasPrecision(18, 2).IsRequired();
        builder.Property(a => a.Tipo).HasConversion<int>().IsRequired();
        builder.Property(a => a.ContaId);
        builder.Property(a => a.Observacao).HasMaxLength(300);
        builder.Property(a => a.Ambiente).HasConversion<int>().IsRequired();

        builder.HasIndex(a => new { a.Ambiente, a.InvestimentoId });
    }
}
