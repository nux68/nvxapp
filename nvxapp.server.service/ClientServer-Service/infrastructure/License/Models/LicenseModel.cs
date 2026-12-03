using nvxapp.server.service.ClientServer_Service.ModelsBase;

namespace nvxapp.server.service.ClientServer_Service.Infrastructure.License.Models
{
    /*
     Modelli delle licenze (ANALISI_INFRASTRUCTURE_LICENZE.md). Gli enum viaggiano come interi:
        TipoSoggetto 1 Company, 2 FinancialAdvisor
        Ambito       2 Presenze, 3 CRM, 4 Documentale, 100 Cumulativo
        Livello      1 Free, 2 Standard, 3 Pro
        Periodicita  1 Mensile, 2 Annuale
        Metodo       0 Nessuno, 1 Carta di credito, 2 PayPal
        StatoAbbonamento 0 In attesa, 1 Attivo, 2 Scaduto, 3 Sospeso, 4 Annullato
        StatoPagamento   0 Creato, 1 In attesa, 2 Completato, 3 Fallito, 4 Rimborsato, 5 Debug
        StatoLicenza     0 Non sottoscritta, 1 Attiva, 2 In grace, 3 Scaduta
        Fonte            0 Nessuna, 1 Propria, 2 Studio
    */

    // ---------------------------------------------------------------------------
    // Impostazioni (SuperUser)

    public class LicenseSettingsModel
    {
        public bool Attive { get; set; }
        public int? MaxUtentiFree { get; set; }
        public int? MaxUtentiStandard { get; set; }
        public int? MaxUtentiPro { get; set; }
        public int? MaxClientiFree { get; set; }
        public int? MaxClientiStandard { get; set; }
        public int? MaxClientiPro { get; set; }
        public int? MaxSpazioMBFree { get; set; }
        public int? MaxSpazioMBStandard { get; set; }
        public int? MaxSpazioMBPro { get; set; }
        // limiti dell'azienda (domande AI al mese, email di notifica) e del Documentale (file, versioni), per livello (§5.2)
        public int? MaxDomandeAIFree { get; set; }
        public int? MaxDomandeAIStandard { get; set; }
        public int? MaxDomandeAIPro { get; set; }
        public bool EmailNotificheFree { get; set; }
        public bool EmailNotificheStandard { get; set; }
        public bool EmailNotifichePro { get; set; }
        public int? MaxFileMBFree { get; set; }
        public int? MaxFileMBStandard { get; set; }
        public int? MaxFileMBPro { get; set; }
        public int? MaxVersioniFree { get; set; }
        public int? MaxVersioniStandard { get; set; }
        public int? MaxVersioniPro { get; set; }
        public int? MaxTokenRispostaFree { get; set; }
        public int? MaxTokenRispostaStandard { get; set; }
        public int? MaxTokenRispostaPro { get; set; }
        // altri limiti dell'azienda per livello (§5.2): sedi, reparti, dipendenti senza accesso, giorni di conservazione degli export
        public int? MaxSediFree { get; set; }
        public int? MaxSediStandard { get; set; }
        public int? MaxSediPro { get; set; }
        public int? MaxRepartiFree { get; set; }
        public int? MaxRepartiStandard { get; set; }
        public int? MaxRepartiPro { get; set; }
        public int? MaxDipendentiSenzaAccessoFree { get; set; }
        public int? MaxDipendentiSenzaAccessoStandard { get; set; }
        public int? MaxDipendentiSenzaAccessoPro { get; set; }
        public int? GiorniExportFree { get; set; }
        public int? GiorniExportStandard { get; set; }
        public int? GiorniExportPro { get; set; }
        public int GraceGiorni { get; set; }
        public int AvvisoGiorni { get; set; }
    }

    public class LicenseDealerModel
    {
        public int IdDealer { get; set; }
        public string Descrizione { get; set; } = string.Empty;
        public bool PuoGestireListini { get; set; }
    }

    public class LicenseSettingsGetInModel
    {
    }
    public class LicenseSettingsGetOutModel : ModelResult
    {
        public LicenseSettingsModel Settings { get; set; } = new LicenseSettingsModel();
        public List<LicenseDealerModel> Dealer { get; set; } = new List<LicenseDealerModel>();
        public bool DebugPagamenti { get; set; }
    }

    public class LicenseSettingsPutInModel
    {
        public LicenseSettingsModel Settings { get; set; } = new LicenseSettingsModel();
        public List<LicenseDealerModel> Dealer { get; set; } = new List<LicenseDealerModel>();
    }
    public class LicenseSettingsPutOutModel : ModelResult
    {
        public LicenseSettingsModel Settings { get; set; } = new LicenseSettingsModel();
        public List<LicenseDealerModel> Dealer { get; set; } = new List<LicenseDealerModel>();
        public bool DebugPagamenti { get; set; }
    }

