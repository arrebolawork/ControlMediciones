using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ControlMediciones.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class ResidentialStateAndRooms : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_Habitaciones_Viviendas_ViviendaId",
                table: "Habitaciones");

            migrationBuilder.AddColumn<string>(
                name: "Estado",
                table: "Viviendas",
                type: "nvarchar(16)",
                maxLength: 16,
                nullable: false,
                defaultValue: "Activa");

            migrationBuilder.AddColumn<string>(
                name: "Observaciones",
                table: "Viviendas",
                type: "nvarchar(2000)",
                maxLength: 2000,
                nullable: true);

            migrationBuilder.AddForeignKey(
                name: "FK_Habitaciones_Viviendas_ViviendaId",
                table: "Habitaciones",
                column: "ViviendaId",
                principalTable: "Viviendas",
                principalColumn: "Id",
                onDelete: ReferentialAction.Cascade);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_Habitaciones_Viviendas_ViviendaId",
                table: "Habitaciones");

            migrationBuilder.DropColumn(
                name: "Estado",
                table: "Viviendas");

            migrationBuilder.DropColumn(
                name: "Observaciones",
                table: "Viviendas");

            migrationBuilder.AddForeignKey(
                name: "FK_Habitaciones_Viviendas_ViviendaId",
                table: "Habitaciones",
                column: "ViviendaId",
                principalTable: "Viviendas",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);
        }
    }
}
