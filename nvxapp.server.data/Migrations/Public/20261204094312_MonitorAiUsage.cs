using System;
using Microsoft.EntityFrameworkCore.Migrations;
using Npgsql.EntityFrameworkCore.PostgreSQL.Metadata;

#nullable disable

namespace nvxapp.server.data.Migrations.Public
{
    /// <inheritdoc />
    public partial class MonitorAiUsage : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "Mon_AiCallEvent",
                schema: "monitor",
                columns: table => new
                {
                    Id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    Data = table.Column<DateTime>(type: "timestamp without time zone", nullable: false),
                    IdCompany = table.Column<int>(type: "integer", nullable: true),
                    Provider = table.Column<string>(type: "character varying(40)", maxLength: 40, nullable: false),
                    Model = table.Column<string>(type: "character varying(150)", maxLength: 150, nullable: false),
                    Kind = table.Column<int>(type: "integer", nullable: false),
                    TokenIn = table.Column<int>(type: "integer", nullable: true),
                    TokenOut = table.Column<int>(type: "integer", nullable: true),
                    Success = table.Column<bool>(type: "boolean", nullable: false),
                    DurationMs = table.Column<int>(type: "integer", nullable: false),
                    Origin = table.Column<string>(type: "character varying(60)", maxLength: 60, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Mon_AiCallEvent", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "Mon_AiUsageDaily",
                schema: "monitor",
                columns: table => new
                {
                    Id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    Day = table.Column<DateTime>(type: "timestamp without time zone", nullable: false),
                    IdCompany = table.Column<int>(type: "integer", nullable: true),
                    Provider = table.Column<string>(type: "character varying(40)", maxLength: 40, nullable: false),
                    Model = table.Column<string>(type: "character varying(150)", maxLength: 150, nullable: false),
                    Kind = table.Column<int>(type: "integer", nullable: false),
                    Calls = table.Column<int>(type: "integer", nullable: false),
                    Errors = table.Column<int>(type: "integer", nullable: false),
                    TokenIn = table.Column<long>(type: "bigint", nullable: false),
                    TokenOut = table.Column<long>(type: "bigint", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Mon_AiUsageDaily", x => x.Id);
                });

            migrationBuilder.CreateIndex(
                name: "IX_Mon_AiCallEvent_Data",
                schema: "monitor",
                table: "Mon_AiCallEvent",
                column: "Data");

            migrationBuilder.CreateIndex(
                name: "IX_Mon_AiCallEvent_IdCompany_Data",
                schema: "monitor",
                table: "Mon_AiCallEvent",
                columns: new[] { "IdCompany", "Data" });

            migrationBuilder.CreateIndex(
                name: "IX_Mon_AiUsageDaily_Day",
                schema: "monitor",
                table: "Mon_AiUsageDaily",
                column: "Day");

            migrationBuilder.CreateIndex(
                name: "IX_Mon_AiUsageDaily_IdCompany_Day",
                schema: "monitor",
                table: "Mon_AiUsageDaily",
                columns: new[] { "IdCompany", "Day" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "Mon_AiCallEvent",
                schema: "monitor");

            migrationBuilder.DropTable(
                name: "Mon_AiUsageDaily",
                schema: "monitor");
        }
    }
}
