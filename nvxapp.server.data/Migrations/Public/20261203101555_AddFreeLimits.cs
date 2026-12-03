using System;
using Microsoft.EntityFrameworkCore.Migrations;
using Npgsql.EntityFrameworkCore.PostgreSQL.Metadata;

#nullable disable

#pragma warning disable CA1814 // Prefer jagged arrays over multidimensional

namespace nvxapp.server.data.Migrations.Public
{
    /// <inheritdoc />
    public partial class AddFreeLimits : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<bool>(
                name: "EmailNotifiche",
                schema: "public",
                table: "Lic_Piano",
                type: "boolean",
                nullable: false,
                defaultValue: true);

            migrationBuilder.AddColumn<int>(
                name: "MaxDomandeAIMese",
                schema: "public",
                table: "Lic_Piano",
                type: "integer",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "MaxFileMB",
                schema: "public",
                table: "Lic_Piano",
                type: "integer",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "MaxTokenRisposta",
                schema: "public",
                table: "Lic_Piano",
                type: "integer",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "MaxVersioni",
                schema: "public",
                table: "Lic_Piano",
                type: "integer",
                nullable: true);

            migrationBuilder.AddColumn<bool>(
                name: "EmailNotificheBloccato",
                schema: "public",
                table: "Lic_Abbonamento",
                type: "boolean",
                nullable: false,
                defaultValue: true);

            migrationBuilder.AddColumn<int>(
                name: "MaxDomandeAIMeseBloccato",
                schema: "public",
                table: "Lic_Abbonamento",
                type: "integer",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "MaxFileMBBloccato",
                schema: "public",
                table: "Lic_Abbonamento",
                type: "integer",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "MaxTokenRispostaBloccato",
                schema: "public",
                table: "Lic_Abbonamento",
                type: "integer",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "MaxVersioniBloccato",
                schema: "public",
                table: "Lic_Abbonamento",
                type: "integer",
                nullable: true);

