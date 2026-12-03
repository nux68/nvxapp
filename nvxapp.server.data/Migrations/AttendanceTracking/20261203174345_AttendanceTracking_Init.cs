using System;
using Microsoft.EntityFrameworkCore.Migrations;
using Npgsql.EntityFrameworkCore.PostgreSQL.Metadata;

#nullable disable

namespace nvxapp.server.data.Migrations.AttendanceTracking
{
    /// <inheritdoc />
    public partial class AttendanceTracking_Init : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "Az_Cfg",
                columns: table => new
                {
                    Id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    IdAz_Anagrafica = table.Column<int>(type: "integer", nullable: false),
                    IdAz_ClienteDefault = table.Column<int>(type: "integer", nullable: true),
                    ApprovazioneTipo = table.Column<int>(type: "integer", maxLength: 50, nullable: false),
                    ModifiedDate = table.Column<DateTime>(type: "timestamp without time zone", nullable: true),
                    CreationDate = table.Column<DateTime>(type: "timestamp without time zone", nullable: true),
                    ChangeUser = table.Column<string>(type: "character varying(256)", maxLength: 256, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Az_Cfg", x => x.Id);
                    table.ForeignKey(
                        name: "FK_Az_Cfg_Az_Anagrafica_IdAz_Anagrafica",
                        column: x => x.IdAz_Anagrafica,
                        principalTable: "Az_Anagrafica",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_Az_Cfg_Az_Cliente_IdAz_ClienteDefault",
                        column: x => x.IdAz_ClienteDefault,
                        principalTable: "Az_Cliente",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.SetNull);
                });

