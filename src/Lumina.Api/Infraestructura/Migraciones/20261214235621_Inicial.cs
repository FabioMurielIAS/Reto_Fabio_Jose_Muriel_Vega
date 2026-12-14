using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Lumina.Api.Infraestructura.Migraciones
{
    /// <inheritdoc />
    public partial class Inicial : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateSequence(
                name: "redencion_numero_seq");

            migrationBuilder.CreateTable(
                name: "campana",
                columns: table => new
                {
                    codigo = table.Column<string>(type: "character varying(16)", maxLength: 16, nullable: false),
                    orden = table.Column<int>(type: "integer", nullable: false),
                    inicio = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    cierre = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_campana", x => x.codigo);
                    table.CheckConstraint("ck_campana_intervalo", "cierre > inicio");
                });

            migrationBuilder.CreateTable(
                name: "idempotencia",
                columns: table => new
                {
                    asesora = table.Column<string>(type: "character varying(16)", maxLength: 16, nullable: false),
                    clave = table.Column<Guid>(type: "uuid", nullable: false),
                    hash_cuerpo = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false),
                    respuesta_json = table.Column<string>(type: "jsonb", nullable: true),
                    creada_en = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_idempotencia", x => new { x.asesora, x.clave });
                });

            migrationBuilder.CreateTable(
                name: "asesora",
                columns: table => new
                {
                    codigo = table.Column<string>(type: "character varying(16)", maxLength: 16, nullable: false),
                    centro = table.Column<string>(type: "character varying(16)", maxLength: 16, nullable: false),
                    ultima_campana_facturada = table.Column<string>(type: "character varying(16)", maxLength: 16, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_asesora", x => x.codigo);
                    table.ForeignKey(
                        name: "fk_asesora_campana_ultima_campana_facturada",
                        column: x => x.ultima_campana_facturada,
                        principalTable: "campana",
                        principalColumn: "codigo",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "premio_centro",
                columns: table => new
                {
                    campana = table.Column<string>(type: "character varying(16)", maxLength: 16, nullable: false),
                    centro = table.Column<string>(type: "character varying(16)", maxLength: 16, nullable: false),
                    premio = table.Column<string>(type: "character varying(16)", maxLength: 16, nullable: false),
                    descripcion = table.Column<string>(type: "character varying(120)", maxLength: 120, nullable: false),
                    puntos_unidad = table.Column<int>(type: "integer", nullable: false),
                    existencias = table.Column<int>(type: "integer", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_premio_centro", x => new { x.campana, x.centro, x.premio });
                    table.CheckConstraint("ck_premio_centro_existencias", "existencias >= 0");
                    table.CheckConstraint("ck_premio_centro_puntos_unidad", "puntos_unidad > 0");
                    table.ForeignKey(
                        name: "fk_premio_centro_campana_campana",
                        column: x => x.campana,
                        principalTable: "campana",
                        principalColumn: "codigo",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "lote",
                columns: table => new
                {
                    codigo = table.Column<string>(type: "character varying(16)", maxLength: 16, nullable: false),
                    asesora = table.Column<string>(type: "character varying(16)", maxLength: 16, nullable: false),
                    campana_origen = table.Column<string>(type: "character varying(16)", maxLength: 16, nullable: false),
                    puntos = table.Column<int>(type: "integer", nullable: false),
                    restante = table.Column<int>(type: "integer", nullable: false),
                    abonado_en = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    disponible_desde = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    vence = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_lote", x => x.codigo);
                    table.CheckConstraint("ck_lote_puntos_positivos", "puntos > 0");
                    table.CheckConstraint("ck_lote_restante_en_rango", "restante >= 0 AND restante <= puntos");
                    table.ForeignKey(
                        name: "fk_lote_asesora_asesora",
                        column: x => x.asesora,
                        principalTable: "asesora",
                        principalColumn: "codigo",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "fk_lote_campana_campana_origen",
                        column: x => x.campana_origen,
                        principalTable: "campana",
                        principalColumn: "codigo",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "redencion",
                columns: table => new
                {
                    id = table.Column<string>(type: "character varying(16)", maxLength: 16, nullable: false, defaultValueSql: "'RD-' || lpad(nextval('redencion_numero_seq')::text, 6, '0')"),
                    asesora = table.Column<string>(type: "character varying(16)", maxLength: 16, nullable: false),
                    centro = table.Column<string>(type: "character varying(16)", maxLength: 16, nullable: true),
                    canal = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    premio = table.Column<string>(type: "character varying(16)", maxLength: 16, nullable: false),
                    cantidad = table.Column<int>(type: "integer", nullable: false),
                    puntos = table.Column<int>(type: "integer", nullable: false),
                    saldo_disponible = table.Column<int>(type: "integer", nullable: false),
                    fecha_hora = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_redencion", x => x.id);
                    table.CheckConstraint("ck_redencion_canal", "canal IN ('CENTRO', 'LINEA_TELEFONICA')");
                    table.CheckConstraint("ck_redencion_cantidad", "cantidad > 0");
                    table.CheckConstraint("ck_redencion_puntos", "puntos > 0");
                    table.CheckConstraint("ck_redencion_saldo", "saldo_disponible >= 0");
                    table.ForeignKey(
                        name: "fk_redencion_asesora_asesora",
                        column: x => x.asesora,
                        principalTable: "asesora",
                        principalColumn: "codigo",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "consumo",
                columns: table => new
                {
                    redencion_id = table.Column<string>(type: "character varying(16)", maxLength: 16, nullable: false),
                    lote = table.Column<string>(type: "character varying(16)", maxLength: 16, nullable: false),
                    puntos = table.Column<int>(type: "integer", nullable: false),
                    vence = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_consumo", x => new { x.redencion_id, x.lote });
                    table.CheckConstraint("ck_consumo_puntos", "puntos > 0");
                    table.ForeignKey(
                        name: "fk_consumo_lote_lote",
                        column: x => x.lote,
                        principalTable: "lote",
                        principalColumn: "codigo",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "fk_consumo_redencion_redencion_id",
                        column: x => x.redencion_id,
                        principalTable: "redencion",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "ix_asesora_ultima_campana_facturada",
                table: "asesora",
                column: "ultima_campana_facturada");

            migrationBuilder.CreateIndex(
                name: "ix_campana_orden",
                table: "campana",
                column: "orden",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_consumo_lote",
                table: "consumo",
                column: "lote");

            migrationBuilder.CreateIndex(
                name: "ix_lote_asesora_vence",
                table: "lote",
                columns: new[] { "asesora", "vence" });

            migrationBuilder.CreateIndex(
                name: "ix_lote_campana_origen",
                table: "lote",
                column: "campana_origen");

            migrationBuilder.CreateIndex(
                name: "ix_redencion_asesora_fecha_hora",
                table: "redencion",
                columns: new[] { "asesora", "fecha_hora" },
                descending: new[] { false, true });

            // Una redención registrada no se anula ni se modifica (glosario 4.3): la base lo impide aunque el código falle.
            migrationBuilder.Sql("""
                CREATE FUNCTION impedir_cambios_inmutables() RETURNS trigger
                LANGUAGE plpgsql AS $$
                BEGIN
                    RAISE EXCEPTION 'La tabla % es inmutable: no se permite %', TG_TABLE_NAME, TG_OP
                        USING ERRCODE = 'restrict_violation';
                END;
                $$;

                CREATE TRIGGER trg_redencion_inmutable
                    BEFORE UPDATE OR DELETE ON redencion
                    FOR EACH ROW EXECUTE FUNCTION impedir_cambios_inmutables();

                CREATE TRIGGER trg_consumo_inmutable
                    BEFORE UPDATE OR DELETE ON consumo
                    FOR EACH ROW EXECUTE FUNCTION impedir_cambios_inmutables();
                """);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("""
                DROP TRIGGER IF EXISTS trg_consumo_inmutable ON consumo;
                DROP TRIGGER IF EXISTS trg_redencion_inmutable ON redencion;
                DROP FUNCTION IF EXISTS impedir_cambios_inmutables();
                """);

            migrationBuilder.DropTable(
                name: "consumo");

            migrationBuilder.DropTable(
                name: "idempotencia");

            migrationBuilder.DropTable(
                name: "premio_centro");

            migrationBuilder.DropTable(
                name: "lote");

            migrationBuilder.DropTable(
                name: "redencion");

            migrationBuilder.DropTable(
                name: "asesora");

            migrationBuilder.DropTable(
                name: "campana");

            migrationBuilder.DropSequence(
                name: "redencion_numero_seq");
        }
    }
}
