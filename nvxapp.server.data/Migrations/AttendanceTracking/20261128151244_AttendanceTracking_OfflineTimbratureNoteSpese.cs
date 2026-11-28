using System;
using Microsoft.EntityFrameworkCore.Migrations;
using Npgsql.EntityFrameworkCore.PostgreSQL.Metadata;

#nullable disable

namespace nvxapp.server.data.Migrations.AttendanceTracking
{
    /// <inheritdoc />
    public partial class AttendanceTracking_OfflineTimbratureNoteSpese : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "Anomalia",
                table: "Dip_GG_TimbraturaInfo",
                type: "integer",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<string>(
                name: "IdDispositivo",
                table: "Dip_GG_TimbraturaInfo",
                type: "character varying(64)",
                maxLength: 64,
                nullable: true);

            migrationBuilder.CreateTable(
                name: "Dip_GG_RichiestaOffline",
                columns: table => new
                {
                    Id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    IdDispositivo = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false),
                    IdAspNetUsers = table.Column<string>(type: "character varying(450)", maxLength: 450, nullable: false),
                    IdDip_GG_Richiesta = table.Column<int>(type: "integer", nullable: true),
                    DataRicezione = table.Column<DateTime>(type: "timestamp without time zone", nullable: false),
                    ModifiedDate = table.Column<DateTime>(type: "timestamp without time zone", nullable: true),
                    CreationDate = table.Column<DateTime>(type: "timestamp without time zone", nullable: true),
                    ChangeUser = table.Column<string>(type: "character varying(256)", maxLength: 256, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Dip_GG_RichiestaOffline", x => x.Id);
                });

            migrationBuilder.CreateIndex(
                name: "IX_Dip_GG_TimbraturaInfo_IdDip_RapportoLavoro_IdDispositivo",
                table: "Dip_GG_TimbraturaInfo",
                columns: new[] { "IdDip_RapportoLavoro", "IdDispositivo" },
                unique: true,
                filter: "\"IdDispositivo\" IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "IX_Dip_GG_RichiestaOffline_IdDispositivo",
                table: "Dip_GG_RichiestaOffline",
                column: "IdDispositivo",
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "Dip_GG_RichiestaOffline");

            migrationBuilder.DropIndex(
                name: "IX_Dip_GG_TimbraturaInfo_IdDip_RapportoLavoro_IdDispositivo",
                table: "Dip_GG_TimbraturaInfo");

            migrationBuilder.DropColumn(
                name: "Anomalia",
                table: "Dip_GG_TimbraturaInfo");

            migrationBuilder.DropColumn(
                name: "IdDispositivo",
                table: "Dip_GG_TimbraturaInfo");
        }
    }
}