    // ---------------------------------------------------------------------------
    // Listini (SuperUser, centro abilitato)

    public class LicensePlanModel
    {
        public int Id { get; set; }
        public int Livello { get; set; }
        public string Codice { get; set; } = string.Empty;
        public string? Descrizione { get; set; }
        public int Ordine { get; set; }
        public decimal PrezzoMensile { get; set; }
        public decimal PrezzoAnnuale { get; set; }
        // limiti (null = illimitati): utenti (Presenze), clienti (CRM), spazio in MB (Documentale); il Cumulativo li usa tutti
        public int? MaxUtenti { get; set; }
        public int? MaxClienti { get; set; }
        public int? MaxSpazioMB { get; set; }
        // limiti dell'azienda: ogni listino li ha (domande AI al mese, email di notifica); file e versioni solo Documentale e Cumulativo (§5.2)
        public int? MaxDomandeAIMese { get; set; }
        public bool EmailNotifiche { get; set; } = true;
        public int? MaxFileMB { get; set; }
        public int? MaxVersioni { get; set; }
        public int? MaxTokenRisposta { get; set; }
        // altri limiti dell'azienda (§5.2): null = illimitati; GiorniExport null = i file degli export non si cancellano in automatico
        public int? MaxSedi { get; set; }
        public int? MaxReparti { get; set; }
        public int? MaxDipendentiSenzaAccesso { get; set; }
        public int? GiorniExport { get; set; }
        public bool Attivo { get; set; } = true;
    }

    public class LicenseCatalogModel
    {
        public int Id { get; set; }
        public int? IdDealer { get; set; }
        public string? Dealer { get; set; }
        public int TipoSoggetto { get; set; }
        public int Ambito { get; set; }
        public string Descrizione { get; set; } = string.Empty;
        public string Valuta { get; set; } = "EUR";
        public bool DisponibileSuCompany { get; set; }
        public bool Attivo { get; set; } = true;
        public List<LicensePlanModel> Piano { get; set; } = new List<LicensePlanModel>();
        // abbonamenti nati da questo listino (validi)
        public int Abbonamenti { get; set; }
        public bool CanEdit { get; set; }
    }

    public class LicenseCatalogListInModel
    {
    }
    public class LicenseCatalogListOutModel : ModelResult
    {
        public List<LicenseCatalogModel> Listino { get; set; } = new List<LicenseCatalogModel>();
        // puo' creare listini (SuperUser: globali; centro abilitato: propri)
        public bool CanCreate { get; set; }
        public bool IsSuperUser { get; set; }
    }

    public class LicenseCatalogGetInModel
    {
        public int Id { get; set; }
    }
    public class LicenseCatalogGetOutModel : ModelResult
    {
        public LicenseCatalogModel Listino { get; set; } = new LicenseCatalogModel();
        public bool IsSuperUser { get; set; }
        public List<LicenseDealerModel> Dealer { get; set; } = new List<LicenseDealerModel>();
    }

    public class LicenseCatalogPutInModel
    {
        public LicenseCatalogModel Listino { get; set; } = new LicenseCatalogModel();
    }
    public class LicenseCatalogPutOutModel : ModelResult
    {
        public LicenseCatalogModel Listino { get; set; } = new LicenseCatalogModel();
    }

    public class LicenseCatalogDeleteInModel
    {
        public int Id { get; set; }
    }
    public class LicenseCatalogDeleteOutModel : ModelResult
    {
        // false = usato da abbonamenti: disattivato invece che eliminato
        public bool Deleted { get; set; }
    }

    // ---------------------------------------------------------------------------
    // Listini pubblici (pagina prezzi dello showcase, senza login): solo i listini globali del SuperUser

    public class LicensePublicPriceListInModel
    {
        // funzioni da mostrare (AmbitoLicenza); vuoto = tutte
        public List<int> Ambito { get; set; } = new List<int>();
    }
    public class LicensePublicCatalogModel
    {
        public int TipoSoggetto { get; set; }
        public int Ambito { get; set; }
        public string Descrizione { get; set; } = string.Empty;
        public string Valuta { get; set; } = "EUR";
        // listino dello studio valido anche per le sue aziende
        public bool DisponibileSuCompany { get; set; }
        // solo i piani attivi, in ordine
        public List<LicensePlanModel> Piano { get; set; } = new List<LicensePlanModel>();
    }
    public class LicensePublicPriceListOutModel : ModelResult
    {
        public List<LicensePublicCatalogModel> Listino { get; set; } = new List<LicensePublicCatalogModel>();
    }

    // Limiti del piano Free (pagine legali e "Cosa include il piano Free", senza login): solo i valori Free delle impostazioni
    // (AppSetting Licenze_*_Free); null = senza limite. Mai i valori degli altri piani.

