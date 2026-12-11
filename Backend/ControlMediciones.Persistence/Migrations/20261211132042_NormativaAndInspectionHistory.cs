using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ControlMediciones.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class NormativaAndInspectionHistory : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<Guid>(
                name: "TipoHabitacionId",
                table: "Habitaciones",
                type: "uniqueidentifier",
                nullable: true);

            migrationBuilder.CreateTable(
                name: "Auditoria",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    EntityType = table.Column<string>(type: "nvarchar(80)", maxLength: 80, nullable: false),
                    EntityId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    ActorId = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: false),
                    Action = table.Column<string>(type: "nvarchar(40)", maxLength: 40, nullable: false),
                    Field = table.Column<string>(type: "nvarchar(80)", maxLength: 80, nullable: false),
                    OldValue = table.Column<string>(type: "nvarchar(4000)", maxLength: 4000, nullable: true),
                    NewValue = table.Column<string>(type: "nvarchar(4000)", maxLength: 4000, nullable: true),
                    OccurredAtUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    CreatedAtUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    UpdatedAtUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Auditoria", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "TiposHabitacion",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Codigo = table.Column<string>(type: "nvarchar(40)", maxLength: 40, nullable: false),
                    Nombre = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    Activo = table.Column<bool>(type: "bit", nullable: false),
                    CreatedAtUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    UpdatedAtUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_TiposHabitacion", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "VersionesNormativa",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Codigo = table.Column<string>(type: "nvarchar(40)", maxLength: 40, nullable: false),
                    Nombre = table.Column<string>(type: "nvarchar(160)", maxLength: 160, nullable: false),
                    VigenteDesde = table.Column<DateOnly>(type: "date", nullable: false),
                    VigenteHasta = table.Column<DateOnly>(type: "date", nullable: true),
                    Estado = table.Column<string>(type: "nvarchar(16)", maxLength: 16, nullable: false),
                    CreatedAtUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    UpdatedAtUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_VersionesNormativa", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "PuntosMedicion",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Codigo = table.Column<string>(type: "nvarchar(40)", maxLength: 40, nullable: false),
                    Nombre = table.Column<string>(type: "nvarchar(120)", maxLength: 120, nullable: false),
                    Tipo = table.Column<string>(type: "nvarchar(24)", maxLength: 24, nullable: false),
                    Unidad = table.Column<string>(type: "nvarchar(24)", maxLength: 24, nullable: false),
                    TipoHabitacionId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    Activo = table.Column<bool>(type: "bit", nullable: false),
                    CreatedAtUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    UpdatedAtUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_PuntosMedicion", x => x.Id);
                    table.ForeignKey(
                        name: "FK_PuntosMedicion_TiposHabitacion_TipoHabitacionId",
                        column: x => x.TipoHabitacionId,
                        principalTable: "TiposHabitacion",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "Inspecciones",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    ViviendaId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    TecnicoId = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: false),
                    Fecha = table.Column<DateOnly>(type: "date", nullable: false),
                    VersionNormativaId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    VersionNormativaCodigo = table.Column<string>(type: "nvarchar(40)", maxLength: 40, nullable: false),
                    CreadaEnUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    Estado = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    CreatedAtUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    UpdatedAtUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Inspecciones", x => x.Id);
                    table.ForeignKey(
                        name: "FK_Inspecciones_VersionesNormativa_VersionNormativaId",
                        column: x => x.VersionNormativaId,
                        principalTable: "VersionesNormativa",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_Inspecciones_Viviendas_ViviendaId",
                        column: x => x.ViviendaId,
                        principalTable: "Viviendas",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "ReglasNormativa",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    VersionNormativaId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    PuntoMedicionId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Minimo = table.Column<decimal>(type: "decimal(12,3)", precision: 12, scale: 3, nullable: false),
                    Unidad = table.Column<string>(type: "nvarchar(24)", maxLength: 24, nullable: false),
                    Obligatoria = table.Column<bool>(type: "bit", nullable: false),
                    CreatedAtUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    UpdatedAtUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ReglasNormativa", x => x.Id);
                    table.ForeignKey(
                        name: "FK_ReglasNormativa_PuntosMedicion_PuntoMedicionId",
                        column: x => x.PuntoMedicionId,
                        principalTable: "PuntosMedicion",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_ReglasNormativa_VersionesNormativa_VersionNormativaId",
                        column: x => x.VersionNormativaId,
                        principalTable: "VersionesNormativa",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "Mediciones",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    InspeccionId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    HabitacionId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    PuntoMedicionId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    CodigoPuntoAplicado = table.Column<string>(type: "nvarchar(40)", maxLength: 40, nullable: false),
                    NombrePuntoAplicado = table.Column<string>(type: "nvarchar(120)", maxLength: 120, nullable: false),
                    TipoPuntoAplicado = table.Column<string>(type: "nvarchar(24)", maxLength: 24, nullable: false),
                    VersionNormativaAplicada = table.Column<string>(type: "nvarchar(40)", maxLength: 40, nullable: false),
                    MinimoAplicado = table.Column<decimal>(type: "decimal(12,3)", precision: 12, scale: 3, nullable: false),
                    UnidadAplicada = table.Column<string>(type: "nvarchar(24)", maxLength: 24, nullable: false),
                    Obligatoria = table.Column<bool>(type: "bit", nullable: false),
                    Valor = table.Column<decimal>(type: "decimal(12,3)", precision: 12, scale: 3, nullable: true),
                    Observaciones = table.Column<string>(type: "nvarchar(2000)", maxLength: 2000, nullable: true),
                    ModificadaPor = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: true),
                    ModificadaEnUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                    CreatedAtUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    UpdatedAtUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Mediciones", x => x.Id);
                    table.ForeignKey(
                        name: "FK_Mediciones_Habitaciones_HabitacionId",
                        column: x => x.HabitacionId,
                        principalTable: "Habitaciones",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_Mediciones_Inspecciones_InspeccionId",
                        column: x => x.InspeccionId,
                        principalTable: "Inspecciones",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_Mediciones_PuntosMedicion_PuntoMedicionId",
                        column: x => x.PuntoMedicionId,
                        principalTable: "PuntosMedicion",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_Habitaciones_TipoHabitacionId",
                table: "Habitaciones",
                column: "TipoHabitacionId");

            migrationBuilder.CreateIndex(
                name: "IX_Auditoria_ActorId_OccurredAtUtc",
                table: "Auditoria",
                columns: new[] { "ActorId", "OccurredAtUtc" });

            migrationBuilder.CreateIndex(
                name: "IX_Auditoria_EntityType_EntityId_OccurredAtUtc",
                table: "Auditoria",
                columns: new[] { "EntityType", "EntityId", "OccurredAtUtc" });

            migrationBuilder.CreateIndex(
                name: "IX_Inspecciones_VersionNormativaId",
                table: "Inspecciones",
                column: "VersionNormativaId");

            migrationBuilder.CreateIndex(
                name: "IX_Inspecciones_ViviendaId_Fecha",
                table: "Inspecciones",
                columns: new[] { "ViviendaId", "Fecha" });

            migrationBuilder.CreateIndex(
                name: "IX_Mediciones_HabitacionId",
                table: "Mediciones",
                column: "HabitacionId");

            migrationBuilder.CreateIndex(
                name: "IX_Mediciones_InspeccionId_HabitacionId_PuntoMedicionId",
                table: "Mediciones",
                columns: new[] { "InspeccionId", "HabitacionId", "PuntoMedicionId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_Mediciones_PuntoMedicionId",
                table: "Mediciones",
                column: "PuntoMedicionId");

            migrationBuilder.CreateIndex(
                name: "IX_PuntosMedicion_Codigo",
                table: "PuntosMedicion",
                column: "Codigo",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_PuntosMedicion_TipoHabitacionId",
                table: "PuntosMedicion",
                column: "TipoHabitacionId");

            migrationBuilder.CreateIndex(
                name: "IX_ReglasNormativa_PuntoMedicionId",
                table: "ReglasNormativa",
                column: "PuntoMedicionId");

            migrationBuilder.CreateIndex(
                name: "IX_ReglasNormativa_VersionNormativaId_PuntoMedicionId",
                table: "ReglasNormativa",
                columns: new[] { "VersionNormativaId", "PuntoMedicionId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_TiposHabitacion_Codigo",
                table: "TiposHabitacion",
                column: "Codigo",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_VersionesNormativa_Codigo",
                table: "VersionesNormativa",
                column: "Codigo",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_VersionesNormativa_VigenteDesde_VigenteHasta",
                table: "VersionesNormativa",
                columns: new[] { "VigenteDesde", "VigenteHasta" });

            migrationBuilder.AddForeignKey(
                name: "FK_Habitaciones_TiposHabitacion_TipoHabitacionId",
                table: "Habitaciones",
                column: "TipoHabitacionId",
                principalTable: "TiposHabitacion",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_Habitaciones_TiposHabitacion_TipoHabitacionId",
                table: "Habitaciones");

            migrationBuilder.DropTable(
                name: "Auditoria");

            migrationBuilder.DropTable(
                name: "Mediciones");

            migrationBuilder.DropTable(
                name: "ReglasNormativa");

            migrationBuilder.DropTable(
                name: "Inspecciones");

            migrationBuilder.DropTable(
                name: "PuntosMedicion");

            migrationBuilder.DropTable(
                name: "VersionesNormativa");

            migrationBuilder.DropTable(
                name: "TiposHabitacion");

            migrationBuilder.DropIndex(
                name: "IX_Habitaciones_TipoHabitacionId",
                table: "Habitaciones");

            migrationBuilder.DropColumn(
                name: "TipoHabitacionId",
                table: "Habitaciones");
        }
    }
}
