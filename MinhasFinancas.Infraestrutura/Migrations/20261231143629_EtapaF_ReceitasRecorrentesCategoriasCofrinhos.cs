using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace MinhasFinancas.Infraestrutura.Migrations
{
    /// <inheritdoc />
    public partial class EtapaF_ReceitasRecorrentesCategoriasCofrinhos : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "Descricao",
                table: "investimentos",
                type: "character varying(300)",
                maxLength: 300,
                nullable: true);

            migrationBuilder.AlterColumn<Guid>(
                name: "CategoriaId",
                table: "despesas_recorrentes",
                type: "uuid",
                nullable: true,
                oldClrType: typeof(Guid),
                oldType: "uuid");

            migrationBuilder.AddColumn<int>(
                name: "Tipo",
                table: "despesas_recorrentes",
                type: "integer",
                nullable: false,
                defaultValue: 1);

            migrationBuilder.AddColumn<bool>(
                name: "Ativa",
                table: "categorias",
                type: "boolean",
                nullable: false,
                defaultValue: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "Descricao",
                table: "investimentos");

            migrationBuilder.DropColumn(
                name: "Tipo",
                table: "despesas_recorrentes");

            migrationBuilder.DropColumn(
                name: "Ativa",
                table: "categorias");

            migrationBuilder.AlterColumn<Guid>(
                name: "CategoriaId",
                table: "despesas_recorrentes",
                type: "uuid",
                nullable: false,
                defaultValue: new Guid("00000000-0000-0000-0000-000000000000"),
                oldClrType: typeof(Guid),
                oldType: "uuid",
                oldNullable: true);
        }
    }
}
