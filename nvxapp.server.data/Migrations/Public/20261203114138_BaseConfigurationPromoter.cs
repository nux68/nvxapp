using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace nvxapp.server.data.Migrations.Public
{
    /// <inheritdoc />
    public partial class BaseConfigurationPromoter : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "ContactEmail",
                schema: "public",
                table: "BaseConfiguration",
                type: "text",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "PecEmail",
                schema: "public",
                table: "BaseConfiguration",
                type: "text",
                nullable: true);

            migrationBuilder.AddColumn<DateTime>(
                name: "ProjectStartDate",
                schema: "public",
                table: "BaseConfiguration",
                type: "timestamp without time zone",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "PromoterAddress",
                schema: "public",
                table: "BaseConfiguration",
                type: "text",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "PromoterName",
                schema: "public",
                table: "BaseConfiguration",
                type: "text",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "ServiceName",
                schema: "public",
                table: "BaseConfiguration",
                type: "text",
                nullable: true);

            migrationBuilder.UpdateData(
                schema: "public",
                table: "BaseConfiguration",
                keyColumn: "Id",
                keyValue: 1,
                columns: new[] { "ContactEmail", "PecEmail", "ProjectStartDate", "PromoterAddress", "PromoterName", "ServiceName" },
                values: new object[] { null, null, null, null, null, null });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "ContactEmail",
                schema: "public",
                table: "BaseConfiguration");

            migrationBuilder.DropColumn(
                name: "PecEmail",
                schema: "public",
                table: "BaseConfiguration");

            migrationBuilder.DropColumn(
                name: "ProjectStartDate",
                schema: "public",
                table: "BaseConfiguration");

            migrationBuilder.DropColumn(
                name: "PromoterAddress",
                schema: "public",
                table: "BaseConfiguration");

            migrationBuilder.DropColumn(
                name: "PromoterName",
                schema: "public",
                table: "BaseConfiguration");

            migrationBuilder.DropColumn(
                name: "ServiceName",
                schema: "public",
                table: "BaseConfiguration");
        }
    }
}
