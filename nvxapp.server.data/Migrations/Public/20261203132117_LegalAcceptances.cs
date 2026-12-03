using System;
using Microsoft.EntityFrameworkCore.Migrations;
using Npgsql.EntityFrameworkCore.PostgreSQL.Metadata;

#nullable disable

namespace nvxapp.server.data.Migrations.Public
{
    /// <inheritdoc />
    public partial class LegalAcceptances : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<DateTime>(
                name: "AcceptedAt",
                schema: "public",
                table: "CompanyRegistrationRequest",
                type: "timestamp without time zone",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "AcceptedIp",
                schema: "public",
                table: "CompanyRegistrationRequest",
                type: "character varying(45)",
                maxLength: 45,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "DpaVersion",
                schema: "public",
                table: "CompanyRegistrationRequest",
                type: "character varying(20)",
                maxLength: 20,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "PrivacyVersion",
                schema: "public",
                table: "CompanyRegistrationRequest",
                type: "character varying(20)",
                maxLength: 20,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "TermsVersion",
                schema: "public",
                table: "CompanyRegistrationRequest",
                type: "character varying(20)",
                maxLength: 20,
                nullable: true);

            migrationBuilder.CreateTable(
                name: "LegalAcceptance",
                schema: "public",
                columns: table => new
                {
                    Id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    IdAspNetUsers = table.Column<string>(type: "text", nullable: false),
                    IdCompany = table.Column<int>(type: "integer", nullable: true),
                    Document = table.Column<int>(type: "integer", nullable: false),
                    Kind = table.Column<int>(type: "integer", nullable: false),
                    Version = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    AcceptedAt = table.Column<DateTime>(type: "timestamp without time zone", nullable: false),
                    IpAddress = table.Column<string>(type: "character varying(45)", maxLength: 45, nullable: true),
                    ModifiedDate = table.Column<DateTime>(type: "timestamp without time zone", nullable: true),
                    CreationDate = table.Column<DateTime>(type: "timestamp without time zone", nullable: true),
                    ChangeUser = table.Column<string>(type: "character varying(256)", maxLength: 256, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_LegalAcceptance", x => x.Id);
                    table.ForeignKey(
                        name: "FK_LegalAcceptance_AspNetUsers_IdAspNetUsers",
                        column: x => x.IdAspNetUsers,
                        principalSchema: "public",
                        principalTable: "AspNetUsers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_LegalAcceptance_Company_IdCompany",
                        column: x => x.IdCompany,
                        principalSchema: "public",
                        principalTable: "Company",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_LegalAcceptance_IdAspNetUsers_Document_Version",
                schema: "public",
                table: "LegalAcceptance",
                columns: new[] { "IdAspNetUsers", "Document", "Version" });

            migrationBuilder.CreateIndex(
                name: "IX_LegalAcceptance_IdCompany_Document_Version",
                schema: "public",
                table: "LegalAcceptance",
                columns: new[] { "IdCompany", "Document", "Version" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "LegalAcceptance",
                schema: "public");

            migrationBuilder.DropColumn(
                name: "AcceptedAt",
                schema: "public",
                table: "CompanyRegistrationRequest");

            migrationBuilder.DropColumn(
                name: "AcceptedIp",
                schema: "public",
                table: "CompanyRegistrationRequest");

            migrationBuilder.DropColumn(
                name: "DpaVersion",
                schema: "public",
                table: "CompanyRegistrationRequest");

            migrationBuilder.DropColumn(
                name: "PrivacyVersion",
                schema: "public",
                table: "CompanyRegistrationRequest");

            migrationBuilder.DropColumn(
                name: "TermsVersion",
                schema: "public",
                table: "CompanyRegistrationRequest");
        }
    }
}
