using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ControlMediciones.Persistence.Migrations.PostgreSql
{
    /// <inheritdoc />
    public partial class PersistirJerarquiaResidencial : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_Manos_Portales_PortalId",
                table: "Manos");

            migrationBuilder.DropIndex(
                name: "IX_Manos_PortalId_Nombre",
                table: "Manos");

            migrationBuilder.DropIndex(
                name: "IX_Viviendas_ManoId_Planta_Puerta",
                table: "Viviendas");

            migrationBuilder.CreateTable(
                name: "Escaleras",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    PortalId = table.Column<Guid>(type: "uuid", nullable: false),
                    Nombre = table.Column<string>(type: "character varying(80)", maxLength: 80, nullable: false),
                    CreatedAtUtc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    UpdatedAtUtc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Escaleras", x => x.Id);
                    table.ForeignKey(
                        name: "FK_Escaleras_Portales_PortalId",
                        column: x => x.PortalId,
                        principalTable: "Portales",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "Plantas",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    EscaleraId = table.Column<Guid>(type: "uuid", nullable: false),
                    Numero = table.Column<int>(type: "integer", nullable: false),
                    CreatedAtUtc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    UpdatedAtUtc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Plantas", x => x.Id);
                    table.ForeignKey(
                        name: "FK_Plantas_Escaleras_EscaleraId",
                        column: x => x.EscaleraId,
                        principalTable: "Escaleras",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.AddColumn<Guid>(
                name: "PlantaId",
                table: "Manos",
                type: "uuid",
                nullable: true);

            migrationBuilder.Sql("""
                INSERT INTO "Escaleras" ("Id", "PortalId", "Nombre", "CreatedAtUtc", "UpdatedAtUtc")
                SELECT md5(portal."Id"::text || ':legacy-escalera')::uuid, portal."Id", 'Escalera 1',
                    portal."CreatedAtUtc", portal."UpdatedAtUtc"
                FROM "Portales" AS portal;

                CREATE TEMPORARY TABLE "_HandFloorMap" AS
                WITH "HandFloors" AS (
                    SELECT mano."Id" AS "OriginalManoId", mano."PortalId", mano."Nombre",
                        mano."NumeroHabitacionesPredeterminado", mano."CreatedAtUtc", mano."UpdatedAtUtc",
                        COALESCE(vivienda."Planta", 1) AS "NumeroPlanta"
                    FROM "Manos" AS mano
                    LEFT JOIN "Viviendas" AS vivienda ON vivienda."ManoId" = mano."Id"
                    GROUP BY mano."Id", mano."PortalId", mano."Nombre", mano."NumeroHabitacionesPredeterminado",
                        mano."CreatedAtUtc", mano."UpdatedAtUtc", COALESCE(vivienda."Planta", 1)
                ), "MappedHands" AS (
                    SELECT hand_floor.*,
                        md5(hand_floor."PortalId"::text || ':legacy-escalera')::uuid AS "EscaleraId",
                        md5(md5(hand_floor."PortalId"::text || ':legacy-escalera') || ':floor:'
                            || hand_floor."NumeroPlanta"::text)::uuid AS "PlantaId",
                        ROW_NUMBER() OVER (PARTITION BY hand_floor."OriginalManoId"
                            ORDER BY hand_floor."NumeroPlanta") AS "FloorOrder"
                    FROM "HandFloors" AS hand_floor
                )
                SELECT mapped_hands.*,
                    CASE WHEN mapped_hands."FloorOrder" = 1 THEN mapped_hands."OriginalManoId"
                        ELSE md5(mapped_hands."OriginalManoId"::text || ':floor:'
                            || mapped_hands."NumeroPlanta"::text)::uuid END AS "NewManoId"
                FROM "MappedHands" AS mapped_hands;

                INSERT INTO "Plantas" ("Id", "EscaleraId", "Numero", "CreatedAtUtc", "UpdatedAtUtc")
                SELECT DISTINCT hand_floor."PlantaId", hand_floor."EscaleraId", hand_floor."NumeroPlanta",
                    now(), NULL
                FROM "_HandFloorMap" AS hand_floor;

                UPDATE "Manos" AS mano SET "PlantaId" = hand_floor."PlantaId"
                FROM "_HandFloorMap" AS hand_floor
                WHERE mano."Id" = hand_floor."OriginalManoId" AND hand_floor."FloorOrder" = 1;

                INSERT INTO "Manos" ("Id", "PortalId", "Nombre", "NumeroHabitacionesPredeterminado",
                    "CreatedAtUtc", "UpdatedAtUtc")
                SELECT hand_floor."NewManoId", hand_floor."PortalId", hand_floor."Nombre",
                    hand_floor."NumeroHabitacionesPredeterminado", hand_floor."CreatedAtUtc",
                    hand_floor."UpdatedAtUtc"
                FROM "_HandFloorMap" AS hand_floor
                WHERE hand_floor."FloorOrder" > 1;

                UPDATE "Manos" AS mano SET "PlantaId" = hand_floor."PlantaId"
                FROM "_HandFloorMap" AS hand_floor
                WHERE mano."Id" = hand_floor."NewManoId" AND hand_floor."FloorOrder" > 1;

                UPDATE "Viviendas" AS vivienda SET "ManoId" = hand_floor."NewManoId"
                FROM "_HandFloorMap" AS hand_floor
                WHERE vivienda."ManoId" = hand_floor."OriginalManoId"
                    AND COALESCE(vivienda."Planta", 1) = hand_floor."NumeroPlanta";

                DROP TABLE "_HandFloorMap";
                """);

            migrationBuilder.CreateTable(
                name: "ComposicionesHabitacionesMano",
                columns: table => new
                {
                    ManoId = table.Column<Guid>(type: "uuid", nullable: false),
                    TipoHabitacionId = table.Column<Guid>(type: "uuid", nullable: false),
                    Cantidad = table.Column<int>(type: "integer", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ComposicionesHabitacionesMano", x => new { x.ManoId, x.TipoHabitacionId });
                    table.ForeignKey(
                        name: "FK_ComposicionesHabitacionesMano_Manos_ManoId",
                        column: x => x.ManoId,
                        principalTable: "Manos",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_ComposicionesHabitacionesMano_TiposHabitacion_TipoHabitacio~",
                        column: x => x.TipoHabitacionId,
                        principalTable: "TiposHabitacion",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.DropColumn(name: "PortalId", table: "Manos");
            migrationBuilder.DropColumn(name: "Planta", table: "Viviendas");
            migrationBuilder.AlterColumn<Guid>(name: "PlantaId", table: "Manos", type: "uuid", nullable: false,
                oldClrType: typeof(Guid), oldType: "uuid", oldNullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_Manos_PlantaId_Nombre",
                table: "Manos",
                columns: new[] { "PlantaId", "Nombre" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_Viviendas_ManoId_Puerta",
                table: "Viviendas",
                columns: new[] { "ManoId", "Puerta" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_ComposicionesHabitacionesMano_TipoHabitacionId",
                table: "ComposicionesHabitacionesMano",
                column: "TipoHabitacionId");

            migrationBuilder.CreateIndex(
                name: "IX_Escaleras_PortalId_Nombre",
                table: "Escaleras",
                columns: new[] { "PortalId", "Nombre" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_Plantas_EscaleraId_Numero",
                table: "Plantas",
                columns: new[] { "EscaleraId", "Numero" },
                unique: true);

            migrationBuilder.AddForeignKey(
                name: "FK_Manos_Plantas_PlantaId",
                table: "Manos",
                column: "PlantaId",
                principalTable: "Plantas",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_Manos_Plantas_PlantaId",
                table: "Manos");

            migrationBuilder.DropIndex(name: "IX_Manos_PlantaId_Nombre", table: "Manos");
            migrationBuilder.DropIndex(name: "IX_Viviendas_ManoId_Puerta", table: "Viviendas");
            migrationBuilder.DropTable(name: "ComposicionesHabitacionesMano");

            migrationBuilder.AddColumn<Guid>(name: "PortalId", table: "Manos", type: "uuid", nullable: true);
            migrationBuilder.AddColumn<int>(
                name: "Planta",
                table: "Viviendas",
                type: "integer",
                nullable: true);

            migrationBuilder.Sql("""
                UPDATE "Manos" AS mano SET "PortalId" = escalera."PortalId"
                FROM "Plantas" AS planta
                JOIN "Escaleras" AS escalera ON escalera."Id" = planta."EscaleraId"
                WHERE mano."PlantaId" = planta."Id";

                UPDATE "Viviendas" AS vivienda SET "Planta" = planta."Numero"
                FROM "Manos" AS mano
                JOIN "Plantas" AS planta ON planta."Id" = mano."PlantaId"
                WHERE vivienda."ManoId" = mano."Id";

                UPDATE "Viviendas" AS vivienda SET "ManoId" = canonical."Id"
                FROM "Manos" AS current_mano
                JOIN "Plantas" AS current_planta ON current_planta."Id" = current_mano."PlantaId"
                JOIN "Escaleras" AS current_escalera ON current_escalera."Id" = current_planta."EscaleraId"
                JOIN LATERAL (
                    SELECT candidate."Id"
                    FROM "Manos" AS candidate
                    JOIN "Plantas" AS candidate_planta ON candidate_planta."Id" = candidate."PlantaId"
                    JOIN "Escaleras" AS candidate_escalera ON candidate_escalera."Id" = candidate_planta."EscaleraId"
                    WHERE candidate."Nombre" = current_mano."Nombre"
                        AND candidate_escalera."PortalId" = current_escalera."PortalId"
                    ORDER BY candidate_planta."Numero", candidate."Id"
                    LIMIT 1
                ) AS canonical ON TRUE
                WHERE vivienda."ManoId" = current_mano."Id";

                DELETE FROM "Manos" AS mano
                USING "Plantas" AS planta, "Escaleras" AS escalera
                WHERE mano."PlantaId" = planta."Id" AND planta."EscaleraId" = escalera."Id"
                    AND mano."Id" <> (
                        SELECT candidate."Id"
                        FROM "Manos" AS candidate
                        JOIN "Plantas" AS candidate_planta ON candidate_planta."Id" = candidate."PlantaId"
                        WHERE candidate."Nombre" = mano."Nombre"
                            AND candidate_planta."EscaleraId" = escalera."Id"
                        ORDER BY candidate_planta."Numero", candidate."Id"
                        LIMIT 1);
                """);

            migrationBuilder.DropColumn(name: "PlantaId", table: "Manos");
            migrationBuilder.DropTable(name: "Plantas");
            migrationBuilder.DropTable(name: "Escaleras");
            migrationBuilder.AlterColumn<Guid>(name: "PortalId", table: "Manos", type: "uuid", nullable: false,
                oldClrType: typeof(Guid), oldType: "uuid", oldNullable: true);
            migrationBuilder.AlterColumn<int>(name: "Planta", table: "Viviendas", type: "integer", nullable: false,
                oldClrType: typeof(int), oldType: "integer", oldNullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_Manos_PortalId_Nombre",
                table: "Manos",
                columns: new[] { "PortalId", "Nombre" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_Viviendas_ManoId_Planta_Puerta",
                table: "Viviendas",
                columns: new[] { "ManoId", "Planta", "Puerta" },
                unique: true);

            migrationBuilder.AddForeignKey(
                name: "FK_Manos_Portales_PortalId",
                table: "Manos",
                column: "PortalId",
                principalTable: "Portales",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);
        }
    }
}
