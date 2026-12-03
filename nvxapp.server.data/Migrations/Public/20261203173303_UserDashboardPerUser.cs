using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace nvxapp.server.data.Migrations.Public
{
    /// <inheritdoc />
    public partial class UserDashboardPerUser : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            // una sola dashboard per utente: se un utente ne ha piu' d'una (una per azienda) resta la piu' recente
            // (ultima modifica, poi la creata per ultima)
            migrationBuilder.Sql(@"
                DELETE FROM public.""UserDashboard"" d
                USING (
                    SELECT ""Id"", ROW_NUMBER() OVER (PARTITION BY ""IdAspNetUsers""
                           ORDER BY COALESCE(""ModifiedDate"", ""CreationDate"") DESC NULLS LAST, ""Id"" DESC) AS n
                    FROM public.""UserDashboard""
                ) x
                WHERE d.""Id"" = x.""Id"" AND x.n > 1;");

            migrationBuilder.DropForeignKey(
                name: "FK_UserDashboard_Company_IdCompany",
                schema: "public",
                table: "UserDashboard");

            migrationBuilder.DropIndex(
                name: "IX_UserDashboard_IdAspNetUsers_IdCompany",
                schema: "public",
                table: "UserDashboard");

            migrationBuilder.DropIndex(
                name: "IX_UserDashboard_IdAspNetUsers_SenzaAzienda",
                schema: "public",
                table: "UserDashboard");

            migrationBuilder.DropIndex(
                name: "IX_UserDashboard_IdCompany",
                schema: "public",
                table: "UserDashboard");

            migrationBuilder.DropColumn(
                name: "IdCompany",
                schema: "public",
                table: "UserDashboard");

            migrationBuilder.CreateIndex(
                name: "IX_UserDashboard_IdAspNetUsers",
                schema: "public",
                table: "UserDashboard",
                column: "IdAspNetUsers",
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_UserDashboard_IdAspNetUsers",
                schema: "public",
                table: "UserDashboard");

            migrationBuilder.AddColumn<int>(
                name: "IdCompany",
                schema: "public",
                table: "UserDashboard",
                type: "integer",
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_UserDashboard_IdAspNetUsers_IdCompany",
                schema: "public",
                table: "UserDashboard",
                columns: new[] { "IdAspNetUsers", "IdCompany" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_UserDashboard_IdAspNetUsers_SenzaAzienda",
                schema: "public",
                table: "UserDashboard",
                column: "IdAspNetUsers",
                unique: true,
                filter: "\"IdCompany\" IS NULL");

            migrationBuilder.CreateIndex(
                name: "IX_UserDashboard_IdCompany",
                schema: "public",
                table: "UserDashboard",
                column: "IdCompany");

            migrationBuilder.AddForeignKey(
                name: "FK_UserDashboard_Company_IdCompany",
                schema: "public",
                table: "UserDashboard",
                column: "IdCompany",
                principalSchema: "public",
                principalTable: "Company",
                principalColumn: "Id",
                onDelete: ReferentialAction.Cascade);
        }
    }
}
