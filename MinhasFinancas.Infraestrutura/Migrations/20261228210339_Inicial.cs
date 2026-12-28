using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace MinhasFinancas.Infraestrutura.Migrations
{
    /// <inheritdoc />
    public partial class Inicial : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "aportes_investimento",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    InvestimentoId = table.Column<Guid>(type: "uuid", nullable: false),
                    Data = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    Valor = table.Column<decimal>(type: "numeric(18,2)", precision: 18, scale: 2, nullable: false),
                    Tipo = table.Column<int>(type: "integer", nullable: false),
                    ContaId = table.Column<Guid>(type: "uuid", nullable: true),
                    Observacao = table.Column<string>(type: "character varying(300)", maxLength: 300, nullable: true),
                    Ambiente = table.Column<int>(type: "integer", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_aportes_investimento", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "cartoes_credito",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    Nome = table.Column<string>(type: "character varying(150)", maxLength: 150, nullable: false),
                    Limite = table.Column<decimal>(type: "numeric(18,2)", precision: 18, scale: 2, nullable: false),
                    FaturaAtual = table.Column<decimal>(type: "numeric(18,2)", precision: 18, scale: 2, nullable: false),
                    DiaFechamento = table.Column<int>(type: "integer", nullable: false),
                    DiaVencimento = table.Column<int>(type: "integer", nullable: false),
                    ContaPagamentoPadraoId = table.Column<Guid>(type: "uuid", nullable: true),
                    Ambiente = table.Column<int>(type: "integer", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_cartoes_credito", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "categorias",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    Nome = table.Column<string>(type: "character varying(150)", maxLength: 150, nullable: false),
                    MetaMensal = table.Column<decimal>(type: "numeric(18,2)", precision: 18, scale: 2, nullable: true),
                    Ambiente = table.Column<int>(type: "integer", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_categorias", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "contas",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    Nome = table.Column<string>(type: "character varying(150)", maxLength: 150, nullable: false),
                    Saldo = table.Column<decimal>(type: "numeric(18,2)", precision: 18, scale: 2, nullable: false),
                    PermiteSaldoNegativo = table.Column<bool>(type: "boolean", nullable: false),
                    Ambiente = table.Column<int>(type: "integer", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_contas", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "despesas_recorrentes",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    Descricao = table.Column<string>(type: "character varying(250)", maxLength: 250, nullable: false),
                    ValorEstimado = table.Column<decimal>(type: "numeric(18,2)", precision: 18, scale: 2, nullable: false),
                    DiaVencimento = table.Column<int>(type: "integer", nullable: false),
                    CategoriaId = table.Column<Guid>(type: "uuid", nullable: false),
                    ContaPadraoId = table.Column<Guid>(type: "uuid", nullable: true),
                    Metodo = table.Column<int>(type: "integer", nullable: false),
                    CartaoPadraoId = table.Column<Guid>(type: "uuid", nullable: true),
                    Ativa = table.Column<bool>(type: "boolean", nullable: false),
                    TotalParcelas = table.Column<int>(type: "integer", nullable: true),
                    AnoInicio = table.Column<int>(type: "integer", nullable: true),
                    MesInicio = table.Column<int>(type: "integer", nullable: true),
                    Ambiente = table.Column<int>(type: "integer", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_despesas_recorrentes", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "dividas",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    Nome = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                    ValorTotalOriginal = table.Column<decimal>(type: "numeric(18,2)", precision: 18, scale: 2, nullable: false),
                    ValorRealSemJuros = table.Column<decimal>(type: "numeric(18,2)", precision: 18, scale: 2, nullable: false),
                    SaldoDevedorRealAtual = table.Column<decimal>(type: "numeric(18,2)", precision: 18, scale: 2, nullable: true),
                    TotalParcelas = table.Column<int>(type: "integer", nullable: false),
                    ParcelasPagas = table.Column<int>(type: "integer", nullable: false),
                    ValorParcela = table.Column<decimal>(type: "numeric(18,2)", precision: 18, scale: 2, nullable: false),
                    DiaVencimento = table.Column<int>(type: "integer", nullable: false),
                    DataInicio = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    Ambiente = table.Column<int>(type: "integer", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_dividas", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "faturas_cartao",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    CartaoId = table.Column<Guid>(type: "uuid", nullable: false),
                    Ano = table.Column<int>(type: "integer", nullable: false),
                    Mes = table.Column<int>(type: "integer", nullable: false),
                    DataFechamento = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    DataVencimento = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    Status = table.Column<int>(type: "integer", nullable: false),
                    ValorTotal = table.Column<decimal>(type: "numeric(18,2)", precision: 18, scale: 2, nullable: false),
                    ValorPago = table.Column<decimal>(type: "numeric(18,2)", precision: 18, scale: 2, nullable: true),
                    DataPagamento = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    ContaPagamentoId = table.Column<Guid>(type: "uuid", nullable: true),
                    Ambiente = table.Column<int>(type: "integer", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_faturas_cartao", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "investimentos",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    Nome = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                    ValorInicial = table.Column<decimal>(type: "numeric(18,2)", precision: 18, scale: 2, nullable: false),
                    TotalAportado = table.Column<decimal>(type: "numeric(18,2)", precision: 18, scale: 2, nullable: false),
                    TotalResgatado = table.Column<decimal>(type: "numeric(18,2)", precision: 18, scale: 2, nullable: false),
                    Saldo = table.Column<decimal>(type: "numeric(18,2)", precision: 18, scale: 2, nullable: false),
                    Meta = table.Column<decimal>(type: "numeric(18,2)", precision: 18, scale: 2, nullable: true),
                    DataMeta = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    Ambiente = table.Column<int>(type: "integer", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_investimentos", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "transacoes",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    Descricao = table.Column<string>(type: "character varying(250)", maxLength: 250, nullable: false),
                    Valor = table.Column<decimal>(type: "numeric(18,2)", precision: 18, scale: 2, nullable: false),
                    ValorDesconto = table.Column<decimal>(type: "numeric(18,2)", precision: 18, scale: 2, nullable: true),
                    Data = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    Tipo = table.Column<int>(type: "integer", nullable: false),
                    Metodo = table.Column<int>(type: "integer", nullable: false),
                    EstaPago = table.Column<bool>(type: "boolean", nullable: false),
                    DataEfetivacao = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    ContaId = table.Column<Guid>(type: "uuid", nullable: true),
                    CartaoId = table.Column<Guid>(type: "uuid", nullable: true),
                    CategoriaId = table.Column<Guid>(type: "uuid", nullable: true),
                    FaturaId = table.Column<Guid>(type: "uuid", nullable: true),
                    NumeroParcela = table.Column<int>(type: "integer", nullable: true),
                    TotalParcelas = table.Column<int>(type: "integer", nullable: true),
                    GrupoParcelamentoId = table.Column<Guid>(type: "uuid", nullable: true),
                    DespesaRecorrenteId = table.Column<Guid>(type: "uuid", nullable: true),
                    Ambiente = table.Column<int>(type: "integer", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_transacoes", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "transferencias",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    Descricao = table.Column<string>(type: "character varying(250)", maxLength: 250, nullable: false),
                    Valor = table.Column<decimal>(type: "numeric(18,2)", precision: 18, scale: 2, nullable: false),
                    Data = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    ContaOrigemId = table.Column<Guid>(type: "uuid", nullable: false),
                    ContaDestinoId = table.Column<Guid>(type: "uuid", nullable: false),
                    Ambiente = table.Column<int>(type: "integer", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_transferencias", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "parcelas_divida",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    DividaId = table.Column<Guid>(type: "uuid", nullable: false),
                    NumeroParcela = table.Column<int>(type: "integer", nullable: false),
                    DataVencimentoOriginal = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    ValorOriginal = table.Column<decimal>(type: "numeric(18,2)", precision: 18, scale: 2, nullable: false),
                    Status = table.Column<int>(type: "integer", nullable: false),
                    ValorPago = table.Column<decimal>(type: "numeric(18,2)", precision: 18, scale: 2, nullable: true),
                    ValorDesconto = table.Column<decimal>(type: "numeric(18,2)", precision: 18, scale: 2, nullable: true),
                    ValorAcrescimo = table.Column<decimal>(type: "numeric(18,2)", precision: 18, scale: 2, nullable: true),
                    DataPagamento = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    TransacaoId = table.Column<Guid>(type: "uuid", nullable: true),
                    Ambiente = table.Column<int>(type: "integer", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_parcelas_divida", x => x.Id);
                    table.ForeignKey(
                        name: "FK_parcelas_divida_dividas_DividaId",
                        column: x => x.DividaId,
                        principalTable: "dividas",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_aportes_investimento_Ambiente_InvestimentoId",
                table: "aportes_investimento",
                columns: new[] { "Ambiente", "InvestimentoId" });

            migrationBuilder.CreateIndex(
                name: "IX_cartoes_credito_Ambiente",
                table: "cartoes_credito",
                column: "Ambiente");

            migrationBuilder.CreateIndex(
                name: "IX_categorias_Ambiente",
                table: "categorias",
                column: "Ambiente");

            migrationBuilder.CreateIndex(
                name: "IX_contas_Ambiente",
                table: "contas",
                column: "Ambiente");

            migrationBuilder.CreateIndex(
                name: "IX_despesas_recorrentes_Ambiente",
                table: "despesas_recorrentes",
                column: "Ambiente");

            migrationBuilder.CreateIndex(
                name: "IX_dividas_Ambiente",
                table: "dividas",
                column: "Ambiente");

            migrationBuilder.CreateIndex(
                name: "IX_faturas_cartao_Ambiente_DataVencimento",
                table: "faturas_cartao",
                columns: new[] { "Ambiente", "DataVencimento" });

            migrationBuilder.CreateIndex(
                name: "IX_faturas_cartao_CartaoId_Ano_Mes_Ambiente",
                table: "faturas_cartao",
                columns: new[] { "CartaoId", "Ano", "Mes", "Ambiente" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_investimentos_Ambiente",
                table: "investimentos",
                column: "Ambiente");

            migrationBuilder.CreateIndex(
                name: "IX_parcelas_divida_Ambiente",
                table: "parcelas_divida",
                column: "Ambiente");

            migrationBuilder.CreateIndex(
                name: "IX_parcelas_divida_DividaId_NumeroParcela",
                table: "parcelas_divida",
                columns: new[] { "DividaId", "NumeroParcela" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_transacoes_Ambiente_Data",
                table: "transacoes",
                columns: new[] { "Ambiente", "Data" });

            migrationBuilder.CreateIndex(
                name: "IX_transacoes_ContaId",
                table: "transacoes",
                column: "ContaId");

            migrationBuilder.CreateIndex(
                name: "IX_transacoes_DespesaRecorrenteId",
                table: "transacoes",
                column: "DespesaRecorrenteId");

            migrationBuilder.CreateIndex(
                name: "IX_transacoes_FaturaId",
                table: "transacoes",
                column: "FaturaId");

            migrationBuilder.CreateIndex(
                name: "IX_transferencias_Ambiente_Data",
                table: "transferencias",
                columns: new[] { "Ambiente", "Data" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "aportes_investimento");

            migrationBuilder.DropTable(
                name: "cartoes_credito");

            migrationBuilder.DropTable(
                name: "categorias");

            migrationBuilder.DropTable(
                name: "contas");

            migrationBuilder.DropTable(
                name: "despesas_recorrentes");

            migrationBuilder.DropTable(
                name: "faturas_cartao");

            migrationBuilder.DropTable(
                name: "investimentos");

            migrationBuilder.DropTable(
                name: "parcelas_divida");

            migrationBuilder.DropTable(
                name: "transacoes");

            migrationBuilder.DropTable(
                name: "transferencias");

            migrationBuilder.DropTable(
                name: "dividas");
        }
    }
}