    public class FreePlanLimitsGetInModel { }

    public class FreePlanLimitsGetOutModel : ModelResult
    {
        public int? MaxUtenti { get; set; }
        public int? MaxClienti { get; set; }
        public int? MaxSpazioMB { get; set; }
        public int? MaxFileMB { get; set; }
        public int? MaxVersioni { get; set; }
        public int? MaxDomandeAIMese { get; set; }
        public int? MaxTokenRisposta { get; set; }
        public bool EmailNotifiche { get; set; }
        public int? MaxSedi { get; set; }
        public int? MaxReparti { get; set; }
        public int? MaxDipendentiSenzaAccesso { get; set; }
        public int? GiorniExport { get; set; }
    }

    // ---------------------------------------------------------------------------
    // Gestione licenze del soggetto (azienda o studio)

    public class LicenseSubscriptionModel
    {
        public int Id { get; set; }
        public int Ambito { get; set; }
        public int Livello { get; set; }
        public string? DescrizionePiano { get; set; }
        public int Periodicita { get; set; }
        public decimal Prezzo { get; set; }
        public string Valuta { get; set; } = "EUR";
        public int? MaxUtenti { get; set; }
        public int? MaxClienti { get; set; }
        public int? MaxSpazioMB { get; set; }
        public int? MaxDomandeAIMese { get; set; }
        public bool EmailNotifiche { get; set; } = true;
        public int? MaxFileMB { get; set; }
        public int? MaxVersioni { get; set; }
        public int? MaxTokenRisposta { get; set; }
        public int? MaxSedi { get; set; }
        public int? MaxReparti { get; set; }
        public int? MaxDipendentiSenzaAccesso { get; set; }
        public int? GiorniExport { get; set; }
        public DateTime DataInizio { get; set; }
        public DateTime DataScadenza { get; set; }
        public int Stato { get; set; }
        public bool RinnovoAutomatico { get; set; }
        public int Metodo { get; set; }
        public bool DisponibileSuCompany { get; set; }
        // nella grace (scaduta da poco: vale ancora)
        public bool InGrace { get; set; }
        public bool InScadenza { get; set; }
        // la licenza e' forzata a Pro dal SuperUser (§5.4): Livello resta il piano reale, a tutti gli effetti vale Pro
        public bool ForzataPro { get; set; }
    }

    public class LicenseFunctionStatusModel
    {
        public int Ambito { get; set; }
        public int Stato { get; set; }
        public int? Livello { get; set; }
        public string? DescrizionePiano { get; set; }
        public int Fonte { get; set; }
        public string? Studio { get; set; }
        public DateTime? DataScadenza { get; set; }
        // limite della funzione (null = illimitati o non applicabile): utenti (Presenze), clienti (CRM), spazio (Documentale)
        public int? MaxUtenti { get; set; }
        public int? MaxClienti { get; set; }
        public int? MaxSpazioMB { get; set; }
        // uso attuale: clienti attivi (CRM) e spazio occupato in MB (Documentale); gli utenti sono in UtentiAttivi
        public int? ClientiAttivi { get; set; }
        public long? SpazioUsatoMB { get; set; }
        // uso oltre il limite della funzione
        public bool OltreLimite { get; set; }
        // la copertura e' una licenza forzata a Pro (§5.4): Livello e' Pro, LivelloReale e' il piano sottoscritto
        public bool Forzata { get; set; }
        public int? LivelloReale { get; set; }
    }

    public class LicenseOfferModel
    {
        public int Ambito { get; set; }
        public int IdListino { get; set; }
        public string Descrizione { get; set; } = string.Empty;
        public string Valuta { get; set; } = "EUR";
        public bool DisponibileSuCompany { get; set; }
        // piani acquistabili (per l'azienda coperta dallo studio solo quelli di livello superiore)
        public List<LicensePlanModel> Piano { get; set; } = new List<LicensePlanModel>();
    }

    public class LicensePaymentModel
    {
        public int Id { get; set; }
        public DateTime Data { get; set; }
        public int Ambito { get; set; }
        public int Livello { get; set; }
        public decimal Importo { get; set; }
        public string Valuta { get; set; } = "EUR";
        public int Periodicita { get; set; }
        public DateTime DataInizioCoperta { get; set; }
        public DateTime DataFineCoperta { get; set; }
        public int Metodo { get; set; }
        public int Stato { get; set; }
        public bool Debug { get; set; }
    }

    public class LicenseCoveredCompanyModel
    {
        public int IdCompany { get; set; }
        public string Azienda { get; set; } = string.Empty;
        // funzioni per cui l'azienda ha un piano proprio superiore a quello dello studio
        public List<int> AmbitoSuperiore { get; set; } = new List<int>();
    }