            migrationBuilder.CreateTable(
                name: "AiConsumoMensile",
                schema: "public",
                columns: table => new
                {
                    Id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    IdCompany = table.Column<int>(type: "integer", nullable: false),
                    Anno = table.Column<int>(type: "integer", nullable: false),
                    Mese = table.Column<int>(type: "integer", nullable: false),
                    Domande = table.Column<int>(type: "integer", nullable: false),
                    ModifiedDate = table.Column<DateTime>(type: "timestamp without time zone", nullable: true),
                    CreationDate = table.Column<DateTime>(type: "timestamp without time zone", nullable: true),
                    ChangeUser = table.Column<string>(type: "character varying(256)", maxLength: 256, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_AiConsumoMensile", x => x.Id);
                    table.ForeignKey(
                        name: "FK_AiConsumoMensile_Company_IdCompany",
                        column: x => x.IdCompany,
                        principalSchema: "public",
                        principalTable: "Company",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            // Nuovi valori Free di utenti e spazio (25 utenti, 250 MB), SOLO dove il valore e' ancora il vecchio predefinito (10 e 1024):
            // se il SuperUser li aveva gia' cambiati non si toccano (invece dell'UpdateData generato, che li avrebbe sovrascritti).
            migrationBuilder.Sql(@"UPDATE public.""AppSetting"" SET ""Value"" = '25' WHERE ""Key"" = 'Licenze_MaxUtenti_Free' AND ""Value"" = '10';");
            migrationBuilder.Sql(@"UPDATE public.""AppSetting"" SET ""Value"" = '250' WHERE ""Key"" = 'Licenze_MaxSpazioMB_Free' AND ""Value"" = '1024';");

            migrationBuilder.InsertData(
                schema: "public",
                table: "AppSetting",
                columns: new[] { "Key", "ModifiedDate", "Value" },
                values: new object[,]
                {
                    { "Licenze_EmailNotifiche_Free", null, "false" },
                    { "Licenze_EmailNotifiche_Pro", null, "true" },
                    { "Licenze_EmailNotifiche_Standard", null, "true" },
                    { "Licenze_MaxDomandeAI_Free", null, "100" },
                    { "Licenze_MaxDomandeAI_Pro", null, "2000" },
                    { "Licenze_MaxDomandeAI_Standard", null, "500" },
                    { "Licenze_MaxFileMB_Free", null, "5" },
                    { "Licenze_MaxFileMB_Pro", null, "100" },
                    { "Licenze_MaxFileMB_Standard", null, "25" },
                    { "Licenze_MaxTokenRisposta_Free", null, "800" },
                    { "Licenze_MaxTokenRisposta_Pro", null, "" },
                    { "Licenze_MaxTokenRisposta_Standard", null, "2000" },
                    { "Licenze_MaxVersioni_Free", null, "3" },
                    { "Licenze_MaxVersioni_Pro", null, "" },
                    { "Licenze_MaxVersioni_Standard", null, "10" }
                });

            migrationBuilder.CreateIndex(
                name: "IX_AiConsumoMensile_IdCompany_Anno_Mese",
                schema: "public",
                table: "AiConsumoMensile",
                columns: new[] { "IdCompany", "Anno", "Mese" },
                unique: true);

            // --- Piani dei listini gia' presenti (ANALISI_INFRASTRUCTURE_LICENZE.md §5.2) ---
            // Piani Free: utenti 10 -> 25 e spazio 1024 -> 250 MB solo se sono ancora i vecchi predefiniti (un valore scelto a mano non si tocca).
            migrationBuilder.Sql(@"UPDATE public.""Lic_Piano"" SET ""MaxUtenti"" = 25 WHERE ""Livello"" = 1 AND ""MaxUtenti"" = 10;");
            migrationBuilder.Sql(@"UPDATE public.""Lic_Piano"" SET ""MaxSpazioMB"" = 250 WHERE ""Livello"" = 1 AND ""MaxSpazioMB"" = 1024;");
            // Nuovi limiti con i valori predefiniti del livello: domande AI ed email su ogni piano; file e versioni solo sui listini del Documentale (4) e Cumulativo (100).
            migrationBuilder.Sql(@"UPDATE public.""Lic_Piano"" SET ""MaxDomandeAIMese"" = CASE ""Livello"" WHEN 1 THEN 100 WHEN 2 THEN 500 ELSE 2000 END, ""EmailNotifiche"" = (""Livello"" <> 1), ""MaxTokenRisposta"" = CASE ""Livello"" WHEN 1 THEN 800 WHEN 2 THEN 2000 ELSE NULL END;");
            migrationBuilder.Sql(@"UPDATE public.""Lic_Piano"" p
                SET ""MaxFileMB"" = CASE p.""Livello"" WHEN 1 THEN 5 WHEN 2 THEN 25 ELSE 100 END,
                    ""MaxVersioni"" = CASE p.""Livello"" WHEN 1 THEN 3 WHEN 2 THEN 10 ELSE NULL END
                FROM public.""Lic_Listino"" l
                WHERE l.""Id"" = p.""IdListino"" AND l.""Ambito"" IN (4, 100);");

            // --- Abbonamenti gia' presenti: i nuovi limiti sono quelli del piano; il limite utenti Free 10 -> 25 vale subito (alzare vale subito, §5.1);
            // lo spazio Free scende a 250 MB dal rinnovo (abbassare vale dal rinnovo) ---
            migrationBuilder.Sql(@"UPDATE public.""Lic_Abbonamento"" SET ""MaxUtentiBloccato"" = 25 WHERE ""Livello"" = 1 AND ""MaxUtentiBloccato"" = 10;");
            migrationBuilder.Sql(@"UPDATE public.""Lic_Abbonamento"" a
                SET ""MaxDomandeAIMeseBloccato"" = p.""MaxDomandeAIMese"", ""EmailNotificheBloccato"" = p.""EmailNotifiche"",
                    ""MaxFileMBBloccato"" = p.""MaxFileMB"", ""MaxVersioniBloccato"" = p.""MaxVersioni"", ""MaxTokenRispostaBloccato"" = p.""MaxTokenRisposta""
                FROM public.""Lic_Piano"" p
                WHERE p.""Id"" = a.""IdPiano"";");
            // abbonamenti il cui piano non esiste piu': valori predefiniti del livello
            migrationBuilder.Sql(@"UPDATE public.""Lic_Abbonamento"" SET
                    ""MaxDomandeAIMeseBloccato"" = CASE ""Livello"" WHEN 1 THEN 100 WHEN 2 THEN 500 ELSE 2000 END,
                    ""EmailNotificheBloccato"" = (""Livello"" <> 1),
                    ""MaxTokenRispostaBloccato"" = CASE ""Livello"" WHEN 1 THEN 800 WHEN 2 THEN 2000 ELSE NULL END,
                    ""MaxFileMBBloccato"" = CASE WHEN ""Ambito"" IN (4, 100) THEN CASE ""Livello"" WHEN 1 THEN 5 WHEN 2 THEN 25 ELSE 100 END END,
                    ""MaxVersioniBloccato"" = CASE WHEN ""Ambito"" IN (4, 100) THEN CASE ""Livello"" WHEN 1 THEN 3 WHEN 2 THEN 10 END END
                WHERE ""IdPiano"" IS NULL;");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "AiConsumoMensile",
                schema: "public");

            migrationBuilder.DeleteData(
                schema: "public",
                table: "AppSetting",
                keyColumn: "Key",
                keyValue: "Licenze_EmailNotifiche_Free");

            migrationBuilder.DeleteData(
                schema: "public",
                table: "AppSetting",
                keyColumn: "Key",
                keyValue: "Licenze_EmailNotifiche_Pro");

            migrationBuilder.DeleteData(
                schema: "public",
                table: "AppSetting",
                keyColumn: "Key",
                keyValue: "Licenze_EmailNotifiche_Standard");

            migrationBuilder.DeleteData(
                schema: "public",
                table: "AppSetting",
                keyColumn: "Key",
                keyValue: "Licenze_MaxDomandeAI_Free");

            migrationBuilder.DeleteData(
                schema: "public",
                table: "AppSetting",
                keyColumn: "Key",
                keyValue: "Licenze_MaxDomandeAI_Pro");

            migrationBuilder.DeleteData(
                schema: "public",
                table: "AppSetting",
                keyColumn: "Key",
                keyValue: "Licenze_MaxDomandeAI_Standard");

            migrationBuilder.DeleteData(
                schema: "public",
                table: "AppSetting",
                keyColumn: "Key",
                keyValue: "Licenze_MaxFileMB_Free");

            migrationBuilder.DeleteData(
                schema: "public",
                table: "AppSetting",
                keyColumn: "Key",
                keyValue: "Licenze_MaxFileMB_Pro");

            migrationBuilder.DeleteData(
                schema: "public",
                table: "AppSetting",
                keyColumn: "Key",
                keyValue: "Licenze_MaxFileMB_Standard");

            migrationBuilder.DeleteData(
                schema: "public",
                table: "AppSetting",
                keyColumn: "Key",
                keyValue: "Licenze_MaxTokenRisposta_Free");

            migrationBuilder.DeleteData(
                schema: "public",
                table: "AppSetting",
                keyColumn: "Key",
                keyValue: "Licenze_MaxTokenRisposta_Pro");

            migrationBuilder.DeleteData(
                schema: "public",
                table: "AppSetting",
                keyColumn: "Key",
                keyValue: "Licenze_MaxTokenRisposta_Standard");

            migrationBuilder.DeleteData(
                schema: "public",
                table: "AppSetting",
                keyColumn: "Key",
                keyValue: "Licenze_MaxVersioni_Free");

            migrationBuilder.DeleteData(
                schema: "public",
                table: "AppSetting",
                keyColumn: "Key",
                keyValue: "Licenze_MaxVersioni_Pro");

            migrationBuilder.DeleteData(
                schema: "public",
                table: "AppSetting",
                keyColumn: "Key",
                keyValue: "Licenze_MaxVersioni_Standard");

            migrationBuilder.DropColumn(
                name: "EmailNotifiche",
                schema: "public",
                table: "Lic_Piano");

            migrationBuilder.DropColumn(
                name: "MaxDomandeAIMese",
                schema: "public",
                table: "Lic_Piano");

            migrationBuilder.DropColumn(
                name: "MaxFileMB",
                schema: "public",
                table: "Lic_Piano");

            migrationBuilder.DropColumn(
                name: "MaxTokenRisposta",
                schema: "public",
                table: "Lic_Piano");

            migrationBuilder.DropColumn(
                name: "MaxVersioni",
                schema: "public",
                table: "Lic_Piano");

            migrationBuilder.DropColumn(
                name: "EmailNotificheBloccato",
                schema: "public",
                table: "Lic_Abbonamento");

            migrationBuilder.DropColumn(
                name: "MaxDomandeAIMeseBloccato",
                schema: "public",
                table: "Lic_Abbonamento");

            migrationBuilder.DropColumn(
                name: "MaxFileMBBloccato",
                schema: "public",
                table: "Lic_Abbonamento");

            migrationBuilder.DropColumn(
                name: "MaxTokenRispostaBloccato",
                schema: "public",
                table: "Lic_Abbonamento");

            migrationBuilder.DropColumn(
                name: "MaxVersioniBloccato",
                schema: "public",
                table: "Lic_Abbonamento");

            // ritorno ai vecchi predefiniti, solo dove i valori sono ancora quelli nuovi
            migrationBuilder.Sql(@"UPDATE public.""AppSetting"" SET ""Value"" = '1024' WHERE ""Key"" = 'Licenze_MaxSpazioMB_Free' AND ""Value"" = '250';");
            migrationBuilder.Sql(@"UPDATE public.""AppSetting"" SET ""Value"" = '10' WHERE ""Key"" = 'Licenze_MaxUtenti_Free' AND ""Value"" = '25';");
        }
    }
}
