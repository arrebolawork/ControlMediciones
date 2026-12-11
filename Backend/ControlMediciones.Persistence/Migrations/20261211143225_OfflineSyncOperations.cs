using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ControlMediciones.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class OfflineSyncOperations : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "Revision",
                table: "Inspecciones",
                type: "int",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.CreateTable(
                name: "OperacionesSincronizacion",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    OperationId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    UserId = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: false),
                    InspectionId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    ResultingRevision = table.Column<int>(type: "int", nullable: false),
                    AppliedAtUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    CreatedAtUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    UpdatedAtUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_OperacionesSincronizacion", x => x.Id);
                });

            migrationBuilder.CreateIndex(
                name: "IX_OperacionesSincronizacion_InspectionId",
                table: "OperacionesSincronizacion",
                column: "InspectionId");

            migrationBuilder.CreateIndex(
                name: "IX_OperacionesSincronizacion_UserId_OperationId",
                table: "OperacionesSincronizacion",
                columns: new[] { "UserId", "OperationId" },
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "OperacionesSincronizacion");

            migrationBuilder.DropColumn(
                name: "Revision",
                table: "Inspecciones");
        }
    }
}
