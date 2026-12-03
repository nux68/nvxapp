using nvxapp.server.data.Entities.Public;

namespace nvxapp.server.service.ClientServer_Service.Infrastructure.License
{
    /*
     Valori predefiniti dei limiti dei piani (ANALISI_INFRASTRUCTURE_LICENZE.md §5.1), null = illimitati:
        - Presenze    -> utenti   25 / 50 / illimitati
        - CRM         -> clienti  100 / 1000 / illimitati
        - Documentale -> spazio   250 / 5120 / 20480 MB (250 MB / 5 / 20 GB), file 5 / 25 / 100 MB, versioni 3 / 10 / illimitate
        - Cumulativo  -> tutti quelli delle funzioni
        - Per l'azienda (ogni listino, §5.2) -> domande AI al mese 100 / 500 / 2000, email di notifica no / si / si,
          sedi 2 / 10 / illimitate, reparti 5 / 30 / illimitati, dipendenti senza accesso 25 / 100 / illimitati,
          giorni di conservazione degli export 7 / 30 / 90
     Li usano le impostazioni (se mancano in AppSetting) e i listini iniziali dei rami (LicenseCatalogSeedData.Listino).
     Gli stessi valori sono i dati iniziali di AppSetting in PublicDbContext (Licenze_MaxUtenti_*, Licenze_MaxClienti_*, Licenze_MaxSpazioMB_*,
     Licenze_MaxDomandeAI_*, Licenze_EmailNotifiche_*, Licenze_MaxFileMB_*, Licenze_MaxVersioni_*).
    */
    public static class LicenseDefaults
    {
        public static int? MaxUtenti(LivelloLicenza livello) => livello switch
        {
            LivelloLicenza.Free => 25,
            LivelloLicenza.Standard => 50,
            _ => null
        };

        public static int? MaxClienti(LivelloLicenza livello) => livello switch
        {
            LivelloLicenza.Free => 100,
            LivelloLicenza.Standard => 1000,
            _ => null
        };

        public static int? MaxSpazioMB(LivelloLicenza livello) => livello switch
        {
            LivelloLicenza.Free => 250,
            LivelloLicenza.Standard => 5120,
            _ => 20480
        };

        public static int? MaxDomandeAIMese(LivelloLicenza livello) => livello switch
        {
            LivelloLicenza.Free => 100,
            LivelloLicenza.Standard => 500,
            _ => 2000
        };

        public static bool EmailNotifiche(LivelloLicenza livello) => livello != LivelloLicenza.Free;

        public static int? MaxFileMB(LivelloLicenza livello) => livello switch
        {
            LivelloLicenza.Free => 5,
            LivelloLicenza.Standard => 25,
            _ => 100
        };

        public static int? MaxTokenRisposta(LivelloLicenza livello) => livello switch
        {
            LivelloLicenza.Free => 800,
            LivelloLicenza.Standard => 2000,
            _ => null
        };

        public static int? MaxVersioni(LivelloLicenza livello) => livello switch
        {
            LivelloLicenza.Free => 3,
            LivelloLicenza.Standard => 10,
            _ => null
        };

        public static int? MaxSedi(LivelloLicenza livello) => livello switch
        {
            LivelloLicenza.Free => 2,
            LivelloLicenza.Standard => 10,
            _ => null
        };

        public static int? MaxReparti(LivelloLicenza livello) => livello switch
        {
            LivelloLicenza.Free => 5,
            LivelloLicenza.Standard => 30,
            _ => null
        };

        public static int? MaxDipendentiSenzaAccesso(LivelloLicenza livello) => livello switch
        {
            LivelloLicenza.Free => 25,
            LivelloLicenza.Standard => 100,
            _ => null
        };

        /// <summary>giorni dopo i quali si cancellano i file degli export generati (null = non si cancellano in automatico)</summary>
        public static int? GiorniExport(LivelloLicenza livello) => livello switch
        {
            LivelloLicenza.Free => 7,
            LivelloLicenza.Standard => 30,
            _ => 90
        };

        /// <summary>Il listino della funzione usa il limite della funzione; il Cumulativo li usa tutti.</summary>
        public static bool UsaLimite(AmbitoLicenza listino, AmbitoLicenza funzione) => listino == funzione || listino == AmbitoLicenza.Cumulativo;

        /// <summary>Assegna al piano i limiti predefiniti della funzione del listino (gli altri restano vuoti).</summary>
        public static void Applica(Lic_Piano piano, AmbitoLicenza ambito)
        {
            piano.MaxUtenti = UsaLimite(ambito, AmbitoLicenza.AttendanceTracking) ? MaxUtenti(piano.Livello) : null;
            piano.MaxClienti = UsaLimite(ambito, AmbitoLicenza.Crm) ? MaxClienti(piano.Livello) : null;
            piano.MaxSpazioMB = UsaLimite(ambito, AmbitoLicenza.DocumentManagement) ? MaxSpazioMB(piano.Livello) : null;
            // limiti dell'azienda: ogni listino li porta (vale il piano piu' alto tra le coperture, §5.2)
            piano.MaxDomandeAIMese = MaxDomandeAIMese(piano.Livello);
            piano.EmailNotifiche = EmailNotifiche(piano.Livello);
            piano.MaxTokenRisposta = MaxTokenRisposta(piano.Livello);
            piano.MaxSedi = MaxSedi(piano.Livello);
            piano.MaxReparti = MaxReparti(piano.Livello);
            piano.MaxDipendentiSenzaAccesso = MaxDipendentiSenzaAccesso(piano.Livello);
            piano.GiorniExport = GiorniExport(piano.Livello);
            piano.MaxFileMB = UsaLimite(ambito, AmbitoLicenza.DocumentManagement) ? MaxFileMB(piano.Livello) : null;
            piano.MaxVersioni = UsaLimite(ambito, AmbitoLicenza.DocumentManagement) ? MaxVersioni(piano.Livello) : null;
        }
    }
}