    public class LicenseStatusGetInModel
    {
    }
    public class LicenseStatusGetOutModel : ModelResult
    {
        public int TipoSoggetto { get; set; }
        public string Soggetto { get; set; } = string.Empty;
        public string? Studio { get; set; }
        // sistema licenze attivo (altrimenti tutto e' consentito, come Pro)
        public bool Attive { get; set; }
        // puo' sottoscrivere e rinnovare (PowerAdmin del soggetto)
        public bool CanManage { get; set; }
        public bool DebugPagamenti { get; set; }
        public List<int> Metodo { get; set; } = new List<int>();
        // metodi che si completano senza provider (debug) e metodi che passano dall'ambiente di prova del provider (sandbox)
        public List<int> MetodoSimulato { get; set; } = new List<int>();
        public List<int> MetodoSandbox { get; set; } = new List<int>();
        public int GraceGiorni { get; set; }
        public int UtentiAttivi { get; set; }
        public int? LimiteUtenti { get; set; }
        // chat AI (solo azienda, §5.2): domande fatte nel mese e limite del piano (null = illimitate); email di notifica consentite
        public int DomandeAIMese { get; set; }
        public int? LimiteDomandeAI { get; set; }
        public bool EmailNotifiche { get; set; } = true;
        public List<LicenseFunctionStatusModel> Funzione { get; set; } = new List<LicenseFunctionStatusModel>();
        // stato della licenza Cumulativo (propria o dello studio), come per le singole funzioni
        public LicenseFunctionStatusModel Cumulativo { get; set; } = new LicenseFunctionStatusModel { Ambito = 100 };
        // conto PayPal di prova da usare nella finestra di pagamento: solo in sandbox e solo per gli utenti di prova configurati (§7.4)
        public LicenseSandboxBuyerModel? ContoProvaPayPal { get; set; }
        public List<LicenseSubscriptionModel> Abbonamento { get; set; } = new List<LicenseSubscriptionModel>();
        public List<LicenseOfferModel> Offerta { get; set; } = new List<LicenseOfferModel>();
        public List<LicensePaymentModel> Pagamento { get; set; } = new List<LicensePaymentModel>();
        // studio: aziende coperte dalle sue licenze (sola lettura)
        public List<LicenseCoveredCompanyModel> AziendaCoperta { get; set; } = new List<LicenseCoveredCompanyModel>();
    }

    // conto "personal" della sandbox PayPal (Payments:PayPal:SandboxBuyer)
    public class LicenseSandboxBuyerModel
    {
        public string Email { get; set; } = string.Empty;
        public string Password { get; set; } = string.Empty;
    }

    public class LicenseSubscribeInModel
    {
        public int Ambito { get; set; }
        public int Livello { get; set; }
        public int Periodicita { get; set; } = 1;
        public int Metodo { get; set; }
        public bool RinnovoAutomatico { get; set; }
        public string? ReturnUrl { get; set; }
    }
    public class LicenseSubscribeOutModel : ModelResult
    {
        public LicenseSubscriptionModel Abbonamento { get; set; } = new LicenseSubscriptionModel();
        // pagina del provider su cui portare l'utente; null = sottoscrizione conclusa
        public string? RedirectUrl { get; set; }
        public bool Debug { get; set; }
    }

    public class LicenseRenewInModel
    {
        public int IdAbbonamento { get; set; }
        public string? ReturnUrl { get; set; }
    }
    public class LicenseRenewOutModel : ModelResult
    {
        public LicenseSubscriptionModel Abbonamento { get; set; } = new LicenseSubscriptionModel();
        public string? RedirectUrl { get; set; }
        public bool Debug { get; set; }
    }

    // esito di un pagamento ospitato dal provider: riferimento = id dell'ordine (parametro "token" di PayPal),
    // oppure l'abbonamento (ultimo pagamento in attesa, pulsante "Verifica pagamento")
    public class LicensePaymentConfirmInModel
    {
        public string? Riferimento { get; set; }
        public int? IdAbbonamento { get; set; }
        public bool Annullato { get; set; }
    }
    public class LicensePaymentConfirmOutModel : ModelResult
    {
        public LicenseSubscriptionModel Abbonamento { get; set; } = new LicenseSubscriptionModel();
        // StatoPagamento dopo la conferma
        public int Stato { get; set; }
    }

    public class LicenseAutoRenewPutInModel
    {
        public int IdAbbonamento { get; set; }
        public bool RinnovoAutomatico { get; set; }
    }
    public class LicenseAutoRenewPutOutModel : ModelResult
    {
        public LicenseSubscriptionModel Abbonamento { get; set; } = new LicenseSubscriptionModel();
    }

    public class LicenseCancelInModel
    {
        public int IdAbbonamento { get; set; }
    }
    public class LicenseCancelOutModel : ModelResult
    {
        public LicenseSubscriptionModel Abbonamento { get; set; } = new LicenseSubscriptionModel();
    }
}
