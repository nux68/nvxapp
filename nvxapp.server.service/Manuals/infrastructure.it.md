# Manuale delle funzioni di base
Accesso, menu, utenti, aziende, anagrafiche e assistenza

## Introduzione
Questo manuale descrive le funzioni comuni a tutta l'applicazione. È costruito sul **tuo menu**: trovi un capitolo per ogni sezione che vedi e un paragrafo per ogni voce, con la schermata della pagina. Gli applicativi attivi per la tua azienda (presenze, CRM, documentale) hanno ciascuno il proprio manuale, scaricabile dalla sezione **Assistenza**.

L'applicazione è organizzata su più livelli:
- **Centro**: gestisce gli studi e attiva gli applicativi;
- **Studio**: segue le aziende;
- **Azienda**: i suoi amministratori e i suoi dipendenti usano gli applicativi attivi.

### Il menu
Il menu laterale è diviso in sezioni espandibili: **Accesso**, **Amministrazione**, una sezione per ogni applicativo attivo e **Assistenza**. Dopo il login si apre il primo applicativo disponibile. Le sezioni e le sottosezioni si aprono e si chiudono una alla volta; accanto alle sezioni compaiono i contatori delle cose da fare (per esempio i ticket in carico a te).

### Lavori in background
Le operazioni lunghe (export, report, manuali) girano in background: l'avanzamento compare nella **barra dei lavori** in alto nella pagina. Quando un file è pronto premi il suo pulsante per scaricarlo; puoi chiudere la notifica quando non ti serve più.

### Lavorare senza rete
Se la tua azienda lo prevede, dopo un login con la rete il dispositivo si ricorda di te: quando la rete manca, l'app si apre sulla pagina **Lavoro senza rete**. Qui trovi solo le funzioni che si possono usare senza rete (per esempio registrare una timbratura) e quanto è in attesa di essere inviato; il menu mostra le stesse funzioni. I dati raccolti restano sul dispositivo e partono da soli appena la rete torna, senza rifare il login. Per usare tutte le funzioni premi **Accedi** quando la rete è tornata.
> Il primo accesso richiede sempre la rete. L'accesso senza rete vale 30 giorni, rinnovati a ogni login, ed è personale di ogni dispositivo: finisce con il logout, con il cambio della password o se l'utente viene disattivato.
Se l'azienda ha attivato il **PIN**, dopo il login scegli un PIN di 4-6 cifre: ti viene chiesto per aprire la pagina **Lavoro senza rete** e le funzioni senza rete. Il PIN resta solo sul dispositivo (il server non lo conosce) e si cambia da **I miei dispositivi**. Dopo 5 tentativi sbagliati l'accesso senza rete di quel dispositivo si cancella e serve di nuovo il login con la rete: i dati in attesa di invio non si perdono.

### Impersonare un utente {SuperUser, PowerAdmin, Admin, DealerPowerAdmin, DealerAdmin, FinancialAdvisorPowerAdmin, FinancialAdvisorAdmin, CompanyPowerAdmin, CompanyAdmin}
Dagli elenchi degli utenti, dei centri, degli studi e delle aziende il pulsante **Impersona** ti fa entrare nell'applicazione "come" un altro utente, per vedere quello che vede o per aiutarlo. In alto compare il percorso degli utenti impersonati: cliccando su un nome torni a quell'utente.
> Le operazioni fatte impersonando un utente restano tracciate con l'utente che ha fatto il login.

### I ruoli dell'azienda {CompanyPowerAdmin, CompanyAdmin}
- **CompanyPowerAdmin**: amministratore principale; configura gli applicativi e il menu degli utenti.
- **CompanyAdmin**: amministratore dell'azienda.
- **User**: dipendente o collaboratore.

Un utente può avere più ruoli nella stessa azienda (per esempio CompanyAdmin e User).

@@ /dashboard
La pagina iniziale dopo il login. Dalla casella **Chiedi all'assistente** puoi scrivere (o dettare) quello che vuoi fare: l'assistente apre la pagina giusta o esegue l'operazione. In alternativa scegli una voce dal menu.

@@ /user
I tuoi dati: nome utente, email e lingua. Da qui cambi anche la **password**.
1. Apri la voce e controlla i dati.
2. Per cambiare la password inserisci quella attuale e quella nuova, poi conferma.
> Se hai dimenticato la password usa **Password dimenticata** nella pagina di login: ricevi un'email con il collegamento per impostarne una nuova.

