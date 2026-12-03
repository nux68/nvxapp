using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

#pragma warning disable CA1814 // Prefer jagged arrays over multidimensional

namespace nvxapp.server.data.Migrations.Public
{
    /// <inheritdoc />
    public partial class AddFreeCompanyLimitsAndSignupSwitch : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "GiorniExport",
                schema: "public",
                table: "Lic_Piano",
                type: "integer",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "MaxDipendentiSenzaAccesso",
                schema: "public",
                table: "Lic_Piano",
                type: "integer",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "MaxReparti",
                schema: "public",
                table: "Lic_Piano",
                type: "integer",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "MaxSedi",
                schema: "public",
                table: "Lic_Piano",
                type: "integer",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "GiorniExportBloccato",
                schema: "public",
                table: "Lic_Abbonamento",
                type: "integer",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "MaxDipendentiSenzaAccessoBloccato",
                schema: "public",
                table: "Lic_Abbonamento",
                type: "integer",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "MaxRepartiBloccato",
                schema: "public",
                table: "Lic_Abbonamento",
                type: "integer",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "MaxSediBloccato",
                schema: "public",
                table: "Lic_Abbonamento",
                type: "integer",
                nullable: true);

            migrationBuilder.AddColumn<bool>(
                name: "DiskAlertActive",
                schema: "public",
                table: "BaseConfiguration",
                type: "boolean",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<int>(
                name: "DiskAlertThresholdPercent",
                schema: "public",
                table: "BaseConfiguration",
                type: "integer",
                nullable: false,
                defaultValue: 80);

            migrationBuilder.AddColumn<bool>(
                name: "FreeSignupsClosed",
                schema: "public",
                table: "BaseConfiguration",
                type: "boolean",
                nullable: false,
                defaultValue: false);

            migrationBuilder.InsertData(
                schema: "public",
                table: "AppSetting",
                columns: new[] { "Key", "ModifiedDate", "Value" },
                values: new object[,]
                {
                    { "Licenze_GiorniExport_Free", null, "7" },
                    { "Licenze_GiorniExport_Pro", null, "90" },
                    { "Licenze_GiorniExport_Standard", null, "30" },
                    { "Licenze_MaxDipendentiSenzaAccesso_Free", null, "25" },
                    { "Licenze_MaxDipendentiSenzaAccesso_Pro", null, "" },
                    { "Licenze_MaxDipendentiSenzaAccesso_Standard", null, "100" },
                    { "Licenze_MaxReparti_Free", null, "5" },
                    { "Licenze_MaxReparti_Pro", null, "" },
                    { "Licenze_MaxReparti_Standard", null, "30" },
                    { "Licenze_MaxSedi_Free", null, "2" },
                    { "Licenze_MaxSedi_Pro", null, "" },
                    { "Licenze_MaxSedi_Standard", null, "10" }
                });

            migrationBuilder.UpdateData(
                schema: "public",
                table: "BaseConfiguration",
                keyColumn: "Id",
                keyValue: 1,
                columns: new[] { "DiskAlertActive", "DiskAlertThresholdPercent", "FreeSignupsClosed" },
                values: new object[] { false, 80, false });

            // --- Piani dei listini gia' presenti (ANALISI_INFRASTRUCTURE_LICENZE.md §5.2, §5.5): i nuovi limiti dell'azienda prendono i valori
            // predefiniti del livello su ogni piano (Free = 1, Standard = 2, Pro = 3); chi li ha gia' cambiati a mano non esiste ancora: sono colonne nuove ---
            migrationBuilder.Sql(@"UPDATE public.""Lic_Piano"" SET
                    ""MaxSedi"" = CASE ""Livello"" WHEN 1 THEN 2 WHEN 2 THEN 10 ELSE NULL END,
                    ""MaxReparti"" = CASE ""Livello"" WHEN 1 THEN 5 WHEN 2 THEN 30 ELSE NULL END,
                    ""MaxDipendentiSenzaAccesso"" = CASE ""Livello"" WHEN 1 THEN 25 WHEN 2 THEN 100 ELSE NULL END,
                    ""GiorniExport"" = CASE ""Livello"" WHEN 1 THEN 7 WHEN 2 THEN 30 ELSE 90 END;");

            // --- Abbonamenti gia' presenti: i nuovi limiti sono quelli del piano (nessuna licenza perde niente: non si cancellano ne' si disattivano dati,
            // un'azienda che supera il limite non puo' solo aggiungerne altri) ---
            migrationBuilder.Sql(@"UPDATE public.""Lic_Abbonamento"" a
                SET ""MaxSediBloccato"" = p.""MaxSedi"", ""MaxRepartiBloccato"" = p.""MaxReparti"",
                    ""MaxDipendentiSenzaAccessoBloccato"" = p.""MaxDipendentiSenzaAccesso"", ""GiorniExportBloccato"" = p.""GiorniExport""
                FROM public.""Lic_Piano"" p
                WHERE p.""Id"" = a.""IdPiano"";");
            // abbonamenti il cui piano non esiste piu': valori predefiniti del livello
            migrationBuilder.Sql(@"UPDATE public.""Lic_Abbonamento"" SET
                    ""MaxSediBloccato"" = CASE ""Livello"" WHEN 1 THEN 2 WHEN 2 THEN 10 ELSE NULL END,
                    ""MaxRepartiBloccato"" = CASE ""Livello"" WHEN 1 THEN 5 WHEN 2 THEN 30 ELSE NULL END,
                    ""MaxDipendentiSenzaAccessoBloccato"" = CASE ""Livello"" WHEN 1 THEN 25 WHEN 2 THEN 100 ELSE NULL END,
                    ""GiorniExportBloccato"" = CASE ""Livello"" WHEN 1 THEN 7 WHEN 2 THEN 30 ELSE 90 END
                WHERE ""IdPiano"" IS NULL;");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DeleteData(
                schema: "public",
                table: "AppSetting",
                keyColumn: "Key",
                keyValue: "Licenze_GiorniExport_Free");

            migrationBuilder.DeleteData(
                schema: "public",
                table: "AppSetting",
                keyColumn: "Key",
                keyValue: "Licenze_GiorniExport_Pro");

            migrationBuilder.DeleteData(
                schema: "public",
                table: "AppSetting",
                keyColumn: "Key",
                keyValue: "Licenze_GiorniExport_Standard");

            migrationBuilder.DeleteData(
                schema: "public",
                table: "AppSetting",
                keyColumn: "Key",
                keyValue: "Licenze_MaxDipendentiSenzaAccesso_Free");

            migrationBuilder.DeleteData(
                schema: "public",
                table: "AppSetting",
                keyColumn: "Key",
                keyValue: "Licenze_MaxDipendentiSenzaAccesso_Pro");

            migrationBuilder.DeleteData(
                schema: "public",
                table: "AppSetting",
                keyColumn: "Key",
                keyValue: "Licenze_MaxDipendentiSenzaAccesso_Standard");

            migrationBuilder.DeleteData(
                schema: "public",
                table: "AppSetting",
                keyColumn: "Key",
                keyValue: "Licenze_MaxReparti_Free");

            migrationBuilder.DeleteData(
                schema: "public",
                table: "AppSetting",
                keyColumn: "Key",
                keyValue: "Licenze_MaxReparti_Pro");

            migrationBuilder.DeleteData(
                schema: "public",
                table: "AppSetting",
                keyColumn: "Key",
                keyValue: "Licenze_MaxReparti_Standard");

            migrationBuilder.DeleteData(
                schema: "public",
                table: "AppSetting",
                keyColumn: "Key",
                keyValue: "Licenze_MaxSedi_Free");

            migrationBuilder.DeleteData(
                schema: "public",
                table: "AppSetting",
                keyColumn: "Key",
                keyValue: "Licenze_MaxSedi_Pro");

            migrationBuilder.DeleteData(
                schema: "public",
                table: "AppSetting",
                keyColumn: "Key",
                keyValue: "Licenze_MaxSedi_Standard");

            migrationBuilder.DropColumn(
                name: "GiorniExport",
                schema: "public",
                table: "Lic_Piano");

            migrationBuilder.DropColumn(
                name: "MaxDipendentiSenzaAccesso",
                schema: "public",
                table: "Lic_Piano");

            migrationBuilder.DropColumn(
                name: "MaxReparti",
                schema: "public",
                table: "Lic_Piano");

            migrationBuilder.DropColumn(
                name: "MaxSedi",
                schema: "public",
                table: "Lic_Piano");

            migrationBuilder.DropColumn(
                name: "GiorniExportBloccato",
                schema: "public",
                table: "Lic_Abbonamento");

            migrationBuilder.DropColumn(
                name: "MaxDipendentiSenzaAccessoBloccato",
                schema: "public",
                table: "Lic_Abbonamento");

            migrationBuilder.DropColumn(
                name: "MaxRepartiBloccato",
                schema: "public",
                table: "Lic_Abbonamento");

            migrationBuilder.DropColumn(
                name: "MaxSediBloccato",
                schema: "public",
                table: "Lic_Abbonamento");

            migrationBuilder.DropColumn(
                name: "DiskAlertActive",
                schema: "public",
                table: "BaseConfiguration");

            migrationBuilder.DropColumn(
                name: "DiskAlertThresholdPercent",
                schema: "public",
                table: "BaseConfiguration");

            migrationBuilder.DropColumn(
                name: "FreeSignupsClosed",
                schema: "public",
                table: "BaseConfiguration");
        }
    }
}
