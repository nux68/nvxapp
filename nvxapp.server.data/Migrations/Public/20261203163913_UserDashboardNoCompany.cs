using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace nvxapp.server.data.Migrations.Public
{
    /// <inheritdoc />
    public partial class UserDashboardNoCompany : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AlterColumn<int>(
                name: "IdCompany",
                schema: "public",
                table: "UserDashboard",
                type: "integer",
                nullable: true,
                oldClrType: typeof(int),
                oldType: "integer");

            migrationBuilder.CreateIndex(
                name: "IX_UserDashboard_IdAspNetUsers_SenzaAzienda",
                schema: "public",
                table: "UserDashboard",
                column: "IdAspNetUsers",
                unique: true,
                filter: "\"IdCompany\" IS NULL");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_UserDashboard_IdAspNetUsers_SenzaAzienda",
                schema: "public",
                table: "UserDashboard");

            migrationBuilder.AlterColumn<int>(
                name: "IdCompany",
                schema: "public",
                table: "UserDashboard",
                type: "integer",
                nullable: false,
                defaultValue: 0,
                oldClrType: typeof(int),
                oldType: "integer",
                oldNullable: true);
        }
    }
}
