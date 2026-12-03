using System;
using Microsoft.EntityFrameworkCore.Migrations;
using Npgsql.EntityFrameworkCore.PostgreSQL.Metadata;

#nullable disable

namespace nvxapp.server.data.Migrations.Public
{
    /// <inheritdoc />
    public partial class AddMonitoring : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.EnsureSchema(
                name: "monitor");

            migrationBuilder.AddColumn<DateTime>(
                name: "LastAccessAt",
                schema: "public",
                table: "AspNetUsers",
                type: "timestamp without time zone",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "LastAccessDevice",
                schema: "public",
                table: "AspNetUsers",
                type: "integer",
                nullable: true);

            migrationBuilder.CreateTable(
                name: "Mon_AccessEvent",
                schema: "monitor",
                columns: table => new
                {
                    Id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    Data = table.Column<DateTime>(type: "timestamp without time zone", nullable: false),
                    Type = table.Column<int>(type: "integer", nullable: false),
                    IdAspNetUsers = table.Column<string>(type: "character varying(450)", maxLength: 450, nullable: true),
                    IdAspNetUsersLogin = table.Column<string>(type: "character varying(450)", maxLength: 450, nullable: true),
                    UserName = table.Column<string>(type: "character varying(256)", maxLength: 256, nullable: true),
                    IdCompany = table.Column<int>(type: "integer", nullable: true),
                    Reason = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: true),
                    Ip = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: true),
                    Device = table.Column<int>(type: "integer", nullable: false),
                    Browser = table.Column<string>(type: "character varying(60)", maxLength: 60, nullable: true),
                    Channel = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Mon_AccessEvent", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "Mon_ApiStat",
                schema: "monitor",
                columns: table => new
                {
                    Id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    Hour = table.Column<DateTime>(type: "timestamp without time zone", nullable: false),
                    Endpoint = table.Column<string>(type: "character varying(150)", maxLength: 150, nullable: false),
                    Calls = table.Column<int>(type: "integer", nullable: false),
                    Errors4xx = table.Column<int>(type: "integer", nullable: false),
                    Errors5xx = table.Column<int>(type: "integer", nullable: false),
                    TotalMs = table.Column<long>(type: "bigint", nullable: false),
                    MaxMs = table.Column<int>(type: "integer", nullable: false),
                    Slow = table.Column<int>(type: "integer", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Mon_ApiStat", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "Mon_AssistantEvent",
                schema: "monitor",
                columns: table => new
                {
                    Id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    Data = table.Column<DateTime>(type: "timestamp without time zone", nullable: false),
                    IdAspNetUsers = table.Column<string>(type: "character varying(450)", maxLength: 450, nullable: true),
                    IdCompany = table.Column<int>(type: "integer", nullable: true),
                    Intent = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: true),
                    Understood = table.Column<bool>(type: "boolean", nullable: false),
                    Success = table.Column<bool>(type: "boolean", nullable: false),
                    Channel = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: true),
                    Page = table.Column<string>(type: "character varying(150)", maxLength: 150, nullable: true),
                    DurationMs = table.Column<int>(type: "integer", nullable: false),
                    Phrase = table.Column<string>(type: "character varying(300)", maxLength: 300, nullable: true),
                    Excluded = table.Column<bool>(type: "boolean", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Mon_AssistantEvent", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "Mon_AuditEvent",
                schema: "monitor",
                columns: table => new
                {
                    Id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    Data = table.Column<DateTime>(type: "timestamp without time zone", nullable: false),
                    IdAspNetUsersLogin = table.Column<string>(type: "character varying(450)", maxLength: 450, nullable: true),
                    UserNameLogin = table.Column<string>(type: "character varying(256)", maxLength: 256, nullable: true),
                    IdAspNetUsers = table.Column<string>(type: "character varying(450)", maxLength: 450, nullable: true),
                    UserName = table.Column<string>(type: "character varying(256)", maxLength: 256, nullable: true),
                    IdCompany = table.Column<int>(type: "integer", nullable: true),
                    Operation = table.Column<string>(type: "character varying(60)", maxLength: 60, nullable: false),
                    ObjectType = table.Column<string>(type: "character varying(60)", maxLength: 60, nullable: true),
                    ObjectId = table.Column<string>(type: "character varying(60)", maxLength: 60, nullable: true),
                    Summary = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Mon_AuditEvent", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "Mon_ErrorGroup",
                schema: "monitor",
                columns: table => new
                {
                    Id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    Source = table.Column<int>(type: "integer", nullable: false),
                    Signature = table.Column<string>(type: "character varying(300)", maxLength: 300, nullable: false),
                    Message = table.Column<string>(type: "character varying(1000)", maxLength: 1000, nullable: true),
                    Page = table.Column<string>(type: "character varying(150)", maxLength: 150, nullable: true),
                    FirstSeen = table.Column<DateTime>(type: "timestamp without time zone", nullable: false),
                    LastSeen = table.Column<DateTime>(type: "timestamp without time zone", nullable: false),
                    Count = table.Column<int>(type: "integer", nullable: false),
                    LastGuid = table.Column<string>(type: "character varying(40)", maxLength: 40, nullable: true),
                    LastIdCompany = table.Column<int>(type: "integer", nullable: true),
                    Version = table.Column<string>(type: "character varying(40)", maxLength: 40, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Mon_ErrorGroup", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "Mon_JobRun",
                schema: "monitor",
                columns: table => new
                {
                    Id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    Job = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    Start = table.Column<DateTime>(type: "timestamp without time zone", nullable: false),
                    End = table.Column<DateTime>(type: "timestamp without time zone", nullable: false),
                    Success = table.Column<bool>(type: "boolean", nullable: false),
                    Items = table.Column<int>(type: "integer", nullable: true),
                    Error = table.Column<string>(type: "character varying(1000)", maxLength: 1000, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Mon_JobRun", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "Mon_UsageDaily",
                schema: "monitor",
                columns: table => new
                {
                    Id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    Day = table.Column<DateTime>(type: "timestamp without time zone", nullable: false),
                    IdCompany = table.Column<int>(type: "integer", nullable: true),
                    Application = table.Column<int>(type: "integer", nullable: true),
                    Type = table.Column<int>(type: "integer", nullable: false),
                    Code = table.Column<string>(type: "character varying(150)", maxLength: 150, nullable: false),
                    Role = table.Column<string>(type: "character varying(40)", maxLength: 40, nullable: true),
                    Device = table.Column<int>(type: "integer", nullable: false),
                    Channel = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: true),
                    Events = table.Column<int>(type: "integer", nullable: false),
                    Users = table.Column<int>(type: "integer", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Mon_UsageDaily", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "Mon_UsageEvent",
                schema: "monitor",
                columns: table => new
                {
                    Id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    Data = table.Column<DateTime>(type: "timestamp without time zone", nullable: false),
                    IdAspNetUsers = table.Column<string>(type: "character varying(450)", maxLength: 450, nullable: true),
                    IdCompany = table.Column<int>(type: "integer", nullable: true),
                    Role = table.Column<string>(type: "character varying(40)", maxLength: 40, nullable: true),
                    Application = table.Column<int>(type: "integer", nullable: true),
                    Type = table.Column<int>(type: "integer", nullable: false),
                    Code = table.Column<string>(type: "character varying(150)", maxLength: 150, nullable: false),
                    Device = table.Column<int>(type: "integer", nullable: false),
                    Channel = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: true),
                    Excluded = table.Column<bool>(type: "boolean", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Mon_UsageEvent", x => x.Id);
                });

            migrationBuilder.CreateIndex(
                name: "IX_Mon_AccessEvent_Data",
                schema: "monitor",
                table: "Mon_AccessEvent",
                column: "Data");

            migrationBuilder.CreateIndex(
                name: "IX_Mon_AccessEvent_IdAspNetUsers_Data",
                schema: "monitor",
                table: "Mon_AccessEvent",
                columns: new[] { "IdAspNetUsers", "Data" });

            migrationBuilder.CreateIndex(
                name: "IX_Mon_AccessEvent_IdCompany_Data",
                schema: "monitor",
                table: "Mon_AccessEvent",
                columns: new[] { "IdCompany", "Data" });

            migrationBuilder.CreateIndex(
                name: "IX_Mon_ApiStat_Hour_Endpoint",
                schema: "monitor",
                table: "Mon_ApiStat",
                columns: new[] { "Hour", "Endpoint" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_Mon_AssistantEvent_Data",
                schema: "monitor",
                table: "Mon_AssistantEvent",
                column: "Data");

            migrationBuilder.CreateIndex(
                name: "IX_Mon_AssistantEvent_IdCompany_Data",
                schema: "monitor",
                table: "Mon_AssistantEvent",
                columns: new[] { "IdCompany", "Data" });

            migrationBuilder.CreateIndex(
                name: "IX_Mon_AuditEvent_Data",
                schema: "monitor",
                table: "Mon_AuditEvent",
                column: "Data");

            migrationBuilder.CreateIndex(
                name: "IX_Mon_AuditEvent_IdCompany_Data",
                schema: "monitor",
                table: "Mon_AuditEvent",
                columns: new[] { "IdCompany", "Data" });

            migrationBuilder.CreateIndex(
                name: "IX_Mon_ErrorGroup_LastSeen",
                schema: "monitor",
                table: "Mon_ErrorGroup",
                column: "LastSeen");

            migrationBuilder.CreateIndex(
                name: "IX_Mon_ErrorGroup_Source_Signature",
                schema: "monitor",
                table: "Mon_ErrorGroup",
                columns: new[] { "Source", "Signature" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_Mon_JobRun_Job_Start",
                schema: "monitor",
                table: "Mon_JobRun",
                columns: new[] { "Job", "Start" });

            migrationBuilder.CreateIndex(
                name: "IX_Mon_UsageDaily_Day",
                schema: "monitor",
                table: "Mon_UsageDaily",
                column: "Day");

            migrationBuilder.CreateIndex(
                name: "IX_Mon_UsageDaily_IdCompany_Day",
                schema: "monitor",
                table: "Mon_UsageDaily",
                columns: new[] { "IdCompany", "Day" });

            migrationBuilder.CreateIndex(
                name: "IX_Mon_UsageEvent_Data",
                schema: "monitor",
                table: "Mon_UsageEvent",
                column: "Data");

            migrationBuilder.CreateIndex(
                name: "IX_Mon_UsageEvent_IdCompany_Data",
                schema: "monitor",
                table: "Mon_UsageEvent",
                columns: new[] { "IdCompany", "Data" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "Mon_AccessEvent",
                schema: "monitor");

            migrationBuilder.DropTable(
                name: "Mon_ApiStat",
                schema: "monitor");

            migrationBuilder.DropTable(
                name: "Mon_AssistantEvent",
                schema: "monitor");

            migrationBuilder.DropTable(
                name: "Mon_AuditEvent",
                schema: "monitor");

            migrationBuilder.DropTable(
                name: "Mon_ErrorGroup",
                schema: "monitor");

            migrationBuilder.DropTable(
                name: "Mon_JobRun",
                schema: "monitor");

            migrationBuilder.DropTable(
                name: "Mon_UsageDaily",
                schema: "monitor");

            migrationBuilder.DropTable(
                name: "Mon_UsageEvent",
                schema: "monitor");

            migrationBuilder.DropColumn(
                name: "LastAccessAt",
                schema: "public",
                table: "AspNetUsers");

            migrationBuilder.DropColumn(
                name: "LastAccessDevice",
                schema: "public",
                table: "AspNetUsers");
        }
    }
}
