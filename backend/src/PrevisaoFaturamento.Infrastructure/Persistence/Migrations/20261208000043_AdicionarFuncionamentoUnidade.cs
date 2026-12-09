using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace PrevisaoFaturamento.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AdicionarFuncionamentoUnidade : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "DiasFuncionamento",
                table: "Unidades",
                type: "TEXT",
                maxLength: 20,
                nullable: false,
                defaultValue: "1,2,3,4,5,6");

            migrationBuilder.AddColumn<TimeOnly>(
                name: "HorarioAbertura",
                table: "Unidades",
                type: "TEXT",
                nullable: false,
                defaultValue: new TimeOnly(8, 0, 0));

            migrationBuilder.AddColumn<TimeOnly>(
                name: "HorarioFechamento",
                table: "Unidades",
                type: "TEXT",
                nullable: false,
                defaultValue: new TimeOnly(18, 0, 0));
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "DiasFuncionamento",
                table: "Unidades");

            migrationBuilder.DropColumn(
                name: "HorarioAbertura",
                table: "Unidades");

            migrationBuilder.DropColumn(
                name: "HorarioFechamento",
                table: "Unidades");
        }
    }
}
