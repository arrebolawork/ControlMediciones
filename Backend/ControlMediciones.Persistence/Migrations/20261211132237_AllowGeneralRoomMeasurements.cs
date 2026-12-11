using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ControlMediciones.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AllowGeneralRoomMeasurements : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_Mediciones_InspeccionId_HabitacionId_PuntoMedicionId",
                table: "Mediciones");

            migrationBuilder.AlterColumn<Guid>(
                name: "HabitacionId",
                table: "Mediciones",
                type: "uniqueidentifier",
                nullable: true,
                oldClrType: typeof(Guid),
                oldType: "uniqueidentifier");

            migrationBuilder.CreateIndex(
                name: "IX_Mediciones_InspeccionId_HabitacionId_PuntoMedicionId",
                table: "Mediciones",
                columns: new[] { "InspeccionId", "HabitacionId", "PuntoMedicionId" },
                unique: true,
                filter: "[HabitacionId] IS NOT NULL");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_Mediciones_InspeccionId_HabitacionId_PuntoMedicionId",
                table: "Mediciones");

            migrationBuilder.AlterColumn<Guid>(
                name: "HabitacionId",
                table: "Mediciones",
                type: "uniqueidentifier",
                nullable: false,
                defaultValue: new Guid("00000000-0000-0000-0000-000000000000"),
                oldClrType: typeof(Guid),
                oldType: "uniqueidentifier",
                oldNullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_Mediciones_InspeccionId_HabitacionId_PuntoMedicionId",
                table: "Mediciones",
                columns: new[] { "InspeccionId", "HabitacionId", "PuntoMedicionId" },
                unique: true);
        }
    }
}
