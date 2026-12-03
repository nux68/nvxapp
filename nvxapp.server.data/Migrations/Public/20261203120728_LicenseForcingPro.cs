using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace nvxapp.server.data.Migrations.Public
{
    /// <inheritdoc />
    public partial class LicenseForcingPro : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<DateTime>(
                name: "ForzaturaDal",
                schema: "public",
                table: "Lic_Abbonamento",
                type: "timestamp without time zone",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "ForzaturaNota",
                schema: "public",
                table: "Lic_Abbonamento",
                type: "character varying(300)",
                maxLength: 300,
                nullable: true);

            migrationBuilder.AddColumn<bool>(
                name: "ForzaturaPro",
                schema: "public",
                table: "Lic_Abbonamento",
                type: "boolean",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<string>(
                name: "ForzaturaUtente",
                schema: "public",
                table: "Lic_Abbonamento",
                type: "character varying(256)",
                maxLength: 256,
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "ForzaturaDal",
                schema: "public",
                table: "Lic_Abbonamento");

            migrationBuilder.DropColumn(
                name: "ForzaturaNota",
                schema: "public",
                table: "Lic_Abbonamento");

            migrationBuilder.DropColumn(
                name: "ForzaturaPro",
                schema: "public",
                table: "Lic_Abbonamento");

            migrationBuilder.DropColumn(
                name: "ForzaturaUtente",
                schema: "public",
                table: "Lic_Abbonamento");
        }
    }
}