@@ /chatpreference
Scegli cosa vedere nel pulsante in basso a destra: **Nessuna** (né chat né microfono), **Chat**, **Chat + vocale** (predefinita) o **Assistente** (compare il tasto per accendere e spegnere l'assistente). La pagina si apre dal menu in alto a destra (tema e lingua), voce **Chat e voce**; la scelta vale solo per te, su ogni dispositivo.

@@ /aiaccess
Da qui colleghi un **assistente AI** (Claude Code o Claude Desktop) a nvxapp: l'assistente legge i tuoi dati e risponde alle tue domande ("chi è presente oggi?", "quante ferie mi restano?") con i tuoi stessi permessi. Non vede più di quello che vedi tu.
1. Premi **Nuovo token**, dai un nome al collegamento (per esempio "Claude Desktop ufficio") e scegli la durata.
2. Copia subito il **token**: per sicurezza viene mostrato una volta sola. Nella stessa pagina trovi il comando per Claude Code e la configurazione per Claude Desktop, già compilati.
3. Dopo il collegamento chiedi all'assistente "chi sono in nvxapp?": risponde con il tuo utente, l'azienda e gli strumenti che può usare.
4. Con **Revoca** spegni un collegamento che non usi più o che pensi sia stato scoperto. Dal **Registro chiamate** vedi che cosa ha chiesto l'assistente.
> Il token vale come una password: chi lo possiede agisce in nvxapp al tuo posto. Non condividerlo.
> Se stai impersonando un altro utente, il token che crei lavora come quell'utente.
> Finché l'amministratore non attiva l'accesso AI per l'azienda, l'assistente si collega ma non vede nessuno strumento.
> Se l'azienda permette anche le modifiche personali, l'assistente può timbrare, chiedere ferie o una timbratura dimenticata, prenotare o annullare una tua prenotazione e confermare la lettura di un tuo documento: prima di farlo ti chiede sempre il permesso.
> Se l'azienda permette tutte le modifiche, l'assistente può anche registrare o correggere dati di altri dipendenti e approvare richieste: ogni operazione di questo tipo viene prima riepilogata e parte solo dopo la tua conferma.
> Se hai un ruolo di amministratore puoi chiedere all'assistente di **lavorare come** un utente che sta sotto di te ("lavora come Rossi"): da quel momento vede e fa ciò che può quell'utente, finché non gli dici di tornare indietro o passano alcune ore.
> Puoi chiedere all'assistente un report (per esempio "fammi il piano ferie di novembre"): riceve i dati del report, su cui puoi fargli domande, e ti dà un collegamento per scaricare il PDF, valido per pochi minuti.
> Ogni collegamento ha un limite di chiamate al minuto e al giorno; gli elenchi molto lunghi arrivano all'assistente in parte, e lui ti propone di restringere la richiesta.

@@ /offlinedevices
I dispositivi su cui puoi lavorare senza rete. Ogni dispositivo riceve l'accesso senza rete dopo un login con la rete.
1. Apri la voce: per ogni dispositivo vedi il nome, l'ultimo uso, la scadenza e lo stato; il dispositivo che stai usando è segnalato.
2. Con **Revoca** spegni subito l'accesso senza rete di un dispositivo che non usi più o che hai perso: potrà lavorare di nuovo senza rete solo dopo un nuovo login con la rete.
3. Se l'azienda ha attivato il PIN, premi **Cambia PIN** per sceglierne uno nuovo per questo dispositivo.
> La revoca non si può annullare. L'accesso senza rete si revoca da solo quando cambi la password o l'utente viene disattivato; l'amministratore dell'azienda può revocarlo dalla scheda dell'utente.
> Con **Tutti** vedi anche i dispositivi già revocati o scaduti.

@@ /companypoweradmin
La pagina riservata al CompanyPowerAdmin dell'azienda, con le informazioni sull'azienda e sugli applicativi attivi.

@@ /companyadmin
La pagina del CompanyAdmin, con le informazioni sull'azienda che amministri.

@@ /usercompanylist
Gli utenti dell'azienda, con i loro ruoli.
1. Con **+** aggiungi un utente: email, nome utente e ruoli.
2. Con **Modifica** cambi ruoli e dati; con **Impersona** entri nell'applicazione come quell'utente.
3. Nelle **Opzioni** dell'elenco attivi **Mostra disabilitati** per vedere anche gli utenti disattivati e, se puoi, **Abilita cancellazioni**.
> La cancellazione mostra prima un riepilogo di cosa verrà eliminato e chiede di scrivere il nome dell'utente per confermare.

@@ /customerlist
I clienti dell'azienda: un'anagrafica unica usata da tutti gli applicativi (commesse delle presenze, opportunità del CRM, fascicolo del cliente nel documentale).
1. Con **+** crei un cliente: ragione sociale, tipo (cliente, fornitore o entrambi), dati fiscali, sede e recapiti.
2. Dopo il primo salvataggio aggiungi le **persone di riferimento**; una può essere il contatto principale.
3. Un cliente **disattivato** resta nello storico ma non viene più proposto nelle scelte: lo vedi con **Mostra disabilitati**.
> Un cliente usato da un applicativo non si può cancellare: il messaggio indica dove è usato. In questo caso disattivalo.

@@ /companymenurestriction
Qui il CompanyPowerAdmin nasconde ai CompanyAdmin e agli User le voci di menu che non devono usare. Le voci di sistema (login, dashboard, dati utente) non si possono nascondere. Le voci nascoste spariscono anche dai manuali di chi non le vede.

@@ /aiaccesssetting
Qui il CompanyPowerAdmin decide se gli utenti dell'azienda possono collegare un assistente AI a nvxapp. L'accesso è **spento** finché non lo attivi.
1. Attiva **Accesso AI attivo** e scegli le **operazioni permesse**: sola lettura, anche le modifiche che l'utente fa per sé, oppure tutte le modifiche (comprese quelle sui dati degli altri dipendenti e le approvazioni, sempre con riepilogo e conferma).
2. Conferma: da quel momento gli assistenti collegati dagli utenti vedono gli strumenti del loro ruolo.
> Con l'accesso attivo, i dati che l'assistente legge vengono inviati al fornitore dell'AI scelto dall'utente: valuta se indicarlo nell'informativa ai dipendenti e nel registro dei trattamenti.
> Puoi spegnere l'accesso in qualsiasi momento: vale subito per tutti i collegamenti, anche quelli creati da chi impersona un utente dell'azienda.

@@ /offlinesetting
Qui il CompanyPowerAdmin decide se gli utenti dell'azienda possono lavorare senza rete. La funzione è **attiva** finché non la spegni.
1. Con **Lavoro senza rete attivo** acceso, dopo il login ogni dispositivo riceve l'accesso senza rete, valido solo per inviare i dati raccolti con le funzioni previste.
2. Con **PIN sul dispositivo** acceso, al prossimo login ogni utente sceglie un PIN di 4-6 cifre che gli viene chiesto per aprire il lavoro senza rete. Il PIN è spento di default.
3. Conferma per salvare.
> Spegnendo la funzione gli accessi già rilasciati nell'azienda non valgono più subito.
> Il PIN non arriva mai al server: dopo 5 tentativi sbagliati l'accesso senza rete del dispositivo si cancella e l'utente deve accedere di nuovo con la rete; i dati in attesa non si perdono.

@@ /superuser
La configurazione di base dell'installazione, riservata al SuperUser. Oggi contiene **Come mostrare i piani** e i **Dati del promotore**. Come mostrare i piani: con **Tutti i piani** (predefinito) il sito e la sottoscrizione propongono Free, Standard e Pro; con **Solo Free** Standard e Pro non si mostrano e non si possono sottoscrivere, il rinnovo automatico non si propone e il sito cambia ("Prova gratis" diventa "Registrati", "Prezzi" diventa "Piani", la registrazione non cita più i 30 giorni gratis né la carta di credito). Le licenze già sottoscritte non cambiano.

**Dati del promotore** (nome del promotore o titolare, nome del servizio, email di contatto, PEC facoltativa, città o indirizzo, data di inizio del progetto): compaiono nelle pagine legali pubbliche (Chi siamo, Contatti e note legali, Informativa privacy, Condizioni d'uso, Accordo sul trattamento dei dati, ...). Un campo lasciato vuoto si mostra come "in corso di definizione"; il nome del servizio, se vuoto, è il nome del sito. Le email devono essere valide. Conferma per salvare, Annulla per uscire.

**Protezioni del gestore**: **Chiudi le nuove iscrizioni** (spento di default) fa rifiutare dal server la registrazione di nuove aziende e studi dal sito, e la pagina Registrazione mostra un messaggio; chi aveva già chiesto la registrazione può ancora confermarla dal link ricevuto e gli utenti esistenti non cambiano. **Soglia di avviso del disco** (predefinita 80%): il server controlla ogni 30 minuti il disco dove stanno i file degli applicativi e gli export e, quando supera la soglia, ti manda una notifica nell'app, una sola volta per superamento (si riarma quando il disco scende di almeno 2 punti sotto la soglia); sotto vedi la percentuale misurata adesso.

@@ /dealerlist
I centri. Con **+** ne crei uno nuovo con il suo primo amministratore; con **Modifica** cambi i dati; con **Impersona** entri nel centro come suo amministratore.

@@ /userlist
Tutti gli utenti dell'applicazione, con i collegamenti a centri, studi e aziende. Da qui il SuperUser può eliminare un utente con tutti i collegamenti.

@@ /companymove
Sposta un'azienda da uno studio a un altro, con i suoi utenti e i suoi dati.

@@ /licenseforcing
Forza a Pro una licenza, riservata al SuperUser. Scegli il centro, lo studio e l'azienda (ti puoi fermare allo studio per vedere le licenze dello studio): compaiono le sue licenze con funzione, piano, stato e scadenza. Con **Forza Pro** la licenza si comporta come Pro in tutta l'applicazione, con le funzioni e i limiti del piano Pro (utenti, clienti, spazio, file, versioni, domande all'assistente AI, email), anche quando i piani sono mostrati come **Solo Free**. Puoi aggiungere una nota. Prezzo, pagamenti, rinnovo e scadenza non cambiano, e la forzatura vale solo finché la licenza è valida: se scade o viene disdetta non la tiene in vita. Le licenze dello studio che coprono l'azienda sono in sola lettura: per forzarle scegli lo studio (vale per tutte le sue aziende). Conferma per salvare le licenze cambiate, Annulla per uscire. L'azienda vede "Pro (forzato)" accanto al suo piano nella Gestione licenze.

@@ /storagesettings
Le impostazioni dello spazio del documentale: la soglia di avviso predefinita e lo spazio usato da tutte le aziende. Lo spazio di ogni azienda è quello della sua licenza Documentale.

@@ /companystoragelist
Lo spazio del documentale usato da ogni azienda con licenza Documentale attiva: licenza, spazio occupato e avvisi. Da qui cambi la soglia di avviso di un'azienda; lo spazio si cambia con la licenza.

@@ /poweradmin
La pagina del PowerAdmin dell'installazione.

@@ /admin
La pagina degli amministratori dell'installazione.

@@ /dealerpoweradmin
La pagina del DealerPowerAdmin, con le informazioni sul centro.

@@ /dealeradmin
La pagina del DealerAdmin, con le informazioni sul centro.

@@ /userdealerlist
Gli amministratori del centro: aggiungi, modifica, disattiva o impersona.

@@ /financialadvisorlist
Gli studi seguiti dal centro.
1. Con **+** crei uno studio con il suo primo amministratore.
2. Nella scheda dello studio abiliti gli **applicativi** che lo studio può usare.
3. Con **Impersona** entri nello studio per lavorare sulle sue aziende.
> Gli applicativi delle aziende (presenze, CRM, documentale) li attivano solo il SuperUser e il DealerPowerAdmin del centro, dalla scheda dell'azienda.

@@ /financialadvisorpoweradmin
La pagina del FinancialAdvisorPowerAdmin, con le informazioni sullo studio.

@@ /financialadvisoradmin
La pagina del FinancialAdvisorAdmin, con le informazioni sullo studio.

@@ /userfinancialadvisorlist
Gli amministratori dello studio: aggiungi, modifica, disattiva o impersona.

@@ /companylist
Le aziende seguite dallo studio.
1. Con **+** crei un'azienda con il suo primo amministratore: parte la procedura guidata con i dati di base.
2. Con **Modifica** apri la scheda dell'azienda (dati e applicativi attivi).
3. Con **Impersona** entri nell'azienda per lavorare al suo posto.

@@ /ticketlist
Le richieste di assistenza (ticket). Con **+** ne apri una nuova scegliendo il tipo di richiesta, descrivi il problema e allega file se servono. Nel dettaglio segui le risposte, rispondi o chiudi il ticket. Il contatore accanto alla voce indica i ticket in carico a te.

@@ /legal
Le informative e i documenti legali pubblici del servizio (privacy, cookie, condizioni d'uso, accordo sul trattamento dei dati, sub-responsabili, uso dell'intelligenza artificiale, conservazione e cancellazione, sicurezza, piano Free, domande frequenti, accessibilità). Sono visibili a tutti, anche senza login, e dal piè di pagina del sito; ognuna riporta in testa versione e data di ultimo aggiornamento. I limiti del piano Free che vi compaiono (utenti, clienti, spazio, file, versioni, sedi, reparti, dipendenti senza accesso, domande AI, conservazione degli export) sono letti dal servizio e non vanno mai fuori allineamento. Condizioni d'uso, informativa privacy e accordo sul trattamento dei dati hanno una versione decisa dal servizio: l'amministratore dell'azienda (CompanyPowerAdmin) li accetta alla registrazione e di nuovo al primo accesso dopo ogni nuova versione, mentre ogni utente di un'azienda prende visione dell'informativa al primo accesso (e dopo ogni nuova versione) prima di usare l'app; per SuperUser, centri e studi non c'è nessun blocco.

@@ /tickettypelist
I tipi di richiesta dei ticket, con i livelli di assistenza che li gestiscono.

@@ /licensemanagement
Le licenze della tua azienda (o del tuo studio) per Presenze, CRM e Documentale: per ogni funzione il livello (Free, Standard o Pro), se è tua o dello studio, la scadenza e il numero massimo di utenti. Per l'azienda vedi anche le domande fatte questo mese all'assistente AI sul limite del piano (a limite raggiunto l'assistente avvisa e riparte dal mese dopo) e se il piano include le email di notifica: se non le include, le notifiche restano nell'app, mentre le email dell'account (conferma registrazione, invito, recupero password) partono sempre; vale il piano più alto tra le licenze dell'azienda. Le domande all'assistente AI del mese comprendono anche i riepiloghi AI e le risposte AI ai ticket, e la lunghezza delle risposte AI dipende dal piano; nelle preferenze di notifica l'opzione email è disattivata se il piano non include le email. Il PowerAdmin sottoscrive, cambia piano, rinnova e attiva il rinnovo automatico; con **Disdici** chiude subito una licenza che non serve, così le voci di quella funzione spariscono dal menu (il periodo già pagato non viene rimborsato). **Attenzione**: se la funzione non resta coperta da un'altra licenza (dello studio o cumulativa), i suoi dati vengono eliminati subito e definitivamente; i PowerAdmin ricevono una notifica. Se a disdire è lo studio, le sue aziende ricevono una notifica e conservano i dati. Trovi anche lo storico dei pagamenti. Lo studio vede le aziende coperte dalle sue licenze. Pagando con **PayPal** si apre una finestra a parte: completa il pagamento lì e l'esito compare in questa pagina. Se hai chiuso la finestra, o il browser l'ha bloccata, usa **Verifica pagamento** (accanto alla licenza in attesa). Con la modalità piani **Solo Free** (scelta dal SuperUser) la sottoscrizione propone solo il piano Free, senza rinnovo automatico, e lo storico mostra solo data e nome della licenza. Una licenza **forzata a Pro** dal SuperUser mostra "Pro (forzato)" accanto al piano sottoscritto e vale come Pro in tutta l'applicazione.

@@ /licensecataloglist
I listini delle licenze: per ogni tipo di soggetto (azienda o studio) e funzione, i tre piani Free, Standard e Pro con prezzi mensile e annuale e i limiti (utenti, clienti, spazio, dimensione massima dei file e versioni per documento, domande all'assistente AI al mese, email di notifica sì/no, sedi, reparti e dipendenti senza accesso dell'azienda, giorni di conservazione dei file degli export). Vuoto o 0 = illimitato (per i giorni degli export: i file non si cancellano in automatico). Il SuperUser gestisce i listini globali e le impostazioni; un centro abilitato può definire i propri listini.

@@ /aidocumentlist
La documentazione che l'assistente AI usa per rispondere ai ticket: documenti caricati e collegati ai tipi di richiesta.

@@ /tickettypeaisetting
Per ogni tipo di richiesta scegli se e come l'assistente AI propone una risposta ai ticket.

@@ /paymentreport
I pagamenti delle licenze incassati dalla piattaforma, suddivisi per centro, per anno o per mese: incassato, trattenuta della piattaforma, quota dei centri, liquidato e da liquidare. Con **Dettaglio** apri i rendiconti e i pagamenti di un centro; dal pulsante rotondo generi le bozze dei rendiconti del mese, prepari l'Excel (si scarica dalla barra dei lavori) e apri le impostazioni. La trattenuta di un singolo centro si imposta dalla sua scheda (Centri).

@@ /paymentdealer
I pagamenti delle licenze dei clienti del centro e i rendiconti con cui la piattaforma gira al centro la sua quota: per ogni mese incassato, trattenuta, quota del centro e, quando bonificata, data e riferimento del bonifico. Dal pulsante rotondo invii il riepilogo via email, scarichi PDF ed Excel e apri i dati di liquidazione.

@@ /paymentdealerconfig
I dati per la liquidazione del centro: trattenuta della piattaforma (la imposta il SuperUser), IBAN, intestatario ed email dell'amministrazione che riceve rendiconti e riepiloghi.

@@ /paymentsettings
Le impostazioni dei pagamenti ai centri: trattenuta generale della piattaforma e invio automatico di rendiconti e riepiloghi annuali.

@@ /monitoring/summary
Il menu **Monitoraggio** (SuperUser e amministratori della piattaforma) mostra come viene usata la piattaforma. In alto, in ogni scheda, scegli il **periodo** e, se vuoi, **centro, studio, azienda** e **applicativo**: i filtri restano anche cambiando scheda. Il **Riepilogo** riporta i numeri chiave (utenti e aziende attivi, accessi, pagine aperte, operazioni, comandi all'assistente, errori) confrontati con il periodo precedente, l'andamento giornaliero, le aziende più attive e quelle **ferme** (applicativi attivi ma nessuna attività da 14 giorni).
> I dati d'uso sono **solo per azienda**: non si vede che cosa ha fatto la singola persona. Il traffico del SuperUser e quello fatto in "lavora come" non viene contato.

@@ /monitoring/usage
Applicativi, pagine e operazioni più usati, dispositivi (PC, telefono, tablet), browser o app installata, ore e giorni di utilizzo. In fondo l'elenco delle aziende con utenti attivi e ultima attività e le **licenze non usate** (applicativi attivi ma mai aperti nel periodo). Fai clic su un'azienda per vedere solo i suoi dati.

La sezione **Utilizzo AI** mostra, nel periodo scelto, i totali per **modello** (provider, modello, tipo chat o riconoscimento immagini, chiamate, errori, token in ingresso, in uscita e totali) e una tabella per **azienda** con le chiamate chat, le chiamate sulle immagini e i token, in ordine di consumo; le chiamate senza azienda (job di sistema) sono la voce **Sistema**. I token sono quelli comunicati dal fornitore del modello: se non li comunica restano vuoti (non si stimano) e le chiamate fallite non hanno token. Non c'è il dettaglio per persona né il costo stimato. Il filtro applicativo non si applica a queste tabelle.

@@ /monitoring/access
Accessi riusciti e falliti, uscite, inizio e fine di "lavora come", con dispositivo e indirizzo. Gli accessi falliti sono raggruppati anche per utente e per indirizzo (utile per riconoscere tentativi ripetuti). L'elenco **Mai entrati** riporta gli utenti delle aziende che non hanno mai fatto l'accesso da quando il monitoraggio è attivo.
> È la sola scheda, con Operazioni delicate, che mostra le persone: serve a sicurezza e assistenza.

@@ /monitoring/assistant
Comandi eseguiti dall'assistente (chat e voce), comandi più usati, uso per azienda, frasi non capite (con nomi e numeri mascherati), domande contate dalla quota del piano e chiamate dei client AI esterni (MCP).

@@ /monitoring/performance
Tempi e numero delle chiamate al server, chiamate lente (oltre un secondo) e **errori** raggruppati, del server e del browser. Il **codice** di un errore è lo stesso che l'utente vede nel messaggio "errore imprevisto": con quello si ritrova il dettaglio nel log.

@@ /monitoring/system
Stato del sistema: database, tempo dall'avvio, utenti collegati ora (anche per azienda), memoria, disco libero, coda degli eventi del monitoraggio, ultime esecuzioni dei **job** notturni con eventuali errori, righe e conservazione dei dati del monitoraggio.

@@ /monitoring/audit
Operazioni delicate: cancellazioni, export, revoche, licenze, applicativi, spostamento di aziende, utenti e ruoli, configurazione di base, "lavora come". Per ogni operazione: quando, chi l'ha fatta (anche se lavorava come un altro utente) e su quale azienda.
