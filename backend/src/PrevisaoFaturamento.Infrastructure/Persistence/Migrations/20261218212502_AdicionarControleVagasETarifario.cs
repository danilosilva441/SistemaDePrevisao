using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace PrevisaoFaturamento.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AdicionarControleVagasETarifario : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<bool>(
                name: "PossuiControleVagas",
                table: "Unidades",
                type: "INTEGER",
                nullable: false,
                defaultValue: false);

            migrationBuilder.CreateTable(
                name: "CoresLocalizacoesVagas",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "TEXT", nullable: false),
                    UnidadeId = table.Column<Guid>(type: "TEXT", nullable: false),
                    Localizacao = table.Column<string>(type: "TEXT", maxLength: 60, nullable: false),
                    CorFundoHex = table.Column<string>(type: "TEXT", maxLength: 7, nullable: false),
                    OrdemExibicao = table.Column<int>(type: "INTEGER", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_CoresLocalizacoesVagas", x => x.Id);
                    table.ForeignKey(
                        name: "FK_CoresLocalizacoesVagas_Unidades_UnidadeId",
                        column: x => x.UnidadeId,
                        principalTable: "Unidades",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "PlanosMensalistas",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "TEXT", nullable: false),
                    UnidadeId = table.Column<Guid>(type: "TEXT", nullable: false),
                    Nome = table.Column<string>(type: "TEXT", maxLength: 100, nullable: false),
                    ValorMensal = table.Column<decimal>(type: "TEXT", precision: 18, scale: 2, nullable: false),
                    QuantidadeAtivos = table.Column<int>(type: "INTEGER", nullable: false),
                    Ativo = table.Column<bool>(type: "INTEGER", nullable: false),
                    AtualizadoEm = table.Column<DateTime>(type: "TEXT", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_PlanosMensalistas", x => x.Id);
                    table.ForeignKey(
                        name: "FK_PlanosMensalistas_Unidades_UnidadeId",
                        column: x => x.UnidadeId,
                        principalTable: "Unidades",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "TarifasOperacoes",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "TEXT", nullable: false),
                    UnidadeId = table.Column<Guid>(type: "TEXT", nullable: false),
                    ValorPrimeiraHora = table.Column<decimal>(type: "TEXT", precision: 18, scale: 2, nullable: false),
                    ValorHoraAdicional = table.Column<decimal>(type: "TEXT", precision: 18, scale: 2, nullable: false),
                    ValorDiaria = table.Column<decimal>(type: "TEXT", precision: 18, scale: 2, nullable: false),
                    HorasDiaria = table.Column<int>(type: "INTEGER", nullable: false),
                    ToleranciaMinutos = table.Column<int>(type: "INTEGER", nullable: false),
                    Observacoes = table.Column<string>(type: "TEXT", maxLength: 500, nullable: true),
                    AtualizadoEm = table.Column<DateTime>(type: "TEXT", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_TarifasOperacoes", x => x.Id);
                    table.ForeignKey(
                        name: "FK_TarifasOperacoes_Unidades_UnidadeId",
                        column: x => x.UnidadeId,
                        principalTable: "Unidades",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "VagasEstacionamento",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "TEXT", nullable: false),
                    UnidadeId = table.Column<Guid>(type: "TEXT", nullable: false),
                    Numero = table.Column<int>(type: "INTEGER", nullable: false),
                    Localizacao = table.Column<string>(type: "TEXT", maxLength: 60, nullable: false),
                    Sala = table.Column<string>(type: "TEXT", maxLength: 60, nullable: false),
                    Empresa = table.Column<string>(type: "TEXT", maxLength: 150, nullable: false),
                    Tipo = table.Column<int>(type: "INTEGER", nullable: false),
                    AtualizadoEm = table.Column<DateTime>(type: "TEXT", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_VagasEstacionamento", x => x.Id);
                    table.ForeignKey(
                        name: "FK_VagasEstacionamento_Unidades_UnidadeId",
                        column: x => x.UnidadeId,
                        principalTable: "Unidades",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_CoresLocalizacoesVagas_UnidadeId_Localizacao",
                table: "CoresLocalizacoesVagas",
                columns: new[] { "UnidadeId", "Localizacao" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_PlanosMensalistas_UnidadeId_Nome",
                table: "PlanosMensalistas",
                columns: new[] { "UnidadeId", "Nome" });

            migrationBuilder.CreateIndex(
                name: "IX_TarifasOperacoes_UnidadeId",
                table: "TarifasOperacoes",
                column: "UnidadeId",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_VagasEstacionamento_UnidadeId_Localizacao_Sala",
                table: "VagasEstacionamento",
                columns: new[] { "UnidadeId", "Localizacao", "Sala" });

            migrationBuilder.CreateIndex(
                name: "IX_VagasEstacionamento_UnidadeId_Numero",
                table: "VagasEstacionamento",
                columns: new[] { "UnidadeId", "Numero" },
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "CoresLocalizacoesVagas");

            migrationBuilder.DropTable(
                name: "PlanosMensalistas");

            migrationBuilder.DropTable(
                name: "TarifasOperacoes");

            migrationBuilder.DropTable(
                name: "VagasEstacionamento");

            migrationBuilder.DropColumn(
                name: "PossuiControleVagas",
                table: "Unidades");
        }
    }
}
