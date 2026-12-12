using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ControlMediciones.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class PuestaMarchaChecklist : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "TareasPuestaMarcha",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    ViviendaId = table.Column<Guid>(type: "uuid", nullable: false),
                    Clave = table.Column<string>(type: "character varying(80)", maxLength: 80, nullable: false),
                    Completada = table.Column<bool>(type: "boolean", nullable: false),
                    CreatedAtUtc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    UpdatedAtUtc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_TareasPuestaMarcha", x => x.Id);
                    table.ForeignKey(
                        name: "FK_TareasPuestaMarcha_Viviendas_ViviendaId",
                        column: x => x.ViviendaId,
                        principalTable: "Viviendas",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_TareasPuestaMarcha_ViviendaId_Clave",
                table: "TareasPuestaMarcha",
                columns: new[] { "ViviendaId", "Clave" },
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "TareasPuestaMarcha");
        }
    }
}