            migrationBuilder.CreateTable(
                name: "Az_Commessa",
                columns: table => new
                {
                    Id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    IdAz_Anagrafica = table.Column<int>(type: "integer", nullable: false),
                    Descrizione = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    IdAz_Cliente = table.Column<int>(type: "integer", nullable: false),
                    Default = table.Column<bool>(type: "boolean", nullable: false),
                    ModifiedDate = table.Column<DateTime>(type: "timestamp without time zone", nullable: true),
                    CreationDate = table.Column<DateTime>(type: "timestamp without time zone", nullable: true),
                    ChangeUser = table.Column<string>(type: "character varying(256)", maxLength: 256, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Az_Commessa", x => x.Id);
                    table.ForeignKey(
                        name: "FK_Az_Commessa_Az_Anagrafica_IdAz_Anagrafica",
                        column: x => x.IdAz_Anagrafica,
                        principalTable: "Az_Anagrafica",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_Az_Commessa_Az_Cliente_IdAz_Cliente",
                        column: x => x.IdAz_Cliente,
                        principalTable: "Az_Cliente",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "Az_SediRepartoUser",
                columns: table => new
                {
                    Id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    IdAz_SediReparto = table.Column<int>(type: "integer", nullable: false),
                    IdAspNetUsers = table.Column<string>(type: "text", nullable: false),
                    EnabledToAdmin = table.Column<bool>(type: "boolean", nullable: false),
                    EnabledToApproval = table.Column<bool>(type: "boolean", nullable: false),
                    ApprovalZOrder = table.Column<int>(type: "integer", nullable: false),
                    UserInDepartment = table.Column<bool>(type: "boolean", nullable: false),
                    DataDal = table.Column<DateTime>(type: "timestamp without time zone", nullable: true),
                    DataAl = table.Column<DateTime>(type: "timestamp without time zone", nullable: true),
                    ModifiedDate = table.Column<DateTime>(type: "timestamp without time zone", nullable: true),
                    CreationDate = table.Column<DateTime>(type: "timestamp without time zone", nullable: true),
                    ChangeUser = table.Column<string>(type: "character varying(256)", maxLength: 256, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Az_SediRepartoUser", x => x.Id);
                    table.ForeignKey(
                        name: "FK_Az_SediRepartoUser_AspNetUsers_IdAspNetUsers",
                        column: x => x.IdAspNetUsers,
                        principalSchema: "public",
                        principalTable: "AspNetUsers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_Az_SediRepartoUser_Az_SediReparto_IdAz_SediReparto",
                        column: x => x.IdAz_SediReparto,
                        principalTable: "Az_SediReparto",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "Az_SediTimbratura",
                columns: table => new
                {
                    Id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    IdAz_Sedi = table.Column<int>(type: "integer", nullable: false),
                    Latitudine = table.Column<double>(type: "double precision", nullable: true),
                    Longitudine = table.Column<double>(type: "double precision", nullable: true),
                    RaggioMetri = table.Column<int>(type: "integer", nullable: false),
                    RegolaGeofence = table.Column<int>(type: "integer", nullable: false),
                    QrAttivo = table.Column<bool>(type: "boolean", nullable: false),
                    QrObbligatorio = table.Column<bool>(type: "boolean", nullable: false),
                    QrSegreto = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: true),
                    QrDurataSecondi = table.Column<int>(type: "integer", nullable: false),
                    KioskAttivo = table.Column<bool>(type: "boolean", nullable: false),
                    KioskToken = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: true),
                    DifferitaMaxOre = table.Column<int>(type: "integer", nullable: false),
                    ModifiedDate = table.Column<DateTime>(type: "timestamp without time zone", nullable: true),
                    CreationDate = table.Column<DateTime>(type: "timestamp without time zone", nullable: true),
                    ChangeUser = table.Column<string>(type: "character varying(256)", maxLength: 256, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Az_SediTimbratura", x => x.Id);
                    table.ForeignKey(
                        name: "FK_Az_SediTimbratura_Az_Sedi_IdAz_Sedi",
                        column: x => x.IdAz_Sedi,
                        principalTable: "Az_Sedi",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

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

            migrationBuilder.CreateTable(
                name: "Dip_TimbraturaPin",
                columns: table => new
                {
                    Id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    IdDip_Anagrafica = table.Column<int>(type: "integer", nullable: false),
                    IdAz_Anagrafica = table.Column<int>(type: "integer", nullable: false),
                    PinHash = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: true),
                    Badge = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: true),
                    ModifiedDate = table.Column<DateTime>(type: "timestamp without time zone", nullable: true),
                    CreationDate = table.Column<DateTime>(type: "timestamp without time zone", nullable: true),
                    ChangeUser = table.Column<string>(type: "character varying(256)", maxLength: 256, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Dip_TimbraturaPin", x => x.Id);
                    table.ForeignKey(
                        name: "FK_Dip_TimbraturaPin_Dip_Anagrafica_IdDip_Anagrafica",
                        column: x => x.IdDip_Anagrafica,
                        principalTable: "Dip_Anagrafica",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "My_template1",
                columns: table => new
                {
                    Id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    IdAz_Anagrafica = table.Column<int>(type: "integer", nullable: false),
                    Descrizione = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    ModifiedDate = table.Column<DateTime>(type: "timestamp without time zone", nullable: true),
                    CreationDate = table.Column<DateTime>(type: "timestamp without time zone", nullable: true),
                    ChangeUser = table.Column<string>(type: "character varying(256)", maxLength: 256, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_My_template1", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "Par_Arrotondamenti",
                columns: table => new
                {
                    Id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    IdAz_Anagrafica = table.Column<int>(type: "integer", nullable: false),
                    Codice = table.Column<string>(type: "character varying(10)", maxLength: 10, nullable: false),
                    Descrizione = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    Dalle = table.Column<TimeOnly>(type: "time without time zone", nullable: true),
                    Alle = table.Column<TimeOnly>(type: "time without time zone", nullable: true),
                    ArrotondamentoTipo = table.Column<int>(type: "integer", nullable: true),
                    ArrotondamentoValore = table.Column<int>(type: "integer", nullable: true),
                    ArrotondamentoVerso = table.Column<int>(type: "integer", nullable: true),
                    ModifiedDate = table.Column<DateTime>(type: "timestamp without time zone", nullable: true),
                    CreationDate = table.Column<DateTime>(type: "timestamp without time zone", nullable: true),
                    ChangeUser = table.Column<string>(type: "character varying(256)", maxLength: 256, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Par_Arrotondamenti", x => x.Id);
                    table.ForeignKey(
                        name: "FK_Par_Arrotondamenti_Az_Anagrafica_IdAz_Anagrafica",
                        column: x => x.IdAz_Anagrafica,
                        principalTable: "Az_Anagrafica",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "Par_Attivita",
                columns: table => new
                {
                    Id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    IdAz_Anagrafica = table.Column<int>(type: "integer", nullable: false),
                    Descrizione = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    BackgroundColor = table.Column<string>(type: "character varying(7)", maxLength: 7, nullable: true),
                    TextColor = table.Column<string>(type: "character varying(7)", maxLength: 7, nullable: true),
                    Default = table.Column<bool>(type: "boolean", nullable: false),
                    ModifiedDate = table.Column<DateTime>(type: "timestamp without time zone", nullable: true),
                    CreationDate = table.Column<DateTime>(type: "timestamp without time zone", nullable: true),
                    ChangeUser = table.Column<string>(type: "character varying(256)", maxLength: 256, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Par_Attivita", x => x.Id);
                    table.ForeignKey(
                        name: "FK_Par_Attivita_Az_Anagrafica_IdAz_Anagrafica",
                        column: x => x.IdAz_Anagrafica,
                        principalTable: "Az_Anagrafica",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "Par_Causali",
                columns: table => new
                {
                    Id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    IdAz_Anagrafica = table.Column<int>(type: "integer", nullable: false),
                    Descrizione = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    Codice = table.Column<string>(type: "character varying(10)", maxLength: 10, nullable: false),
                    Tipo = table.Column<int>(type: "integer", nullable: false),
                    ModifiedDate = table.Column<DateTime>(type: "timestamp without time zone", nullable: true),
                    CreationDate = table.Column<DateTime>(type: "timestamp without time zone", nullable: true),
                    ChangeUser = table.Column<string>(type: "character varying(256)", maxLength: 256, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Par_Causali", x => x.Id);
                    table.ForeignKey(
                        name: "FK_Par_Causali_Az_Anagrafica_IdAz_Anagrafica",
                        column: x => x.IdAz_Anagrafica,
                        principalTable: "Az_Anagrafica",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "Par_ExportCau",
                columns: table => new
                {
                    Id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    IdAz_Anagrafica = table.Column<int>(type: "integer", nullable: false),
                    Codice = table.Column<string>(type: "character varying(10)", maxLength: 10, nullable: false),
                    Descrizione = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    NoteAI = table.Column<string>(type: "character varying(1000)", maxLength: 1000, nullable: true),
                    RicettaAI = table.Column<string>(type: "text", nullable: true),
                    RicettaHash = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: true),
                    ModifiedDate = table.Column<DateTime>(type: "timestamp without time zone", nullable: true),
                    CreationDate = table.Column<DateTime>(type: "timestamp without time zone", nullable: true),
                    ChangeUser = table.Column<string>(type: "character varying(256)", maxLength: 256, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Par_ExportCau", x => x.Id);
                    table.ForeignKey(
                        name: "FK_Par_ExportCau_Az_Anagrafica_IdAz_Anagrafica",
                        column: x => x.IdAz_Anagrafica,
                        principalTable: "Az_Anagrafica",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "Par_Festivita",
                columns: table => new
                {
                    Id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    IdAz_Anagrafica = table.Column<int>(type: "integer", nullable: false),
                    Descrizione = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    TipoFestivita = table.Column<int>(type: "integer", nullable: false),
                    Data = table.Column<DateTime>(type: "timestamp without time zone", nullable: false),
                    ModifiedDate = table.Column<DateTime>(type: "timestamp without time zone", nullable: true),
                    CreationDate = table.Column<DateTime>(type: "timestamp without time zone", nullable: true),
                    ChangeUser = table.Column<string>(type: "character varying(256)", maxLength: 256, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Par_Festivita", x => x.Id);
                    table.ForeignKey(
                        name: "FK_Par_Festivita_Az_Anagrafica_IdAz_Anagrafica",
                        column: x => x.IdAz_Anagrafica,
                        principalTable: "Az_Anagrafica",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "Par_Formule",
                columns: table => new
                {
                    Id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    IdAz_Anagrafica = table.Column<int>(type: "integer", nullable: false),
                    Codice = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    Titolo = table.Column<string>(type: "character varying(60)", maxLength: 60, nullable: false),
                    Descrizione = table.Column<string>(type: "text", nullable: true),
                    Testo = table.Column<string>(type: "text", nullable: true),
                    Hash = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: true),
                    ModifiedDate = table.Column<DateTime>(type: "timestamp without time zone", nullable: true),
                    CreationDate = table.Column<DateTime>(type: "timestamp without time zone", nullable: true),
                    ChangeUser = table.Column<string>(type: "character varying(256)", maxLength: 256, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Par_Formule", x => x.Id);
                    table.ForeignKey(
                        name: "FK_Par_Formule_Az_Anagrafica_IdAz_Anagrafica",
                        column: x => x.IdAz_Anagrafica,
                        principalTable: "Az_Anagrafica",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "Par_ProfiloFormule",
                columns: table => new
                {
                    Id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    IdAz_Anagrafica = table.Column<int>(type: "integer", nullable: false),
                    Codice = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    Descrizione = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                    ModifiedDate = table.Column<DateTime>(type: "timestamp without time zone", nullable: true),
                    CreationDate = table.Column<DateTime>(type: "timestamp without time zone", nullable: true),
                    ChangeUser = table.Column<string>(type: "character varying(256)", maxLength: 256, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Par_ProfiloFormule", x => x.Id);
                    table.ForeignKey(
                        name: "FK_Par_ProfiloFormule_Az_Anagrafica_IdAz_Anagrafica",
                        column: x => x.IdAz_Anagrafica,
                        principalTable: "Az_Anagrafica",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "Par_TipoSpesa",
                columns: table => new
                {
                    Id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    IdAz_Anagrafica = table.Column<int>(type: "integer", nullable: false),
                    Codice = table.Column<string>(type: "character varying(10)", maxLength: 10, nullable: false),
                    Descrizione = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    Tipo = table.Column<int>(type: "integer", nullable: false),
                    ModifiedDate = table.Column<DateTime>(type: "timestamp without time zone", nullable: true),
                    CreationDate = table.Column<DateTime>(type: "timestamp without time zone", nullable: true),
                    ChangeUser = table.Column<string>(type: "character varying(256)", maxLength: 256, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Par_TipoSpesa", x => x.Id);
                    table.ForeignKey(
                        name: "FK_Par_TipoSpesa_Az_Anagrafica_IdAz_Anagrafica",
                        column: x => x.IdAz_Anagrafica,
                        principalTable: "Az_Anagrafica",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "Az_SubCommessa",
                columns: table => new
                {
                    Id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    IdAz_Commessa = table.Column<int>(type: "integer", nullable: false),
                    Descrizione = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    Default = table.Column<bool>(type: "boolean", nullable: false),
                    Data = table.Column<DateTime>(type: "timestamp without time zone", nullable: false),
                    DataA = table.Column<DateTime>(type: "timestamp without time zone", nullable: false),
                    ModifiedDate = table.Column<DateTime>(type: "timestamp without time zone", nullable: true),
                    CreationDate = table.Column<DateTime>(type: "timestamp without time zone", nullable: true),
                    ChangeUser = table.Column<string>(type: "character varying(256)", maxLength: 256, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Az_SubCommessa", x => x.Id);
                    table.ForeignKey(
                        name: "FK_Az_SubCommessa_Az_Commessa_IdAz_Commessa",
                        column: x => x.IdAz_Commessa,
                        principalTable: "Az_Commessa",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "Az_SediAttivita",
                columns: table => new
                {
                    Id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    IdAz_Sedi = table.Column<int>(type: "integer", nullable: false),
                    IdPar_Attivita = table.Column<int>(type: "integer", nullable: false),
                    ModifiedDate = table.Column<DateTime>(type: "timestamp without time zone", nullable: true),
                    CreationDate = table.Column<DateTime>(type: "timestamp without time zone", nullable: true),
                    ChangeUser = table.Column<string>(type: "character varying(256)", maxLength: 256, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Az_SediAttivita", x => x.Id);
                    table.ForeignKey(
                        name: "FK_Az_SediAttivita_Az_Sedi_IdAz_Sedi",
                        column: x => x.IdAz_Sedi,
                        principalTable: "Az_Sedi",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_Az_SediAttivita_Par_Attivita_IdPar_Attivita",
                        column: x => x.IdPar_Attivita,
                        principalTable: "Par_Attivita",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "Az_SediRepartoAttivita",
                columns: table => new
                {
                    Id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    IdAz_SediReparto = table.Column<int>(type: "integer", nullable: false),
                    IdPar_Attivita = table.Column<int>(type: "integer", nullable: false),
                    ModifiedDate = table.Column<DateTime>(type: "timestamp without time zone", nullable: true),
                    CreationDate = table.Column<DateTime>(type: "timestamp without time zone", nullable: true),
                    ChangeUser = table.Column<string>(type: "character varying(256)", maxLength: 256, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Az_SediRepartoAttivita", x => x.Id);
                    table.ForeignKey(
                        name: "FK_Az_SediRepartoAttivita_Az_SediReparto_IdAz_SediReparto",
                        column: x => x.IdAz_SediReparto,
                        principalTable: "Az_SediReparto",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_Az_SediRepartoAttivita_Par_Attivita_IdPar_Attivita",
                        column: x => x.IdPar_Attivita,
                        principalTable: "Par_Attivita",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "Par_AttivitaCompetenza",
                columns: table => new
                {
                    Id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    IdPar_Attivita = table.Column<int>(type: "integer", nullable: false),
                    IdPar_Competenza = table.Column<int>(type: "integer", nullable: false),
                    ModifiedDate = table.Column<DateTime>(type: "timestamp without time zone", nullable: true),
                    CreationDate = table.Column<DateTime>(type: "timestamp without time zone", nullable: true),
                    ChangeUser = table.Column<string>(type: "character varying(256)", maxLength: 256, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Par_AttivitaCompetenza", x => x.Id);
                    table.ForeignKey(
                        name: "FK_Par_AttivitaCompetenza_Par_Attivita_IdPar_Attivita",
                        column: x => x.IdPar_Attivita,
                        principalTable: "Par_Attivita",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_Par_AttivitaCompetenza_Par_Competenza_IdPar_Competenza",
                        column: x => x.IdPar_Competenza,
                        principalTable: "Par_Competenza",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "Par_Giustificativi",
                columns: table => new
                {
                    Id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    IdAz_Anagrafica = table.Column<int>(type: "integer", nullable: false),
                    Descrizione = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    Codice = table.Column<string>(type: "character varying(10)", maxLength: 10, nullable: false),
                    BackgroundColor = table.Column<string>(type: "character varying(7)", maxLength: 7, nullable: true),
                    TextColor = table.Column<string>(type: "character varying(7)", maxLength: 7, nullable: true),
                    TipoInput = table.Column<int>(type: "integer", nullable: false),
                    Tipo = table.Column<int>(type: "integer", nullable: false),
                    IdCausale = table.Column<int>(type: "integer", nullable: true),
                    Segno = table.Column<int>(type: "integer", nullable: false),
                    VisualizzaInPianoFerie = table.Column<bool>(type: "boolean", nullable: false),
                    TipoContatore = table.Column<int>(type: "integer", nullable: false),
                    BancaOre = table.Column<bool>(type: "boolean", nullable: false),
                    AutorizzaStraordinario = table.Column<bool>(type: "boolean", nullable: false),
                    AnnullaPausa = table.Column<bool>(type: "boolean", nullable: false),
                    LavoroAgile = table.Column<bool>(type: "boolean", nullable: false),
                    ModifiedDate = table.Column<DateTime>(type: "timestamp without time zone", nullable: true),
                    CreationDate = table.Column<DateTime>(type: "timestamp without time zone", nullable: true),
                    ChangeUser = table.Column<string>(type: "character varying(256)", maxLength: 256, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Par_Giustificativi", x => x.Id);
                    table.ForeignKey(
                        name: "FK_Par_Giustificativi_Az_Anagrafica_IdAz_Anagrafica",
                        column: x => x.IdAz_Anagrafica,
                        principalTable: "Az_Anagrafica",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_Par_Giustificativi_Par_Causali_IdCausale",
                        column: x => x.IdCausale,
                        principalTable: "Par_Causali",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "Par_ExportCau_Causali",
                columns: table => new
                {
                    Id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    IdPar_ExportCau = table.Column<int>(type: "integer", nullable: false),
                    IdCausale = table.Column<int>(type: "integer", nullable: false),
                    Codice = table.Column<string>(type: "character varying(10)", maxLength: 10, nullable: false),
                    TipoElaborazione = table.Column<int>(type: "integer", nullable: false),
                    TipoUnita = table.Column<int>(type: "integer", nullable: false),
                    Verso = table.Column<int>(type: "integer", nullable: false),
                    ModifiedDate = table.Column<DateTime>(type: "timestamp without time zone", nullable: true),
                    CreationDate = table.Column<DateTime>(type: "timestamp without time zone", nullable: true),
                    ChangeUser = table.Column<string>(type: "character varying(256)", maxLength: 256, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Par_ExportCau_Causali", x => x.Id);
                    table.ForeignKey(
                        name: "FK_Par_ExportCau_Causali_Par_Causali_IdCausale",
                        column: x => x.IdCausale,
                        principalTable: "Par_Causali",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_Par_ExportCau_Causali_Par_ExportCau_IdPar_ExportCau",
                        column: x => x.IdPar_ExportCau,
                        principalTable: "Par_ExportCau",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "Par_ExportCau_Docs",
                columns: table => new
                {
                    Id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    IdPar_ExportCau = table.Column<int>(type: "integer", nullable: false),
                    NomeFile = table.Column<string>(type: "character varying(255)", maxLength: 255, nullable: false),
                    ContentType = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    Dimensione = table.Column<int>(type: "integer", nullable: false),
                    Contenuto = table.Column<byte[]>(type: "bytea", nullable: false),
                    Testo = table.Column<string>(type: "text", nullable: true),
                    Descrizione = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: true),
                    Ordine = table.Column<int>(type: "integer", nullable: false),
                    ModifiedDate = table.Column<DateTime>(type: "timestamp without time zone", nullable: true),
                    CreationDate = table.Column<DateTime>(type: "timestamp without time zone", nullable: true),
                    ChangeUser = table.Column<string>(type: "character varying(256)", maxLength: 256, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Par_ExportCau_Docs", x => x.Id);
                    table.ForeignKey(
                        name: "FK_Par_ExportCau_Docs_Par_ExportCau_IdPar_ExportCau",
                        column: x => x.IdPar_ExportCau,
                        principalTable: "Par_ExportCau",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "Par_ProfiloFormuleDett",
                columns: table => new
                {
                    Id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    IdPar_ProfiloFormule = table.Column<int>(type: "integer", nullable: false),
                    IdPar_Formule = table.Column<int>(type: "integer", nullable: false),
                    Ordine = table.Column<int>(type: "integer", nullable: false),
                    Dal = table.Column<DateTime>(type: "date", nullable: false),
                    Al = table.Column<DateTime>(type: "date", nullable: false),
                    Sospesa = table.Column<bool>(type: "boolean", nullable: false),
                    Fase = table.Column<int>(type: "integer", nullable: false),
                    ModifiedDate = table.Column<DateTime>(type: "timestamp without time zone", nullable: true),
                    CreationDate = table.Column<DateTime>(type: "timestamp without time zone", nullable: true),
                    ChangeUser = table.Column<string>(type: "character varying(256)", maxLength: 256, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Par_ProfiloFormuleDett", x => x.Id);
                    table.ForeignKey(
                        name: "FK_Par_ProfiloFormuleDett_Par_Formule_IdPar_Formule",
                        column: x => x.IdPar_Formule,
                        principalTable: "Par_Formule",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_Par_ProfiloFormuleDett_Par_ProfiloFormule_IdPar_ProfiloForm~",
                        column: x => x.IdPar_ProfiloFormule,
                        principalTable: "Par_ProfiloFormule",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "Az_SubCommessaAttivita",
                columns: table => new
                {
                    Id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    IdAz_SubCommessa = table.Column<int>(type: "integer", nullable: false),
                    IdPar_Attivita = table.Column<int>(type: "integer", nullable: false),
                    Default = table.Column<bool>(type: "boolean", nullable: false),
                    ModifiedDate = table.Column<DateTime>(type: "timestamp without time zone", nullable: true),
                    CreationDate = table.Column<DateTime>(type: "timestamp without time zone", nullable: true),
                    ChangeUser = table.Column<string>(type: "character varying(256)", maxLength: 256, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Az_SubCommessaAttivita", x => x.Id);
                    table.ForeignKey(
                        name: "FK_Az_SubCommessaAttivita_Az_SubCommessa_IdAz_SubCommessa",
                        column: x => x.IdAz_SubCommessa,
                        principalTable: "Az_SubCommessa",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_Az_SubCommessaAttivita_Par_Attivita_IdPar_Attivita",
                        column: x => x.IdPar_Attivita,
                        principalTable: "Par_Attivita",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "Az_SubCommessaSediReparto",
                columns: table => new
                {
                    Id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    IdAz_SubCommessa = table.Column<int>(type: "integer", nullable: false),
                    IdAz_SediReparto = table.Column<int>(type: "integer", nullable: false),
                    ModifiedDate = table.Column<DateTime>(type: "timestamp without time zone", nullable: true),
                    CreationDate = table.Column<DateTime>(type: "timestamp without time zone", nullable: true),
                    ChangeUser = table.Column<string>(type: "character varying(256)", maxLength: 256, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Az_SubCommessaSediReparto", x => x.Id);
                    table.ForeignKey(
                        name: "FK_Az_SubCommessaSediReparto_Az_SediReparto_IdAz_SediReparto",
                        column: x => x.IdAz_SediReparto,
                        principalTable: "Az_SediReparto",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_Az_SubCommessaSediReparto_Az_SubCommessa_IdAz_SubCommessa",
                        column: x => x.IdAz_SubCommessa,
                        principalTable: "Az_SubCommessa",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "Az_SubCommessaUser",
                columns: table => new
                {
                    Id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    IdAz_SubCommessa = table.Column<int>(type: "integer", nullable: false),
                    IdAspNetUsers = table.Column<string>(type: "text", nullable: false),
                    ModifiedDate = table.Column<DateTime>(type: "timestamp without time zone", nullable: true),
                    CreationDate = table.Column<DateTime>(type: "timestamp without time zone", nullable: true),
                    ChangeUser = table.Column<string>(type: "character varying(256)", maxLength: 256, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Az_SubCommessaUser", x => x.Id);
                    table.ForeignKey(
                        name: "FK_Az_SubCommessaUser_AspNetUsers_IdAspNetUsers",
                        column: x => x.IdAspNetUsers,
                        principalSchema: "public",
                        principalTable: "AspNetUsers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_Az_SubCommessaUser_Az_SubCommessa_IdAz_SubCommessa",
                        column: x => x.IdAz_SubCommessa,
                        principalTable: "Az_SubCommessa",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "Dip_RapportoLavoro",
                columns: table => new
                {
                    Id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    IdDip_Anagrafica = table.Column<int>(type: "integer", nullable: false),
                    DataAss = table.Column<DateTime>(type: "timestamp without time zone", nullable: true),
                    DataLic = table.Column<DateTime>(type: "timestamp without time zone", nullable: true),
                    TipoContratto = table.Column<int>(type: "integer", nullable: false),
                    OreSettimanaliContratto = table.Column<decimal>(type: "numeric(5,2)", nullable: true),
                    Ccnl = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: true),
                    DestinazioneEccedenze = table.Column<int>(type: "integer", nullable: false),
                    IdAz_SubCommessaAttivita = table.Column<int>(type: "integer", nullable: false),
                    ModifiedDate = table.Column<DateTime>(type: "timestamp without time zone", nullable: true),
                    CreationDate = table.Column<DateTime>(type: "timestamp without time zone", nullable: true),
                    ChangeUser = table.Column<string>(type: "character varying(256)", maxLength: 256, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Dip_RapportoLavoro", x => x.Id);
                    table.ForeignKey(
                        name: "FK_Dip_RapportoLavoro_Az_SubCommessaAttivita_IdAz_SubCommessaA~",
                        column: x => x.IdAz_SubCommessaAttivita,
                        principalTable: "Az_SubCommessaAttivita",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_Dip_RapportoLavoro_Dip_Anagrafica_IdDip_Anagrafica",
                        column: x => x.IdDip_Anagrafica,
                        principalTable: "Dip_Anagrafica",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "Par_Orario",
                columns: table => new
                {
                    Id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    IdAz_Anagrafica = table.Column<int>(type: "integer", nullable: false),
                    Codice = table.Column<string>(type: "character varying(10)", maxLength: 10, nullable: false),
                    Descrizione = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    NumeroCoppie = table.Column<int>(type: "integer", nullable: false),
                    IdCausale_HH_Lav_MonteOre = table.Column<int>(type: "integer", nullable: true),
                    TimbratureTipo = table.Column<int>(type: "integer", nullable: false),
                    Hh_Teo_MonteOre = table.Column<TimeOnly>(type: "time without time zone", nullable: false),
                    Az_SubCommessaAttivitaId = table.Column<int>(type: "integer", nullable: true),
                    ModifiedDate = table.Column<DateTime>(type: "timestamp without time zone", nullable: true),
                    CreationDate = table.Column<DateTime>(type: "timestamp without time zone", nullable: true),
                    ChangeUser = table.Column<string>(type: "character varying(256)", maxLength: 256, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Par_Orario", x => x.Id);
                    table.ForeignKey(
                        name: "FK_Par_Orario_Az_Anagrafica_IdAz_Anagrafica",
                        column: x => x.IdAz_Anagrafica,
                        principalTable: "Az_Anagrafica",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_Par_Orario_Az_SubCommessaAttivita_Az_SubCommessaAttivitaId",
                        column: x => x.Az_SubCommessaAttivitaId,
                        principalTable: "Az_SubCommessaAttivita",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_Par_Orario_Par_Causali_IdCausale_HH_Lav_MonteOre",
                        column: x => x.IdCausale_HH_Lav_MonteOre,
                        principalTable: "Par_Causali",
                        principalColumn: "Id");
                });

            migrationBuilder.CreateTable(
                name: "Dip_AccordoSW",
                columns: table => new
                {
                    Id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    IdDip_RapportoLavoro = table.Column<int>(type: "integer", nullable: false),
                    Dal = table.Column<DateTime>(type: "date", nullable: false),
                    Al = table.Column<DateTime>(type: "date", nullable: false),
                    MaxGiorniSettimana = table.Column<int>(type: "integer", nullable: false),
                    GiorniConsentiti = table.Column<string>(type: "character varying(7)", maxLength: 7, nullable: false),
                    Note = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: true),
                    DataRichiestaFirma = table.Column<DateTime>(type: "timestamp without time zone", nullable: true),
                    DataFirma = table.Column<DateTime>(type: "timestamp without time zone", nullable: true),
                    ModifiedDate = table.Column<DateTime>(type: "timestamp without time zone", nullable: true),
                    CreationDate = table.Column<DateTime>(type: "timestamp without time zone", nullable: true),
                    ChangeUser = table.Column<string>(type: "character varying(256)", maxLength: 256, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Dip_AccordoSW", x => x.Id);
                    table.ForeignKey(
                        name: "FK_Dip_AccordoSW_Dip_RapportoLavoro_IdDip_RapportoLavoro",
                        column: x => x.IdDip_RapportoLavoro,
                        principalTable: "Dip_RapportoLavoro",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "Dip_Contatori_Riporto",
                columns: table => new
                {
                    Id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    IdDip_RapportoLavoro = table.Column<int>(type: "integer", nullable: false),
                    IdPar_Giustificativi = table.Column<int>(type: "integer", nullable: false),
                    Anno = table.Column<int>(type: "integer", nullable: false),
                    SaldoRiporto = table.Column<TimeSpan>(type: "interval", nullable: false),
                    IsManuale = table.Column<bool>(type: "boolean", nullable: false),
                    ModifiedDate = table.Column<DateTime>(type: "timestamp without time zone", nullable: true),
                    CreationDate = table.Column<DateTime>(type: "timestamp without time zone", nullable: true),
                    ChangeUser = table.Column<string>(type: "character varying(256)", maxLength: 256, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Dip_Contatori_Riporto", x => x.Id);
                    table.ForeignKey(
                        name: "FK_Dip_Contatori_Riporto_Dip_RapportoLavoro_IdDip_RapportoLavo~",
                        column: x => x.IdDip_RapportoLavoro,
                        principalTable: "Dip_RapportoLavoro",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_Dip_Contatori_Riporto_Par_Giustificativi_IdPar_Giustificati~",
                        column: x => x.IdPar_Giustificativi,
                        principalTable: "Par_Giustificativi",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "Dip_GG_Causali",
                columns: table => new
                {
                    Id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    IdDip_RapportoLavoro = table.Column<int>(type: "integer", nullable: false),
                    Data = table.Column<DateTime>(type: "timestamp without time zone", nullable: false),
                    Valore = table.Column<TimeOnly>(type: "time without time zone", nullable: false),
                    Importo = table.Column<decimal>(type: "numeric(10,2)", nullable: true),
                    IdPar_Causali = table.Column<int>(type: "integer", nullable: false),
                    ModifiedDate = table.Column<DateTime>(type: "timestamp without time zone", nullable: true),
                    CreationDate = table.Column<DateTime>(type: "timestamp without time zone", nullable: true),
                    ChangeUser = table.Column<string>(type: "character varying(256)", maxLength: 256, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Dip_GG_Causali", x => x.Id);
                    table.ForeignKey(
                        name: "FK_Dip_GG_Causali_Dip_RapportoLavoro_IdDip_RapportoLavoro",
                        column: x => x.IdDip_RapportoLavoro,
                        principalTable: "Dip_RapportoLavoro",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_Dip_GG_Causali_Par_Causali_IdPar_Causali",
                        column: x => x.IdPar_Causali,
                        principalTable: "Par_Causali",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "Dip_GG_FormuleLog",
                columns: table => new
                {
                    Id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    IdDip_RapportoLavoro = table.Column<int>(type: "integer", nullable: false),
                    Giorno = table.Column<DateTime>(type: "date", nullable: false),
                    IdPar_Formule = table.Column<int>(type: "integer", nullable: true),
                    Tipo = table.Column<int>(type: "integer", nullable: false),
                    Messaggio = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: true),
                    Data = table.Column<DateTime>(type: "timestamp without time zone", nullable: false),
                    ModifiedDate = table.Column<DateTime>(type: "timestamp without time zone", nullable: true),
                    CreationDate = table.Column<DateTime>(type: "timestamp without time zone", nullable: true),
                    ChangeUser = table.Column<string>(type: "character varying(256)", maxLength: 256, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Dip_GG_FormuleLog", x => x.Id);
                    table.ForeignKey(
                        name: "FK_Dip_GG_FormuleLog_Dip_RapportoLavoro_IdDip_RapportoLavoro",
                        column: x => x.IdDip_RapportoLavoro,
                        principalTable: "Dip_RapportoLavoro",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_Dip_GG_FormuleLog_Par_Formule_IdPar_Formule",
                        column: x => x.IdPar_Formule,
                        principalTable: "Par_Formule",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.SetNull);
                });

            migrationBuilder.CreateTable(
                name: "Dip_GG_Giustificativi",
                columns: table => new
                {
                    Id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    IdDip_RapportoLavoro = table.Column<int>(type: "integer", nullable: false),
                    Data = table.Column<DateTime>(type: "timestamp without time zone", nullable: false),
                    IdJustificationType = table.Column<int>(type: "integer", nullable: false),
                    InputType = table.Column<int>(type: "integer", nullable: false),
                    Hours = table.Column<TimeSpan>(type: "interval", nullable: true),
                    From = table.Column<TimeSpan>(type: "interval", nullable: true),
                    Importo = table.Column<decimal>(type: "numeric(10,2)", nullable: true),
                    IdPar_Giustificativi = table.Column<int>(type: "integer", nullable: false),
                    RichiestaStato = table.Column<int>(type: "integer", nullable: false),
                    IdDip_GG_Richiesta = table.Column<int>(type: "integer", nullable: true),
                    ModifiedDate = table.Column<DateTime>(type: "timestamp without time zone", nullable: true),
                    CreationDate = table.Column<DateTime>(type: "timestamp without time zone", nullable: true),
                    ChangeUser = table.Column<string>(type: "character varying(256)", maxLength: 256, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Dip_GG_Giustificativi", x => x.Id);
                    table.ForeignKey(
                        name: "FK_Dip_GG_Giustificativi_Dip_GG_Richiesta_IdDip_GG_Richiesta",
                        column: x => x.IdDip_GG_Richiesta,
                        principalTable: "Dip_GG_Richiesta",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_Dip_GG_Giustificativi_Dip_RapportoLavoro_IdDip_RapportoLavo~",
                        column: x => x.IdDip_RapportoLavoro,
                        principalTable: "Dip_RapportoLavoro",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_Dip_GG_Giustificativi_Par_Giustificativi_IdPar_Giustificati~",
                        column: x => x.IdPar_Giustificativi,
                        principalTable: "Par_Giustificativi",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "Dip_GG_NotaSpese",
                columns: table => new
                {
                    Id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    IdDip_RapportoLavoro = table.Column<int>(type: "integer", nullable: false),
                    Data = table.Column<DateTime>(type: "timestamp without time zone", nullable: false),
                    RichiestaStato = table.Column<int>(type: "integer", nullable: false),
                    IdDip_GG_Richiesta = table.Column<int>(type: "integer", nullable: true),
                    IdPar_TipoSpesa = table.Column<int>(type: "integer", nullable: false),
                    Importo = table.Column<decimal>(type: "numeric(10,2)", nullable: false),
                    Descrizione = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: true),
                    Km = table.Column<decimal>(type: "numeric(10,2)", nullable: true),
                    IdDip_RapportoAutovetture = table.Column<int>(type: "integer", nullable: true),
                    ModifiedDate = table.Column<DateTime>(type: "timestamp without time zone", nullable: true),
                    CreationDate = table.Column<DateTime>(type: "timestamp without time zone", nullable: true),
                    ChangeUser = table.Column<string>(type: "character varying(256)", maxLength: 256, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Dip_GG_NotaSpese", x => x.Id);
                    table.ForeignKey(
                        name: "FK_Dip_GG_NotaSpese_Dip_GG_Richiesta_IdDip_GG_Richiesta",
                        column: x => x.IdDip_GG_Richiesta,
                        principalTable: "Dip_GG_Richiesta",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_Dip_GG_NotaSpese_Dip_RapportoAutovetture_IdDip_RapportoAuto~",
                        column: x => x.IdDip_RapportoAutovetture,
                        principalTable: "Dip_RapportoAutovetture",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_Dip_GG_NotaSpese_Dip_RapportoLavoro_IdDip_RapportoLavoro",
                        column: x => x.IdDip_RapportoLavoro,
                        principalTable: "Dip_RapportoLavoro",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_Dip_GG_NotaSpese_Par_TipoSpesa_IdPar_TipoSpesa",
                        column: x => x.IdPar_TipoSpesa,
                        principalTable: "Par_TipoSpesa",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "Dip_GG_Result",
                columns: table => new
                {
                    Id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    IdDip_RapportoLavoro = table.Column<int>(type: "integer", nullable: false),
                    Data = table.Column<DateTime>(type: "timestamp without time zone", nullable: false),
                    HH_Teo = table.Column<TimeOnly>(type: "time without time zone", nullable: false),
                    HH_Lav = table.Column<TimeOnly>(type: "time without time zone", nullable: false),
                    Stato = table.Column<long>(type: "bigint", nullable: false),
                    Min_Lavorabili = table.Column<int>(type: "integer", nullable: false),
                    Min_Assenze = table.Column<int>(type: "integer", nullable: false),
                    Min_Ord = table.Column<int>(type: "integer", nullable: false),
                    Min_Ecc = table.Column<int>(type: "integer", nullable: false),
                    Min_EccNott = table.Column<int>(type: "integer", nullable: false),
                    Festivo = table.Column<bool>(type: "boolean", nullable: false),
                    EccProvvisoria = table.Column<bool>(type: "boolean", nullable: false),
                    Min_Suppl = table.Column<int>(type: "integer", nullable: false),
                    Min_SupplEcc = table.Column<int>(type: "integer", nullable: false),
                    Min_Strao = table.Column<int>(type: "integer", nullable: false),
                    Min_StraoNott = table.Column<int>(type: "integer", nullable: false),
                    Min_StraoFest = table.Column<int>(type: "integer", nullable: false),
                    Min_StraoFestNott = table.Column<int>(type: "integer", nullable: false),
                    Min_EccOrd = table.Column<int>(type: "integer", nullable: false),
                    Min_NonRiconosciute = table.Column<int>(type: "integer", nullable: false),
                    BancaOre = table.Column<bool>(type: "boolean", nullable: false),
                    Min_NonAutorizzate = table.Column<int>(type: "integer", nullable: false),
                    Min_DaAutorizzare = table.Column<int>(type: "integer", nullable: false),
                    Min_PausaRilevata = table.Column<int>(type: "integer", nullable: false),
                    Min_PausaDetratta = table.Column<int>(type: "integer", nullable: false),
                    Min_PausaRetribuita = table.Column<int>(type: "integer", nullable: false),
                    ModifiedDate = table.Column<DateTime>(type: "timestamp without time zone", nullable: true),
                    CreationDate = table.Column<DateTime>(type: "timestamp without time zone", nullable: true),
                    ChangeUser = table.Column<string>(type: "character varying(256)", maxLength: 256, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Dip_GG_Result", x => x.Id);
                    table.ForeignKey(
                        name: "FK_Dip_GG_Result_Dip_RapportoLavoro_IdDip_RapportoLavoro",
                        column: x => x.IdDip_RapportoLavoro,
                        principalTable: "Dip_RapportoLavoro",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "Dip_GG_Timbrature",
                columns: table => new
                {
                    Id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    IdDip_RapportoLavoro = table.Column<int>(type: "integer", nullable: false),
                    Timbratura = table.Column<DateTime>(type: "timestamp without time zone", nullable: false),
                    TimbraturaOriginale = table.Column<DateTime>(type: "timestamp without time zone", nullable: false),
                    TimbraturaArrotondata = table.Column<DateTime>(type: "timestamp without time zone", nullable: true),
                    GiornoCompetenza = table.Column<DateTime>(type: "timestamp without time zone", nullable: false),
                    TimbraturaTipo = table.Column<int>(type: "integer", nullable: false),
                    RichiestaStato = table.Column<int>(type: "integer", nullable: false),
                    IdDip_GG_Richiesta = table.Column<int>(type: "integer", nullable: true),
                    IdAz_SubCommessaAttivita = table.Column<int>(type: "integer", nullable: false),
                    ModifiedDate = table.Column<DateTime>(type: "timestamp without time zone", nullable: true),
                    CreationDate = table.Column<DateTime>(type: "timestamp without time zone", nullable: true),
                    ChangeUser = table.Column<string>(type: "character varying(256)", maxLength: 256, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Dip_GG_Timbrature", x => x.Id);
                    table.ForeignKey(
                        name: "FK_Dip_GG_Timbrature_Az_SubCommessaAttivita_IdAz_SubCommessaAt~",
                        column: x => x.IdAz_SubCommessaAttivita,
                        principalTable: "Az_SubCommessaAttivita",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_Dip_GG_Timbrature_Dip_GG_Richiesta_IdDip_GG_Richiesta",
                        column: x => x.IdDip_GG_Richiesta,
                        principalTable: "Dip_GG_Richiesta",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_Dip_GG_Timbrature_Dip_RapportoLavoro_IdDip_RapportoLavoro",
                        column: x => x.IdDip_RapportoLavoro,
                        principalTable: "Dip_RapportoLavoro",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "Dip_Periodo",
                columns: table => new
                {
                    Id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    IdDip_RapportoLavoro = table.Column<int>(type: "integer", nullable: false),
                    Anno = table.Column<int>(type: "integer", nullable: false),
                    Mese = table.Column<int>(type: "integer", nullable: false),
                    Stato = table.Column<int>(type: "integer", nullable: false),
                    Min_Teo = table.Column<int>(type: "integer", nullable: false),
                    Min_Lav = table.Column<int>(type: "integer", nullable: false),
                    Min_Ord = table.Column<int>(type: "integer", nullable: false),
                    Min_Assenze = table.Column<int>(type: "integer", nullable: false),
                    Min_Ecc = table.Column<int>(type: "integer", nullable: false),
                    Min_Compensate = table.Column<int>(type: "integer", nullable: false),
                    Min_Provvisorie = table.Column<int>(type: "integer", nullable: false),
                    Min_Suppl = table.Column<int>(type: "integer", nullable: false),
                    Min_SupplEcc = table.Column<int>(type: "integer", nullable: false),
                    Min_Strao = table.Column<int>(type: "integer", nullable: false),
                    Min_StraoNott = table.Column<int>(type: "integer", nullable: false),
                    Min_StraoFest = table.Column<int>(type: "integer", nullable: false),
                    Min_StraoFestNott = table.Column<int>(type: "integer", nullable: false),
                    Min_EccOrd = table.Column<int>(type: "integer", nullable: false),
                    Min_NonRiconosciute = table.Column<int>(type: "integer", nullable: false),
                    Min_BancaOre = table.Column<int>(type: "integer", nullable: false),
                    Min_NonAutorizzate = table.Column<int>(type: "integer", nullable: false),
                    Min_DaAutorizzare = table.Column<int>(type: "integer", nullable: false),
                    Min_PausaDetratta = table.Column<int>(type: "integer", nullable: false),
                    Min_Riconosciute = table.Column<int>(type: "integer", nullable: true),
                    Note = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: true),
                    DataApprovazione = table.Column<DateTime>(type: "timestamp without time zone", nullable: true),
                    IdAspNetUsers_Approvazione = table.Column<string>(type: "character varying(450)", maxLength: 450, nullable: true),
                    ModifiedDate = table.Column<DateTime>(type: "timestamp without time zone", nullable: true),
                    CreationDate = table.Column<DateTime>(type: "timestamp without time zone", nullable: true),
                    ChangeUser = table.Column<string>(type: "character varying(256)", maxLength: 256, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Dip_Periodo", x => x.Id);
                    table.ForeignKey(
                        name: "FK_Dip_Periodo_Dip_RapportoLavoro_IdDip_RapportoLavoro",
                        column: x => x.IdDip_RapportoLavoro,
                        principalTable: "Dip_RapportoLavoro",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "Dip_ProfiloFormule",
                columns: table => new
                {
                    Id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    IdDip_RapportoLavoro = table.Column<int>(type: "integer", nullable: false),
                    IdPar_ProfiloFormule = table.Column<int>(type: "integer", nullable: false),
                    Dal = table.Column<DateTime>(type: "date", nullable: false),
                    Al = table.Column<DateTime>(type: "date", nullable: false),
                    ModifiedDate = table.Column<DateTime>(type: "timestamp without time zone", nullable: true),
                    CreationDate = table.Column<DateTime>(type: "timestamp without time zone", nullable: true),
                    ChangeUser = table.Column<string>(type: "character varying(256)", maxLength: 256, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Dip_ProfiloFormule", x => x.Id);
                    table.ForeignKey(
                        name: "FK_Dip_ProfiloFormule_Dip_RapportoLavoro_IdDip_RapportoLavoro",
                        column: x => x.IdDip_RapportoLavoro,
                        principalTable: "Dip_RapportoLavoro",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_Dip_ProfiloFormule_Par_ProfiloFormule_IdPar_ProfiloFormule",
                        column: x => x.IdPar_ProfiloFormule,
                        principalTable: "Par_ProfiloFormule",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "Dip_Rapporto_Giustificativi_Maturazione",
                columns: table => new
                {
                    Id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    IdDip_RapportoLavoro = table.Column<int>(type: "integer", nullable: false),
                    IdPar_Giustificativi = table.Column<int>(type: "integer", nullable: false),
                    OreMaturazione = table.Column<TimeSpan>(type: "interval", nullable: false),
                    ModifiedDate = table.Column<DateTime>(type: "timestamp without time zone", nullable: true),
                    CreationDate = table.Column<DateTime>(type: "timestamp without time zone", nullable: true),
                    ChangeUser = table.Column<string>(type: "character varying(256)", maxLength: 256, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Dip_Rapporto_Giustificativi_Maturazione", x => x.Id);
                    table.ForeignKey(
                        name: "FK_Dip_Rapporto_Giustificativi_Maturazione_Dip_RapportoLavoro_~",
                        column: x => x.IdDip_RapportoLavoro,
                        principalTable: "Dip_RapportoLavoro",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_Dip_Rapporto_Giustificativi_Maturazione_Par_Giustificativi_~",
                        column: x => x.IdPar_Giustificativi,
                        principalTable: "Par_Giustificativi",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "Par_OrarioIntervalloHH",
                columns: table => new
                {
                    Id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    IdPar_Orario = table.Column<int>(type: "integer", nullable: false),
                    Dalle = table.Column<TimeOnly>(type: "time without time zone", nullable: true),
                    Dalle_Limite_SX = table.Column<TimeOnly>(type: "time without time zone", nullable: true),
                    Dalle_Limite_DX = table.Column<TimeOnly>(type: "time without time zone", nullable: true),
                    Dalle_Arrotondamento = table.Column<int>(type: "integer", nullable: false),
                    Dalle_Arrotondamento_Verso = table.Column<int>(type: "integer", nullable: false),
                    Dalle_Use_4_Match = table.Column<bool>(type: "boolean", nullable: false),
                    Alle = table.Column<TimeOnly>(type: "time without time zone", nullable: true),
                    Alle_Limite_SX = table.Column<TimeOnly>(type: "time without time zone", nullable: true),
                    Alle_Limite_DX = table.Column<TimeOnly>(type: "time without time zone", nullable: true),
                    Alle_Arrotondamento = table.Column<int>(type: "integer", nullable: false),
                    Alle_Arrotondamento_Verso = table.Column<int>(type: "integer", nullable: false),
                    Alle_Use_4_Match = table.Column<bool>(type: "boolean", nullable: false),
                    NumCoppia = table.Column<int>(type: "integer", nullable: false),
                    IdCausale_HH_Lav = table.Column<int>(type: "integer", nullable: false),
                    Az_SubCommessaAttivitaId = table.Column<int>(type: "integer", nullable: true),
                    ModifiedDate = table.Column<DateTime>(type: "timestamp without time zone", nullable: true),
                    CreationDate = table.Column<DateTime>(type: "timestamp without time zone", nullable: true),
                    ChangeUser = table.Column<string>(type: "character varying(256)", maxLength: 256, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Par_OrarioIntervalloHH", x => x.Id);
                    table.ForeignKey(
                        name: "FK_Par_OrarioIntervalloHH_Az_SubCommessaAttivita_Az_SubCommess~",
                        column: x => x.Az_SubCommessaAttivitaId,
                        principalTable: "Az_SubCommessaAttivita",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_Par_OrarioIntervalloHH_Par_Causali_IdCausale_HH_Lav",
                        column: x => x.IdCausale_HH_Lav,
                        principalTable: "Par_Causali",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_Par_OrarioIntervalloHH_Par_Orario_IdPar_Orario",
                        column: x => x.IdPar_Orario,
                        principalTable: "Par_Orario",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "Par_OrarioPausa",
                columns: table => new
                {
                    Id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    IdPar_Orario = table.Column<int>(type: "integer", nullable: false),
                    NumPausa = table.Column<int>(type: "integer", nullable: false),
                    Tipo = table.Column<int>(type: "integer", nullable: false),
                    Descrizione = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: true),
                    Modalita = table.Column<int>(type: "integer", nullable: false),
                    DurataMin = table.Column<int>(type: "integer", nullable: false),
                    DurataMaxMin = table.Column<int>(type: "integer", nullable: true),
                    SogliaMin = table.Column<int>(type: "integer", nullable: false),
                    FinestraDalle = table.Column<TimeOnly>(type: "time without time zone", nullable: true),
                    FinestraAlle = table.Column<TimeOnly>(type: "time without time zone", nullable: true),
                    RetribuitaMin = table.Column<int>(type: "integer", nullable: false),
                    IdCausale_Pausa = table.Column<int>(type: "integer", nullable: true),
                    ModifiedDate = table.Column<DateTime>(type: "timestamp without time zone", nullable: true),
                    CreationDate = table.Column<DateTime>(type: "timestamp without time zone", nullable: true),
                    ChangeUser = table.Column<string>(type: "character varying(256)", maxLength: 256, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Par_OrarioPausa", x => x.Id);
                    table.ForeignKey(
                        name: "FK_Par_OrarioPausa_Par_Causali_IdCausale_Pausa",
                        column: x => x.IdCausale_Pausa,
                        principalTable: "Par_Causali",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_Par_OrarioPausa_Par_Orario_IdPar_Orario",
                        column: x => x.IdPar_Orario,
                        principalTable: "Par_Orario",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "Par_ProfiloOrario",
                columns: table => new
                {
                    Id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    IdAz_Anagrafica = table.Column<int>(type: "integer", nullable: false),
                    Codice = table.Column<string>(type: "character varying(10)", maxLength: 10, nullable: false),
                    Descrizione = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    NumGiorniCiclo = table.Column<int>(type: "integer", nullable: false),
                    TipoProfilo = table.Column<int>(type: "integer", nullable: false),
                    EccedenzeAttive = table.Column<bool>(type: "boolean", nullable: false),
                    TipoConteggio = table.Column<int>(type: "integer", nullable: false),
                    StraoSogliaHHFullTime = table.Column<TimeOnly>(type: "time without time zone", nullable: true),
                    SogliaSettimanaleFT = table.Column<decimal>(type: "numeric(5,2)", nullable: false),
                    SupplLimitePerc = table.Column<decimal>(type: "numeric(5,2)", nullable: false),
                    EccArrotondamento = table.Column<int>(type: "integer", nullable: false),
                    EccFranchigiaMin = table.Column<int>(type: "integer", nullable: false),
                    AssenzeContanoSoglia = table.Column<bool>(type: "boolean", nullable: false),
                    StraoSoloAutorizzato = table.Column<bool>(type: "boolean", nullable: false),
                    DomenicaFestiva = table.Column<bool>(type: "boolean", nullable: false),
                    NotturnoDalle = table.Column<TimeOnly>(type: "time without time zone", nullable: false),
                    NotturnoAlle = table.Column<TimeOnly>(type: "time without time zone", nullable: false),
                    IdPar_Orario_Festivo = table.Column<int>(type: "integer", nullable: false),
                    IdCausale_Lavoro_Strao = table.Column<int>(type: "integer", nullable: false),
                    IdCausale_Lavoro_StraoNott = table.Column<int>(type: "integer", nullable: true),
                    IdCausale_Lavoro_StraoFest = table.Column<int>(type: "integer", nullable: true),
                    IdCausale_Lavoro_StraoFestNott = table.Column<int>(type: "integer", nullable: true),
                    IdCausale_Lavoro_Suppl = table.Column<int>(type: "integer", nullable: false),
                    IdCausale_Lavoro_SupplEcc = table.Column<int>(type: "integer", nullable: true),
                    IdCausale_Lavoro_EccOrd = table.Column<int>(type: "integer", nullable: true),
                    IdCausale_BancaOre = table.Column<int>(type: "integer", nullable: true),
                    IdGiustificativo_Assenza_Ingiust = table.Column<int>(type: "integer", nullable: false),
                    ModifiedDate = table.Column<DateTime>(type: "timestamp without time zone", nullable: true),
                    CreationDate = table.Column<DateTime>(type: "timestamp without time zone", nullable: true),
                    ChangeUser = table.Column<string>(type: "character varying(256)", maxLength: 256, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Par_ProfiloOrario", x => x.Id);
                    table.ForeignKey(
                        name: "FK_Par_ProfiloOrario_Az_Anagrafica_IdAz_Anagrafica",
                        column: x => x.IdAz_Anagrafica,
                        principalTable: "Az_Anagrafica",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_Par_ProfiloOrario_Par_Causali_IdCausale_BancaOre",
                        column: x => x.IdCausale_BancaOre,
                        principalTable: "Par_Causali",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_Par_ProfiloOrario_Par_Causali_IdCausale_Lavoro_EccOrd",
                        column: x => x.IdCausale_Lavoro_EccOrd,
                        principalTable: "Par_Causali",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_Par_ProfiloOrario_Par_Causali_IdCausale_Lavoro_Strao",
                        column: x => x.IdCausale_Lavoro_Strao,
                        principalTable: "Par_Causali",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_Par_ProfiloOrario_Par_Causali_IdCausale_Lavoro_StraoFest",
                        column: x => x.IdCausale_Lavoro_StraoFest,
                        principalTable: "Par_Causali",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_Par_ProfiloOrario_Par_Causali_IdCausale_Lavoro_StraoFestNott",
                        column: x => x.IdCausale_Lavoro_StraoFestNott,
                        principalTable: "Par_Causali",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_Par_ProfiloOrario_Par_Causali_IdCausale_Lavoro_StraoNott",
                        column: x => x.IdCausale_Lavoro_StraoNott,
                        principalTable: "Par_Causali",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_Par_ProfiloOrario_Par_Causali_IdCausale_Lavoro_Suppl",
                        column: x => x.IdCausale_Lavoro_Suppl,
                        principalTable: "Par_Causali",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_Par_ProfiloOrario_Par_Causali_IdCausale_Lavoro_SupplEcc",
                        column: x => x.IdCausale_Lavoro_SupplEcc,
                        principalTable: "Par_Causali",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_Par_ProfiloOrario_Par_Giustificativi_IdGiustificativo_Assen~",
                        column: x => x.IdGiustificativo_Assenza_Ingiust,
                        principalTable: "Par_Giustificativi",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_Par_ProfiloOrario_Par_Orario_IdPar_Orario_Festivo",
                        column: x => x.IdPar_Orario_Festivo,
                        principalTable: "Par_Orario",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "Par_Turno",
                columns: table => new
                {
                    Id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    IdAz_Anagrafica = table.Column<int>(type: "integer", nullable: false),
                    Codice = table.Column<string>(type: "character varying(10)", maxLength: 10, nullable: false),
                    Descrizione = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    IdPar_Orario = table.Column<int>(type: "integer", nullable: true),
                    Colore = table.Column<string>(type: "character varying(7)", maxLength: 7, nullable: true),
                    ModifiedDate = table.Column<DateTime>(type: "timestamp without time zone", nullable: true),
                    CreationDate = table.Column<DateTime>(type: "timestamp without time zone", nullable: true),
                    ChangeUser = table.Column<string>(type: "character varying(256)", maxLength: 256, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Par_Turno", x => x.Id);
                    table.ForeignKey(
                        name: "FK_Par_Turno_Az_Anagrafica_IdAz_Anagrafica",
                        column: x => x.IdAz_Anagrafica,
                        principalTable: "Az_Anagrafica",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_Par_Turno_Par_Orario_IdPar_Orario",
                        column: x => x.IdPar_Orario,
                        principalTable: "Par_Orario",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "Dip_GG_NotaSpesa_Allegato",
                columns: table => new
                {
                    Id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    IdDip_GG_NotaSpesa = table.Column<int>(type: "integer", nullable: false),
                    NomeFile = table.Column<string>(type: "character varying(255)", maxLength: 255, nullable: false),
                    ContentType = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    Dimensione = table.Column<int>(type: "integer", nullable: false),
                    Contenuto = table.Column<byte[]>(type: "bytea", nullable: false),
                    ModifiedDate = table.Column<DateTime>(type: "timestamp without time zone", nullable: true),
                    CreationDate = table.Column<DateTime>(type: "timestamp without time zone", nullable: true),
                    ChangeUser = table.Column<string>(type: "character varying(256)", maxLength: 256, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Dip_GG_NotaSpesa_Allegato", x => x.Id);
                    table.ForeignKey(
                        name: "FK_Dip_GG_NotaSpesa_Allegato_Dip_GG_NotaSpese_IdDip_GG_NotaSpe~",
                        column: x => x.IdDip_GG_NotaSpesa,
                        principalTable: "Dip_GG_NotaSpese",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "Dip_GG_TimbraturaInfo",
                columns: table => new
                {
                    Id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    IdDip_GG_Timbratura = table.Column<int>(type: "integer", nullable: false),
                    IdDip_RapportoLavoro = table.Column<int>(type: "integer", nullable: false),
                    IdAz_Sedi = table.Column<int>(type: "integer", nullable: true),
                    IdAz_SediReparto = table.Column<int>(type: "integer", nullable: true),
                    Origine = table.Column<int>(type: "integer", nullable: false),
                    Differita = table.Column<bool>(type: "boolean", nullable: false),
                    DataDispositivo = table.Column<DateTime>(type: "timestamp without time zone", nullable: true),
                    DataRicezione = table.Column<DateTime>(type: "timestamp without time zone", nullable: false),
                    Latitudine = table.Column<double>(type: "double precision", nullable: true),
                    Longitudine = table.Column<double>(type: "double precision", nullable: true),
                    PrecisioneMetri = table.Column<double>(type: "double precision", nullable: true),
                    DistanzaMetri = table.Column<double>(type: "double precision", nullable: true),
                    EsitoGeofence = table.Column<int>(type: "integer", nullable: false),
                    QrSlot = table.Column<long>(type: "bigint", nullable: true),
                    IdAspNetUsers_Operatore = table.Column<string>(type: "character varying(450)", maxLength: 450, nullable: true),
                    IdDispositivo = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: true),
                    Anomalia = table.Column<int>(type: "integer", nullable: false),
                    ModifiedDate = table.Column<DateTime>(type: "timestamp without time zone", nullable: true),
                    CreationDate = table.Column<DateTime>(type: "timestamp without time zone", nullable: true),
                    ChangeUser = table.Column<string>(type: "character varying(256)", maxLength: 256, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Dip_GG_TimbraturaInfo", x => x.Id);
                    table.ForeignKey(
                        name: "FK_Dip_GG_TimbraturaInfo_Az_SediReparto_IdAz_SediReparto",
                        column: x => x.IdAz_SediReparto,
                        principalTable: "Az_SediReparto",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_Dip_GG_TimbraturaInfo_Az_Sedi_IdAz_Sedi",
                        column: x => x.IdAz_Sedi,
                        principalTable: "Az_Sedi",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.SetNull);
                    table.ForeignKey(
                        name: "FK_Dip_GG_TimbraturaInfo_Dip_GG_Timbrature_IdDip_GG_Timbratura",
                        column: x => x.IdDip_GG_Timbratura,
                        principalTable: "Dip_GG_Timbrature",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "Dip_ProfiloOrario",
                columns: table => new
                {
                    Id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    IdDip_RapportoLavoro = table.Column<int>(type: "integer", nullable: false),
                    Dal = table.Column<DateTime>(type: "date", nullable: false),
                    Al = table.Column<DateTime>(type: "date", nullable: false),
                    IdPar_ProfiloOrario = table.Column<int>(type: "integer", nullable: true),
                    NumGiornoPartenzaCiclo = table.Column<int>(type: "integer", nullable: false),
                    ModifiedDate = table.Column<DateTime>(type: "timestamp without time zone", nullable: true),
                    CreationDate = table.Column<DateTime>(type: "timestamp without time zone", nullable: true),
                    ChangeUser = table.Column<string>(type: "character varying(256)", maxLength: 256, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Dip_ProfiloOrario", x => x.Id);
                    table.ForeignKey(
                        name: "FK_Dip_ProfiloOrario_Dip_RapportoLavoro_IdDip_RapportoLavoro",
                        column: x => x.IdDip_RapportoLavoro,
                        principalTable: "Dip_RapportoLavoro",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_Dip_ProfiloOrario_Par_ProfiloOrario_IdPar_ProfiloOrario",
                        column: x => x.IdPar_ProfiloOrario,
                        principalTable: "Par_ProfiloOrario",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "Par_ProfiloOrarioGG",
                columns: table => new
                {
                    Id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    IdPar_ProfiloOrario = table.Column<int>(type: "integer", nullable: false),
                    NumGiorno = table.Column<int>(type: "integer", nullable: false),
                    ZOrder = table.Column<int>(type: "integer", nullable: false),
                    IdPar_Orario = table.Column<int>(type: "integer", nullable: false),
                    ModifiedDate = table.Column<DateTime>(type: "timestamp without time zone", nullable: true),
                    CreationDate = table.Column<DateTime>(type: "timestamp without time zone", nullable: true),
                    ChangeUser = table.Column<string>(type: "character varying(256)", maxLength: 256, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Par_ProfiloOrarioGG", x => x.Id);
                    table.ForeignKey(
                        name: "FK_Par_ProfiloOrarioGG_Par_Orario_IdPar_Orario",
                        column: x => x.IdPar_Orario,
                        principalTable: "Par_Orario",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_Par_ProfiloOrarioGG_Par_ProfiloOrario_IdPar_ProfiloOrario",
                        column: x => x.IdPar_ProfiloOrario,
                        principalTable: "Par_ProfiloOrario",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "Az_SediRepartoTurno",
                columns: table => new
                {
                    Id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    IdAz_SediReparto = table.Column<int>(type: "integer", nullable: false),
                    IdPar_Turno = table.Column<int>(type: "integer", nullable: false),
                    MinPersone = table.Column<int>(type: "integer", nullable: false),
                    GiorniSettimana = table.Column<string>(type: "character varying(7)", maxLength: 7, nullable: false),
                    ModifiedDate = table.Column<DateTime>(type: "timestamp without time zone", nullable: true),
                    CreationDate = table.Column<DateTime>(type: "timestamp without time zone", nullable: true),
                    ChangeUser = table.Column<string>(type: "character varying(256)", maxLength: 256, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Az_SediRepartoTurno", x => x.Id);
                    table.ForeignKey(
                        name: "FK_Az_SediRepartoTurno_Az_SediReparto_IdAz_SediReparto",
                        column: x => x.IdAz_SediReparto,
                        principalTable: "Az_SediReparto",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_Az_SediRepartoTurno_Par_Turno_IdPar_Turno",
                        column: x => x.IdPar_Turno,
                        principalTable: "Par_Turno",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "Dip_Turno",
                columns: table => new
                {
                    Id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    IdDip_RapportoLavoro = table.Column<int>(type: "integer", nullable: false),
                    Data = table.Column<DateTime>(type: "date", nullable: false),
                    IdPar_Turno = table.Column<int>(type: "integer", nullable: false),
                    IdAz_SediReparto = table.Column<int>(type: "integer", nullable: true),
                    Note = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: true),
                    ModifiedDate = table.Column<DateTime>(type: "timestamp without time zone", nullable: true),
                    CreationDate = table.Column<DateTime>(type: "timestamp without time zone", nullable: true),
                    ChangeUser = table.Column<string>(type: "character varying(256)", maxLength: 256, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Dip_Turno", x => x.Id);
                    table.ForeignKey(
                        name: "FK_Dip_Turno_Az_SediReparto_IdAz_SediReparto",
                        column: x => x.IdAz_SediReparto,
                        principalTable: "Az_SediReparto",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.SetNull);
                    table.ForeignKey(
                        name: "FK_Dip_Turno_Dip_RapportoLavoro_IdDip_RapportoLavoro",
                        column: x => x.IdDip_RapportoLavoro,
                        principalTable: "Dip_RapportoLavoro",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_Dip_Turno_Par_Turno_IdPar_Turno",
                        column: x => x.IdPar_Turno,
                        principalTable: "Par_Turno",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "Par_OrarioPar_ProfiloOrarioGG",
                columns: table => new
                {
                    Par_OrarioId = table.Column<int>(type: "integer", nullable: false),
                    Par_ProfiloOrarioGGId = table.Column<int>(type: "integer", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Par_OrarioPar_ProfiloOrarioGG", x => new { x.Par_OrarioId, x.Par_ProfiloOrarioGGId });
                    table.ForeignKey(
                        name: "FK_Par_OrarioPar_ProfiloOrarioGG_Par_Orario_Par_OrarioId",
                        column: x => x.Par_OrarioId,
                        principalTable: "Par_Orario",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_Par_OrarioPar_ProfiloOrarioGG_Par_ProfiloOrarioGG_Par_Profi~",
                        column: x => x.Par_ProfiloOrarioGGId,
                        principalTable: "Par_ProfiloOrarioGG",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "Dip_TurnoScambio",
                columns: table => new
                {
                    Id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    IdDip_Turno = table.Column<int>(type: "integer", nullable: false),
                    IdDip_Turno_Collega = table.Column<int>(type: "integer", nullable: true),
                    IdDip_RapportoLavoro = table.Column<int>(type: "integer", nullable: false),
                    IdDip_RapportoLavoro_Collega = table.Column<int>(type: "integer", nullable: false),
                    Stato = table.Column<int>(type: "integer", nullable: false),
                    IdDip_GG_Richiesta = table.Column<int>(type: "integer", nullable: true),
                    Note = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: true),
                    DataRisposta = table.Column<DateTime>(type: "timestamp without time zone", nullable: true),
                    ModifiedDate = table.Column<DateTime>(type: "timestamp without time zone", nullable: true),
                    CreationDate = table.Column<DateTime>(type: "timestamp without time zone", nullable: true),
                    ChangeUser = table.Column<string>(type: "character varying(256)", maxLength: 256, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Dip_TurnoScambio", x => x.Id);
                    table.ForeignKey(
                        name: "FK_Dip_TurnoScambio_Dip_GG_Richiesta_IdDip_GG_Richiesta",
                        column: x => x.IdDip_GG_Richiesta,
                        principalTable: "Dip_GG_Richiesta",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.SetNull);
                    table.ForeignKey(
                        name: "FK_Dip_TurnoScambio_Dip_RapportoLavoro_IdDip_RapportoLavoro",
                        column: x => x.IdDip_RapportoLavoro,
                        principalTable: "Dip_RapportoLavoro",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_Dip_TurnoScambio_Dip_RapportoLavoro_IdDip_RapportoLavoro_Co~",
                        column: x => x.IdDip_RapportoLavoro_Collega,
                        principalTable: "Dip_RapportoLavoro",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_Dip_TurnoScambio_Dip_Turno_IdDip_Turno",
                        column: x => x.IdDip_Turno,
                        principalTable: "Dip_Turno",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_Dip_TurnoScambio_Dip_Turno_IdDip_Turno_Collega",
                        column: x => x.IdDip_Turno_Collega,
                        principalTable: "Dip_Turno",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_Az_Cfg_IdAz_Anagrafica",
                table: "Az_Cfg",
                column: "IdAz_Anagrafica",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_Az_Cfg_IdAz_ClienteDefault",
                table: "Az_Cfg",
                column: "IdAz_ClienteDefault");

            migrationBuilder.CreateIndex(
                name: "IX_Az_Commessa_IdAz_Anagrafica",
                table: "Az_Commessa",
                column: "IdAz_Anagrafica");

            migrationBuilder.CreateIndex(
                name: "IX_Az_Commessa_IdAz_Cliente",
                table: "Az_Commessa",
                column: "IdAz_Cliente");

            migrationBuilder.CreateIndex(
                name: "IX_Az_SediAttivita_IdAz_Sedi",
                table: "Az_SediAttivita",
                column: "IdAz_Sedi");

            migrationBuilder.CreateIndex(
                name: "IX_Az_SediAttivita_IdPar_Attivita",
                table: "Az_SediAttivita",
                column: "IdPar_Attivita");

            migrationBuilder.CreateIndex(
                name: "IX_Az_SediRepartoAttivita_IdAz_SediReparto_IdPar_Attivita",
                table: "Az_SediRepartoAttivita",
                columns: new[] { "IdAz_SediReparto", "IdPar_Attivita" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_Az_SediRepartoAttivita_IdPar_Attivita",
                table: "Az_SediRepartoAttivita",
                column: "IdPar_Attivita");

            migrationBuilder.CreateIndex(
                name: "IX_Az_SediRepartoTurno_IdAz_SediReparto_IdPar_Turno",
                table: "Az_SediRepartoTurno",
                columns: new[] { "IdAz_SediReparto", "IdPar_Turno" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_Az_SediRepartoTurno_IdPar_Turno",
                table: "Az_SediRepartoTurno",
                column: "IdPar_Turno");

            migrationBuilder.CreateIndex(
                name: "IX_Az_SediRepartoUser_IdAspNetUsers",
                table: "Az_SediRepartoUser",
                column: "IdAspNetUsers");

            migrationBuilder.CreateIndex(
                name: "IX_Az_SediRepartoUser_IdAz_SediReparto_IdAspNetUsers",
                table: "Az_SediRepartoUser",
                columns: new[] { "IdAz_SediReparto", "IdAspNetUsers" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_Az_SediTimbratura_IdAz_Sedi",
                table: "Az_SediTimbratura",
                column: "IdAz_Sedi",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_Az_SubCommessa_IdAz_Commessa",
                table: "Az_SubCommessa",
                column: "IdAz_Commessa");

            migrationBuilder.CreateIndex(
                name: "IX_Az_SubCommessaAttivita_IdAz_SubCommessa",
                table: "Az_SubCommessaAttivita",
                column: "IdAz_SubCommessa");

            migrationBuilder.CreateIndex(
                name: "IX_Az_SubCommessaAttivita_IdPar_Attivita",
                table: "Az_SubCommessaAttivita",
                column: "IdPar_Attivita");

            migrationBuilder.CreateIndex(
                name: "IX_Az_SubCommessaSediReparto_IdAz_SediReparto",
                table: "Az_SubCommessaSediReparto",
                column: "IdAz_SediReparto");

            migrationBuilder.CreateIndex(
                name: "IX_Az_SubCommessaSediReparto_IdAz_SubCommessa_IdAz_SediReparto",
                table: "Az_SubCommessaSediReparto",
                columns: new[] { "IdAz_SubCommessa", "IdAz_SediReparto" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_Az_SubCommessaUser_IdAspNetUsers",
                table: "Az_SubCommessaUser",
                column: "IdAspNetUsers");

            migrationBuilder.CreateIndex(
                name: "IX_Az_SubCommessaUser_IdAz_SubCommessa_IdAspNetUsers",
                table: "Az_SubCommessaUser",
                columns: new[] { "IdAz_SubCommessa", "IdAspNetUsers" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_Dip_AccordoSW_IdDip_RapportoLavoro_Dal",
                table: "Dip_AccordoSW",
                columns: new[] { "IdDip_RapportoLavoro", "Dal" });

            migrationBuilder.CreateIndex(
                name: "IX_Dip_Contatori_Riporto_IdDip_RapportoLavoro_IdPar_Giustifica~",
                table: "Dip_Contatori_Riporto",
                columns: new[] { "IdDip_RapportoLavoro", "IdPar_Giustificativi", "Anno" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_Dip_Contatori_Riporto_IdPar_Giustificativi",
                table: "Dip_Contatori_Riporto",
                column: "IdPar_Giustificativi");

            migrationBuilder.CreateIndex(
                name: "IX_Dip_GG_Causali_IdDip_RapportoLavoro",
                table: "Dip_GG_Causali",
                column: "IdDip_RapportoLavoro");

            migrationBuilder.CreateIndex(
                name: "IX_Dip_GG_Causali_IdPar_Causali",
                table: "Dip_GG_Causali",
                column: "IdPar_Causali");

            migrationBuilder.CreateIndex(
                name: "IX_Dip_GG_FormuleLog_IdDip_RapportoLavoro_Giorno",
                table: "Dip_GG_FormuleLog",
                columns: new[] { "IdDip_RapportoLavoro", "Giorno" });

            migrationBuilder.CreateIndex(
                name: "IX_Dip_GG_FormuleLog_IdPar_Formule",
                table: "Dip_GG_FormuleLog",
                column: "IdPar_Formule");

            migrationBuilder.CreateIndex(
                name: "IX_Dip_GG_Giustificativi_IdDip_GG_Richiesta",
                table: "Dip_GG_Giustificativi",
                column: "IdDip_GG_Richiesta");

            migrationBuilder.CreateIndex(
                name: "IX_Dip_GG_Giustificativi_IdDip_RapportoLavoro",
                table: "Dip_GG_Giustificativi",
                column: "IdDip_RapportoLavoro");

            migrationBuilder.CreateIndex(
                name: "IX_Dip_GG_Giustificativi_IdPar_Giustificativi",
                table: "Dip_GG_Giustificativi",
                column: "IdPar_Giustificativi");

            migrationBuilder.CreateIndex(
                name: "IX_Dip_GG_NotaSpesa_Allegato_IdDip_GG_NotaSpesa",
                table: "Dip_GG_NotaSpesa_Allegato",
                column: "IdDip_GG_NotaSpesa");

            migrationBuilder.CreateIndex(
                name: "IX_Dip_GG_NotaSpese_IdDip_GG_Richiesta",
                table: "Dip_GG_NotaSpese",
                column: "IdDip_GG_Richiesta");

            migrationBuilder.CreateIndex(
                name: "IX_Dip_GG_NotaSpese_IdDip_RapportoAutovetture",
                table: "Dip_GG_NotaSpese",
                column: "IdDip_RapportoAutovetture");

            migrationBuilder.CreateIndex(
                name: "IX_Dip_GG_NotaSpese_IdDip_RapportoLavoro",
                table: "Dip_GG_NotaSpese",
                column: "IdDip_RapportoLavoro");

            migrationBuilder.CreateIndex(
                name: "IX_Dip_GG_NotaSpese_IdPar_TipoSpesa",
                table: "Dip_GG_NotaSpese",
                column: "IdPar_TipoSpesa");

            migrationBuilder.CreateIndex(
                name: "IX_Dip_GG_Result_IdDip_RapportoLavoro",
                table: "Dip_GG_Result",
                column: "IdDip_RapportoLavoro");

            migrationBuilder.CreateIndex(
                name: "IX_Dip_GG_RichiestaOffline_IdDispositivo",
                table: "Dip_GG_RichiestaOffline",
                column: "IdDispositivo",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_Dip_GG_TimbraturaInfo_IdAz_Sedi_QrSlot_IdDip_RapportoLavoro",
                table: "Dip_GG_TimbraturaInfo",
                columns: new[] { "IdAz_Sedi", "QrSlot", "IdDip_RapportoLavoro" },
                unique: true,
                filter: "\"QrSlot\" IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "IX_Dip_GG_TimbraturaInfo_IdAz_SediReparto",
                table: "Dip_GG_TimbraturaInfo",
                column: "IdAz_SediReparto");

            migrationBuilder.CreateIndex(
                name: "IX_Dip_GG_TimbraturaInfo_IdDip_GG_Timbratura",
                table: "Dip_GG_TimbraturaInfo",
                column: "IdDip_GG_Timbratura",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_Dip_GG_TimbraturaInfo_IdDip_RapportoLavoro_IdDispositivo",
                table: "Dip_GG_TimbraturaInfo",
                columns: new[] { "IdDip_RapportoLavoro", "IdDispositivo" },
                unique: true,
                filter: "\"IdDispositivo\" IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "IX_Dip_GG_Timbrature_IdAz_SubCommessaAttivita",
                table: "Dip_GG_Timbrature",
                column: "IdAz_SubCommessaAttivita");

            migrationBuilder.CreateIndex(
                name: "IX_Dip_GG_Timbrature_IdDip_GG_Richiesta",
                table: "Dip_GG_Timbrature",
                column: "IdDip_GG_Richiesta");

            migrationBuilder.CreateIndex(
                name: "IX_Dip_GG_Timbrature_IdDip_RapportoLavoro",
                table: "Dip_GG_Timbrature",
                column: "IdDip_RapportoLavoro");

            migrationBuilder.CreateIndex(
                name: "IX_Dip_Periodo_IdDip_RapportoLavoro_Anno_Mese",
                table: "Dip_Periodo",
                columns: new[] { "IdDip_RapportoLavoro", "Anno", "Mese" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_Dip_ProfiloFormule_IdDip_RapportoLavoro",
                table: "Dip_ProfiloFormule",
                column: "IdDip_RapportoLavoro");

            migrationBuilder.CreateIndex(
                name: "IX_Dip_ProfiloFormule_IdPar_ProfiloFormule",
                table: "Dip_ProfiloFormule",
                column: "IdPar_ProfiloFormule");

            migrationBuilder.CreateIndex(
                name: "IX_Dip_ProfiloOrario_IdDip_RapportoLavoro",
                table: "Dip_ProfiloOrario",
                column: "IdDip_RapportoLavoro");

            migrationBuilder.CreateIndex(
                name: "IX_Dip_ProfiloOrario_IdPar_ProfiloOrario",
                table: "Dip_ProfiloOrario",
                column: "IdPar_ProfiloOrario");

            migrationBuilder.CreateIndex(
                name: "IX_Dip_Rapporto_Giustificativi_Maturazione_IdDip_RapportoLavor~",
                table: "Dip_Rapporto_Giustificativi_Maturazione",
                columns: new[] { "IdDip_RapportoLavoro", "IdPar_Giustificativi" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_Dip_Rapporto_Giustificativi_Maturazione_IdPar_Giustificativi",
                table: "Dip_Rapporto_Giustificativi_Maturazione",
                column: "IdPar_Giustificativi");

            migrationBuilder.CreateIndex(
                name: "IX_Dip_RapportoLavoro_IdAz_SubCommessaAttivita",
                table: "Dip_RapportoLavoro",
                column: "IdAz_SubCommessaAttivita");

            migrationBuilder.CreateIndex(
                name: "IX_Dip_RapportoLavoro_IdDip_Anagrafica",
                table: "Dip_RapportoLavoro",
                column: "IdDip_Anagrafica");

            migrationBuilder.CreateIndex(
                name: "IX_Dip_TimbraturaPin_IdAz_Anagrafica_Badge",
                table: "Dip_TimbraturaPin",
                columns: new[] { "IdAz_Anagrafica", "Badge" },
                unique: true,
                filter: "\"Badge\" IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "IX_Dip_TimbraturaPin_IdAz_Anagrafica_PinHash",
                table: "Dip_TimbraturaPin",
                columns: new[] { "IdAz_Anagrafica", "PinHash" },
                unique: true,
                filter: "\"PinHash\" IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "IX_Dip_TimbraturaPin_IdDip_Anagrafica",
                table: "Dip_TimbraturaPin",
                column: "IdDip_Anagrafica",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_Dip_Turno_IdAz_SediReparto_Data",
                table: "Dip_Turno",
                columns: new[] { "IdAz_SediReparto", "Data" });

            migrationBuilder.CreateIndex(
                name: "IX_Dip_Turno_IdDip_RapportoLavoro_Data_IdPar_Turno",
                table: "Dip_Turno",
                columns: new[] { "IdDip_RapportoLavoro", "Data", "IdPar_Turno" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_Dip_Turno_IdPar_Turno",
                table: "Dip_Turno",
                column: "IdPar_Turno");

            migrationBuilder.CreateIndex(
                name: "IX_Dip_TurnoScambio_IdDip_GG_Richiesta",
                table: "Dip_TurnoScambio",
                column: "IdDip_GG_Richiesta");

            migrationBuilder.CreateIndex(
                name: "IX_Dip_TurnoScambio_IdDip_RapportoLavoro",
                table: "Dip_TurnoScambio",
                column: "IdDip_RapportoLavoro");

            migrationBuilder.CreateIndex(
                name: "IX_Dip_TurnoScambio_IdDip_RapportoLavoro_Collega",
                table: "Dip_TurnoScambio",
                column: "IdDip_RapportoLavoro_Collega");

            migrationBuilder.CreateIndex(
                name: "IX_Dip_TurnoScambio_IdDip_Turno",
                table: "Dip_TurnoScambio",
                column: "IdDip_Turno");

            migrationBuilder.CreateIndex(
                name: "IX_Dip_TurnoScambio_IdDip_Turno_Collega",
                table: "Dip_TurnoScambio",
                column: "IdDip_Turno_Collega");

            migrationBuilder.CreateIndex(
                name: "IX_Par_Arrotondamenti_IdAz_Anagrafica",
                table: "Par_Arrotondamenti",
                column: "IdAz_Anagrafica");

            migrationBuilder.CreateIndex(
                name: "IX_Par_Attivita_IdAz_Anagrafica",
                table: "Par_Attivita",
                column: "IdAz_Anagrafica");

            migrationBuilder.CreateIndex(
                name: "IX_Par_AttivitaCompetenza_IdPar_Attivita",
                table: "Par_AttivitaCompetenza",
                column: "IdPar_Attivita");

            migrationBuilder.CreateIndex(
                name: "IX_Par_AttivitaCompetenza_IdPar_Competenza",
                table: "Par_AttivitaCompetenza",
                column: "IdPar_Competenza");

            migrationBuilder.CreateIndex(
                name: "IX_Par_Causali_IdAz_Anagrafica",
                table: "Par_Causali",
                column: "IdAz_Anagrafica");

            migrationBuilder.CreateIndex(
                name: "IX_Par_ExportCau_IdAz_Anagrafica",
                table: "Par_ExportCau",
                column: "IdAz_Anagrafica");

            migrationBuilder.CreateIndex(
                name: "IX_Par_ExportCau_Causali_IdCausale",
                table: "Par_ExportCau_Causali",
                column: "IdCausale");

            migrationBuilder.CreateIndex(
                name: "IX_Par_ExportCau_Causali_IdPar_ExportCau",
                table: "Par_ExportCau_Causali",
                column: "IdPar_ExportCau");

            migrationBuilder.CreateIndex(
                name: "IX_Par_ExportCau_Docs_IdPar_ExportCau",
                table: "Par_ExportCau_Docs",
                column: "IdPar_ExportCau");

            migrationBuilder.CreateIndex(
                name: "IX_Par_Festivita_IdAz_Anagrafica",
                table: "Par_Festivita",
                column: "IdAz_Anagrafica");

            migrationBuilder.CreateIndex(
                name: "IX_Par_Formule_IdAz_Anagrafica_Codice",
                table: "Par_Formule",
                columns: new[] { "IdAz_Anagrafica", "Codice" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_Par_Giustificativi_IdAz_Anagrafica",
                table: "Par_Giustificativi",
                column: "IdAz_Anagrafica");

            migrationBuilder.CreateIndex(
                name: "IX_Par_Giustificativi_IdCausale",
                table: "Par_Giustificativi",
                column: "IdCausale");

            migrationBuilder.CreateIndex(
                name: "IX_Par_Orario_Az_SubCommessaAttivitaId",
                table: "Par_Orario",
                column: "Az_SubCommessaAttivitaId");

            migrationBuilder.CreateIndex(
                name: "IX_Par_Orario_IdAz_Anagrafica",
                table: "Par_Orario",
                column: "IdAz_Anagrafica");

            migrationBuilder.CreateIndex(
                name: "IX_Par_Orario_IdCausale_HH_Lav_MonteOre",
                table: "Par_Orario",
                column: "IdCausale_HH_Lav_MonteOre");

            migrationBuilder.CreateIndex(
                name: "IX_Par_OrarioIntervalloHH_Az_SubCommessaAttivitaId",
                table: "Par_OrarioIntervalloHH",
                column: "Az_SubCommessaAttivitaId");

            migrationBuilder.CreateIndex(
                name: "IX_Par_OrarioIntervalloHH_IdCausale_HH_Lav",
                table: "Par_OrarioIntervalloHH",
                column: "IdCausale_HH_Lav");

            migrationBuilder.CreateIndex(
                name: "IX_Par_OrarioIntervalloHH_IdPar_Orario",
                table: "Par_OrarioIntervalloHH",
                column: "IdPar_Orario");

            migrationBuilder.CreateIndex(
                name: "IX_Par_OrarioPar_ProfiloOrarioGG_Par_ProfiloOrarioGGId",
                table: "Par_OrarioPar_ProfiloOrarioGG",
                column: "Par_ProfiloOrarioGGId");

            migrationBuilder.CreateIndex(
                name: "IX_Par_OrarioPausa_IdCausale_Pausa",
                table: "Par_OrarioPausa",
                column: "IdCausale_Pausa");

            migrationBuilder.CreateIndex(
                name: "IX_Par_OrarioPausa_IdPar_Orario",
                table: "Par_OrarioPausa",
                column: "IdPar_Orario");

            migrationBuilder.CreateIndex(
                name: "IX_Par_ProfiloFormule_IdAz_Anagrafica_Codice",
                table: "Par_ProfiloFormule",
                columns: new[] { "IdAz_Anagrafica", "Codice" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_Par_ProfiloFormuleDett_IdPar_Formule",
                table: "Par_ProfiloFormuleDett",
                column: "IdPar_Formule");

            migrationBuilder.CreateIndex(
                name: "IX_Par_ProfiloFormuleDett_IdPar_ProfiloFormule",
                table: "Par_ProfiloFormuleDett",
                column: "IdPar_ProfiloFormule");

            migrationBuilder.CreateIndex(
                name: "IX_Par_ProfiloOrario_IdAz_Anagrafica",
                table: "Par_ProfiloOrario",
                column: "IdAz_Anagrafica");

            migrationBuilder.CreateIndex(
                name: "IX_Par_ProfiloOrario_IdCausale_BancaOre",
                table: "Par_ProfiloOrario",
                column: "IdCausale_BancaOre");

            migrationBuilder.CreateIndex(
                name: "IX_Par_ProfiloOrario_IdCausale_Lavoro_EccOrd",
                table: "Par_ProfiloOrario",
                column: "IdCausale_Lavoro_EccOrd");

            migrationBuilder.CreateIndex(
                name: "IX_Par_ProfiloOrario_IdCausale_Lavoro_Strao",
                table: "Par_ProfiloOrario",
                column: "IdCausale_Lavoro_Strao");

            migrationBuilder.CreateIndex(
                name: "IX_Par_ProfiloOrario_IdCausale_Lavoro_StraoFest",
                table: "Par_ProfiloOrario",
                column: "IdCausale_Lavoro_StraoFest");

            migrationBuilder.CreateIndex(
                name: "IX_Par_ProfiloOrario_IdCausale_Lavoro_StraoFestNott",
                table: "Par_ProfiloOrario",
                column: "IdCausale_Lavoro_StraoFestNott");

            migrationBuilder.CreateIndex(
                name: "IX_Par_ProfiloOrario_IdCausale_Lavoro_StraoNott",
                table: "Par_ProfiloOrario",
                column: "IdCausale_Lavoro_StraoNott");

            migrationBuilder.CreateIndex(
                name: "IX_Par_ProfiloOrario_IdCausale_Lavoro_Suppl",
                table: "Par_ProfiloOrario",
                column: "IdCausale_Lavoro_Suppl");

            migrationBuilder.CreateIndex(
                name: "IX_Par_ProfiloOrario_IdCausale_Lavoro_SupplEcc",
                table: "Par_ProfiloOrario",
                column: "IdCausale_Lavoro_SupplEcc");

            migrationBuilder.CreateIndex(
                name: "IX_Par_ProfiloOrario_IdGiustificativo_Assenza_Ingiust",
                table: "Par_ProfiloOrario",
                column: "IdGiustificativo_Assenza_Ingiust");

            migrationBuilder.CreateIndex(
                name: "IX_Par_ProfiloOrario_IdPar_Orario_Festivo",
                table: "Par_ProfiloOrario",
                column: "IdPar_Orario_Festivo");

            migrationBuilder.CreateIndex(
                name: "IX_Par_ProfiloOrarioGG_IdPar_Orario",
                table: "Par_ProfiloOrarioGG",
                column: "IdPar_Orario");

            migrationBuilder.CreateIndex(
                name: "IX_Par_ProfiloOrarioGG_IdPar_ProfiloOrario",
                table: "Par_ProfiloOrarioGG",
                column: "IdPar_ProfiloOrario");

            migrationBuilder.CreateIndex(
                name: "IX_Par_TipoSpesa_IdAz_Anagrafica",
                table: "Par_TipoSpesa",
                column: "IdAz_Anagrafica");

            migrationBuilder.CreateIndex(
                name: "IX_Par_Turno_IdAz_Anagrafica",
                table: "Par_Turno",
                column: "IdAz_Anagrafica");

            migrationBuilder.CreateIndex(
                name: "IX_Par_Turno_IdPar_Orario",
                table: "Par_Turno",
                column: "IdPar_Orario");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "Az_Cfg");

            migrationBuilder.DropTable(
                name: "Az_SediAttivita");

            migrationBuilder.DropTable(
                name: "Az_SediRepartoAttivita");

            migrationBuilder.DropTable(
                name: "Az_SediRepartoTurno");

            migrationBuilder.DropTable(
                name: "Az_SediRepartoUser");

            migrationBuilder.DropTable(
                name: "Az_SediTimbratura");

            migrationBuilder.DropTable(
                name: "Az_SubCommessaSediReparto");

            migrationBuilder.DropTable(
                name: "Az_SubCommessaUser");

            migrationBuilder.DropTable(
                name: "Dip_AccordoSW");

            migrationBuilder.DropTable(
                name: "Dip_Contatori_Riporto");

            migrationBuilder.DropTable(
                name: "Dip_GG_Causali");

            migrationBuilder.DropTable(
                name: "Dip_GG_FormuleLog");

            migrationBuilder.DropTable(
                name: "Dip_GG_Giustificativi");

            migrationBuilder.DropTable(
                name: "Dip_GG_NotaSpesa_Allegato");

            migrationBuilder.DropTable(
                name: "Dip_GG_Result");

            migrationBuilder.DropTable(
                name: "Dip_GG_RichiestaOffline");

            migrationBuilder.DropTable(
                name: "Dip_GG_TimbraturaInfo");

            migrationBuilder.DropTable(
                name: "Dip_Periodo");

            migrationBuilder.DropTable(
                name: "Dip_ProfiloFormule");

            migrationBuilder.DropTable(
                name: "Dip_ProfiloOrario");

            migrationBuilder.DropTable(
                name: "Dip_Rapporto_Giustificativi_Maturazione");

            migrationBuilder.DropTable(
                name: "Dip_TimbraturaPin");

            migrationBuilder.DropTable(
                name: "Dip_TurnoScambio");

            migrationBuilder.DropTable(
                name: "My_template1");

            migrationBuilder.DropTable(
                name: "Par_Arrotondamenti");

            migrationBuilder.DropTable(
                name: "Par_AttivitaCompetenza");

            migrationBuilder.DropTable(
                name: "Par_ExportCau_Causali");

            migrationBuilder.DropTable(
                name: "Par_ExportCau_Docs");

            migrationBuilder.DropTable(
                name: "Par_Festivita");

            migrationBuilder.DropTable(
                name: "Par_OrarioIntervalloHH");

            migrationBuilder.DropTable(
                name: "Par_OrarioPar_ProfiloOrarioGG");

            migrationBuilder.DropTable(
                name: "Par_OrarioPausa");

            migrationBuilder.DropTable(
                name: "Par_ProfiloFormuleDett");

            migrationBuilder.DropTable(
                name: "Dip_GG_NotaSpese");

            migrationBuilder.DropTable(
                name: "Dip_GG_Timbrature");

            migrationBuilder.DropTable(
                name: "Dip_Turno");

            migrationBuilder.DropTable(
                name: "Par_ExportCau");

            migrationBuilder.DropTable(
                name: "Par_ProfiloOrarioGG");

            migrationBuilder.DropTable(
                name: "Par_Formule");

            migrationBuilder.DropTable(
                name: "Par_ProfiloFormule");

            migrationBuilder.DropTable(
                name: "Par_TipoSpesa");

            migrationBuilder.DropTable(
                name: "Dip_RapportoLavoro");

            migrationBuilder.DropTable(
                name: "Par_Turno");

            migrationBuilder.DropTable(
                name: "Par_ProfiloOrario");

            migrationBuilder.DropTable(
                name: "Par_Giustificativi");

            migrationBuilder.DropTable(
                name: "Par_Orario");

            migrationBuilder.DropTable(
                name: "Az_SubCommessaAttivita");

            migrationBuilder.DropTable(
                name: "Par_Causali");

            migrationBuilder.DropTable(
                name: "Az_SubCommessa");

            migrationBuilder.DropTable(
                name: "Par_Attivita");

            migrationBuilder.DropTable(
                name: "Az_Commessa");
        }
    }
}
