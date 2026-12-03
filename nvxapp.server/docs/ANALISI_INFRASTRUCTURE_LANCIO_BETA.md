# Analisi: lancio in beta gratuita e affidabilità senza partita IVA

> Analisi del 02/12/2026, branch `Infrastructure_Dev` (worktree `wt_pubblicazione`, ramo `Infrastructure_Dev_pubblicazione`). **Solo documento.**
>
> Domanda dell'utente: mettere online il sito senza avere ancora una partita IVA (quindi senza poter fatturare né incassare), con un periodo di rodaggio per saggiare le potenzialità dell'iniziativa, e risultare comunque affidabile.
>
> **Avvertenza**: queste sono indicazioni organizzative, non una consulenza fiscale o legale. I punti segnati ⚖️ vanno confermati da un commercialista (fisco, forma giuridica) e da un consulente privacy/legale (GDPR, condizioni d'uso).
>
> Documenti collegati: `ANALISI_INFRASTRUCTURE_PUBBLICAZIONE.md` (VPS, ambienti, backup, sicurezza del server, di seguito **PUBBLICAZIONE**), `ANALISI_INFRASTRUCTURE_SICUREZZA.md` (rilievi `SIC-xx`, di seguito **SICUREZZA**), `ANALISI_INFRASTRUCTURE_DOCKER.md`.

**Stato al 03/12/2026: 24 punti su 69 svolti.** Tabella di stato e checklist in fondo (§12).

---

## 1. Idea di fondo

Senza una società alle spalle, l'affidabilità si costruisce con la **trasparenza**: dire chiaramente cosa si offre (e cosa no), chi c'è dietro, dove stanno i dati, come si esce. La forma consigliata è un **programma pilota gratuito su invito** ("beta"), con durata indicativa, numero limitato di aziende, nessun incasso e nessun rinnovo automatico a pagamento.

| Obiettivo del rodaggio | Come si misura |
|---|---|
| Capire se il prodotto serve davvero | Aziende che lo usano ogni settimana, funzioni più usate |
| Capire quanto costa farlo girare | Costi VPS, AI, email per azienda attiva |
| Capire cosa manca per venderlo | Richieste e segnalazioni raccolte, motivi di abbandono |
| Capire se la gente pagherebbe e quanto | Domanda esplicita a fine beta ("a quale prezzo continuereste?") |

## 2. Cosa c'è già e aiuta

- **Cancellazione fisica dei dati** di un'azienda e degli utenti (già implementata): permette di promettere la cancellazione completa a fine beta o su richiesta.
- **HTTPS, ambienti separati, backup**: previsti in PUBBLICAZIONE.
- **Chat AI protetta dal login** (AS1, chiusa il 30/11/2026).
- **Manuali utente** per applicativo (`Manuals/`): base per la documentazione pubblica.

Cosa manca oggi: pagine legali (privacy, cookie, condizioni d'uso) — nel client non esistono; testi del sito orientati alla vendita; alcuni rilievi di sicurezza aperti (SICUREZZA).

## 3. Forma della beta ⚖️

- **Nome**: "Programma pilota" o "Beta gratuita", su invito, per un numero limitato di aziende (es. 3–10), con durata indicativa (es. 6 mesi, prorogabile).
- **Gratuità vera**: nessun pagamento, nessuna carta richiesta, nessun rinnovo automatico; a fine beta l'azienda sceglie se continuare alle condizioni che verranno proposte.
- **Fisco**: senza incassi né fatture non c'è vendita; il commercialista deve confermare fino a quando questa situazione è sostenibile (una beta che diventa attività continuativa e organizzata potrebbe richiedere la partita IVA anche prima degli incassi) e quale forma scegliere dopo (ditta individuale, SRLS/SRL — quest'ultima limita anche la responsabilità personale).
- **Responsabilità personale**: da privato si risponde con il proprio patrimonio. Le condizioni d'uso (§6) e la scelta dei dati in prova (§5) riducono il rischio; valutare con il consulente un'assicurazione di responsabilità civile professionale/cyber quando si passa a dati reali in quantità.

## 4. Testi del sito: niente che sembri una vendita

I testi pubblici devono corrispondere a ciò che l'app fa **in quel momento** e non promettere prezzi o piani che non esistono (pratiche commerciali scorrette).

| Testo attuale (it.json) | Problema | Proposta |
|---|---|---|
| "Prova gratis" (`ctaPrimaria`) | Fa pensare a una prova che poi diventa a pagamento | "Richiedi l'accesso alla beta" |
| "Vedi i piani" (`vediPrezzi`) | Piani e prezzi non esistono | Rimuovere, oppure "I prezzi saranno comunicati a fine beta, senza obbligo di adesione" |
| "L'integrazione con gli assistenti AI è compresa nei piani Pro" (`piani`) | Piani inesistenti | "Durante la beta tutte le funzioni sono gratuite" |
| "Completamente integrata con Claude, ChatGPT e Gemini" (`badge`, `sottotitolo`) | Va verificato che sia vero e utilizzabile oggi con tutti e tre | Confermare, oppure "Integrabile con gli assistenti AI che supportano MCP" |
| Pagina prezzi / listini pubblici | Come sopra | Nascondere durante la beta |

Stessi controlli sui testi inglesi (`en.json`) e sulla vetrina dei moduli.

## 5. Privacy e dati personali ⚖️ (punto più delicato)

L'app tratta dati di dipendenti (presenze, giustificativi, cedolini, formazione, sicurezza sul lavoro, in parte dati particolari come assenze per malattia). Le aziende pilota sono **titolari** del trattamento; chi gestisce il servizio diventa **responsabile del trattamento** (art. 28 GDPR), **anche se il servizio è gratuito**.

| Cosa serve | Note |
|---|---|
| Informativa privacy del sito e dell'app | Per chi visita il sito e per gli utenti che fanno login |
| Cookie policy e banner | Solo se si usano cookie non tecnici; se l'app usa solo cookie/archiviazione tecnici, basta l'informativa |
| Accordo di nomina a responsabile (DPA) | Da far firmare a ogni azienda pilota: finalità, istruzioni, misure di sicurezza, sub-responsabili, cancellazione a fine rapporto, notifica delle violazioni |
| Elenco dei sub-responsabili | Hosting (Contabo, UE), email (Brevo), fornitori AI, eventuali backup esterni |
| Registro delle attività di trattamento come responsabile | Art. 30 par. 2 |
| Procedura per le violazioni di dati (data breach) | Chi avvisa chi e in quanto tempo (il titolare ha 72 ore verso il Garante) |
| Dati in Europa | VPS e backup nell'UE (PUBBLICAZIONE) |
| Esportazione e cancellazione | L'azienda può scaricare i suoi dati e chiederne la cancellazione completa (cancellazione fisica già presente) |

**Fornitore AI — attenzione**: oggi la chat usa DeepSeek, con server fuori dall'UE (Cina). Per un'azienda italiana è un forte motivo di sfiducia e un trasferimento extra-UE da giustificare. Per la beta con dati reali: fornitore AI con trattamento nell'UE e senza uso dei dati per l'addestramento, oppure AI spenta dove transitano dati personali, oppure beta con dati fittizi finché non si decide. Va dichiarato nell'elenco dei sub-responsabili.

**Partenza graduale consigliata**: prima settimane con dati fittizi o con pochi dipendenti, poi dati reali dopo la firma del DPA e la verifica delle misure di sicurezza.

## 6. Condizioni d'uso della beta ⚖️

Poche righe chiare, accettate al primo accesso (con data e versione salvate):
- servizio gratuito, fornito "così com'è", in fase di sviluppo, senza garanzia di continuità né livelli di servizio;
- i risultati (calcoli di presenze, esportazioni per le paghe, scadenze) vanno **sempre controllati** dall'azienda prima dell'uso: nessuna responsabilità per errori nei dati usati per paghe o adempimenti;
- chiusura della beta o di un account con preavviso (es. 30 giorni) e tempo per esportare i dati;
- a fine beta nessun passaggio automatico a pagamento;
- foro, legge applicabile, contatti.

## 7. Farsi riconoscere: identità e contatti

- Pagina **"Chi siamo"** con nome e cognome del promotore, storia e obiettivo del progetto, stato "beta".
- **Email sul dominio del sito** (non gmail), possibilmente una **PEC**.
- **Canale di assistenza** chiaro (il sistema ticket dell'app è già presente) con tempi di risposta realistici dichiarati.
- **Pagina delle novità** (changelog) e **elenco dei lavori in corso**: mostra che il progetto è vivo e ascolta.
- **Pagina di stato del servizio** (disponibilità, manutenzioni programmate).
- Verificare che il nome **"HR++"** e il dominio non siano marchi già registrati da altri (banche dati UIBM/EUIPO) prima di investirci.

## 8. Sicurezza reale e percepita

- Chiudere prima del lancio i rilievi bloccanti di SICUREZZA (elencati in PUBBLICAZIONE §12, tra cui la policy globale di autorizzazione).
- HTTPS ovunque, backup giornalieri cifrati fuori dal VPS, prova di ripristino (PUBBLICAZIONE).
- Verifica in due passaggi (2FA) almeno per gli amministratori delle aziende: da valutare se manca.
- Login precompilato e utenti di prova (oggi voluti in sviluppo) **disattivati** in produzione.
- Una pagina "Sicurezza e dati" che spiega in parole semplici dove stanno i dati, chi li vede, come si cancellano.

## 9. Scelta delle aziende pilota

- 3–5 aziende conosciute, che sanno di provare un prodotto nuovo e sono disposte a dare riscontri; meglio di iscrizioni aperte.
- Un referente per azienda, una breve chiamata di avvio e una di verifica al mese.
- Raccolta strutturata dei riscontri (ticket, breve questionario a metà e a fine beta).

## 10. Dopo il rodaggio

Al termine (o prima, se i segnali sono chiari): decidere con il commercialista la forma (partita IVA, SRLS/SRL), definire prezzi e condizioni contrattuali vere (con SLA minimi), aggiornare DPA e documenti legali, proporre alle aziende pilota la continuazione con un vantaggio per chi ha partecipato, e attivare i pagamenti solo a quel punto.

## 10-bis. Spunti da un servizio esistente (aNotepad, letto il 02/12/2026)

Confronto con `https://it.anotepad.com` (blocco note online gratuito, attivo dal 2009, finanziato da pubblicità e da un Premium da 1,99 $/mese). Informazioni tratte dalle sue pagine home, privacy, termini e "chi siamo", non verificate per altre vie. Si tengono solo gli spunti utili alla situazione di nvxapp (beta gratuita, nessuna partita IVA, dati di dipendenti).

**Da riprendere**

| Spunto | Come si applica a nvxapp | Punto |
|---|---|---|
| Si prova subito, senza attrito: la funzione principale è usabile senza registrazione | Un'**azienda dimostrativa con dati fittizi** già pronta, accessibile dal sito con un pulsante "Prova la demo" (sola lettura o azzerata ogni notte): chi valuta vede il prodotto prima di chiedere l'accesso alla beta, e nessun dato reale è coinvolto | BETA39 |
| Pagine legali con la **data di ultimo aggiornamento** in evidenza | Privacy, condizioni della beta e DPA con data e numero di versione visibili in testa; l'accettazione salvata registra la versione (BETA13) | BETA40 |
| **Cancellazione dell'account fatta da sé** dalle impostazioni, con rimozione permanente | Per l'amministratore dell'azienda: esportazione dei dati e richiesta di cancellazione completa direttamente dall'app (usa la cancellazione fisica già presente), con conferma e tempi dichiarati | BETA41 |
| È detto chiaramente cosa è gratis e cosa darebbe il Premium | Pagina **"Cosa include la beta e cosa succede dopo"**: tutto gratuito durante la beta, nessun obbligo a fine beta, i prezzi saranno comunicati prima con preavviso | BETA42 |
| Termini brevi: i contenuti restano dell'utente, licenza limitata solo per erogare il servizio, servizio "così com'è", responsabilità limitata | Riprendere le stesse clausole nelle condizioni della beta (§6): **i dati restano dell'azienda**, usati solo per erogare il servizio, mai per pubblicità o addestramento di modelli | BETA13 |
| Anzianità dichiarata ("dal 2009") come segno di stabilità | Non c'è ancora anzianità: si compensa con trasparenza e continuità visibile — data di inizio del progetto nella pagina "Chi siamo" e pagina delle novità aggiornata con regolarità | BETA21, BETA24 |
| API e integrazione MCP messe in evidenza | nvxapp ha già l'accesso per gli assistenti AI (MCP): metterlo in evidenza solo per ciò che funziona davvero oggi | BETA8 |

**Da non riprendere** (per nvxapp farebbero perdere fiducia o violerebbero obblighi): anonimato del gestore (nessun nome, paese, indirizzo: per un gestionale con dati di dipendenti serve la pagina "Chi siamo", BETA21); assenza di riferimenti al GDPR e al DPA (§5); "l'uso continuato implica accettazione" (serve un'accettazione esplicita e salvata, BETA13); pubblicità con cookie di terze parti senza banner di consenso (nessuna pubblicità, solo archiviazione tecnica, BETA12); legge e foro esteri (legge italiana); funzioni a pagamento descritte solo nei termini e non sul sito (tutto ciò che si offre va scritto anche sul sito). Il modello Premium a pagamento presuppone un soggetto che fattura: per nvxapp resta escluso fino alla scelta della forma giuridica (§10).

## 10-ter. Offerta Free: piano gratuito permanente (ipotesi del 03/12/2026)

Scenario scelto dall'utente: invece di una sola beta a tempo, un **piano Free gratuito e permanente** con limiti chiari; in futuro si faranno pagare funzioni evolute e lavori su misura (report avanzati, automazioni, ecc.), solo dopo la scelta della forma giuridica (§10). Rapporto con la beta su invito: decisione D8 (§11).

**Forma dell'offerta**
- Un solo piano visibile, **Free**, con **tutti e sei gli applicativi** (presenze, CRM, documentale, risorse umane, compliance, risorse aziendali) per **una sola azienda**: il vantaggio di nvxapp è che i moduli lavorano sugli stessi dipendenti e clienti, e con un solo modulo non si vedrebbe.
- I livelli **Standard e Pro restano nel codice** (`LivelloLicenza`, listini dei rami) **ma non si mostrano**, né nel sito né nella sottoscrizione.
- Le funzioni evolute si vedono con un **lucchetto "In arrivo"**; i clic si contano per misurare l'interesse senza promettere prezzi.
- Promessa scritta: "il piano Free resta gratuito; eventuali cambi saranno comunicati con almeno 90 giorni di preavviso, e i dati si possono sempre esportare". Mai "gratis per sempre" in senso generale.

**Voci che costano al gestore e relativi limiti**

| Voce | Limite Free | Come si tiene sotto controllo |
|---|---|---|
| Domande AI | **100 al mese** per azienda, nessun limite giornaliero | Risposte di lunghezza limitata; documentazione AI ed export AI esclusi; avviso quando la quota sta per finire |
| Spazio su disco | **250 MB** per azienda | File al massimo di 5 MB, al massimo 3 versioni per documento, export generati cancellati dopo 7 giorni |
| Email | **Nessuna email di notifica**: le notifiche arrivano **solo nell'app**, senza limiti | Restano solo le email indispensabili all'account (conferma della registrazione, invito di un utente, recupero della password), non presentate come funzione |

**Altre quantità**

| Cosa | Limite Free |
|---|---|
| Aziende per account | 1 |
| Utenti con accesso | 25 |
| Dipendenti in anagrafica senza accesso | 25 |
| Clienti CRM | 100 |
| Sedi / reparti | 2 / 5 |
| Export | Nessun limite |
| Storico dei dati | Nessun limite (non si cancellano dati per spingere a pagare) |
| Assistenza | Ticket, senza tempi garantiti |

Oggi nel codice (`LicenseDefaults`, valori iniziali di `AppSetting`) il Free vale 10 utenti, 100 clienti e 1 GB: vanno portati a 25 utenti e 250 MB. Il backup **non** si cita nel piano Free.

**Funzioni incluse**
- **Presenze**: timbrature, cartellino, orari e turni, causali, giustificativi, ferie e richieste, anomalie, smart working, export paghe standard.
- **CRM**: clienti e contatti, lead, opportunità, attività, preventivi.
- **Documentale**: cartelle, versioni, permessi, presa visione, scadenze.
- **Risorse umane**: scheda dipendente, contratti, cedolini, formazione, checklist.
- **Compliance**: registro GDPR, sicurezza sul lavoro, DPI, scadenze.
- **Risorse aziendali**: flotta, beni assegnati, prenotazioni.
- **Per tutti i moduli**: notifiche nell'app, scadenzario, chat AI entro il limite, app su computer, tablet e smartphone.

**Funzioni con lucchetto (future versioni evolute)**
- **Report avanzati**: controllo di gestione e commesse, previsione delle assenze, cruscotti personalizzati.
- **Automazioni**: formule personalizzate (già riservate a Pro in `FormuleAccesso`), regole automatiche, promemoria a più livelli.
- **Notifiche via email**: esiti delle richieste, scadenze, riepiloghi.
- **AI avanzata**: export paghe con AI, documentazione AI, assistenti esterni (MCP), più domande.
- **Crescita**: oltre i limiti, più aziende, area per studi e consulenti.
- **Sicurezza dei dati**: backup giornaliero.
- **Servizi con costi esterni**: firma digitale, se usa un fornitore a pagamento.

**Costo massimo stimato per azienda Free**
- AI: circa 20–30 centesimi al mese con 100 domande.
- Disco: circa 400 aziende su metà di un disco da 200 GB: è la prima soglia che si incontra.
- Email: solo quelle dell'account, il piano gratuito del fornitore basta per migliaia di aziende.

**Protezioni generali**
- Tetto di spesa mensile sull'account del fornitore AI: al raggiungimento l'AI si ferma per i piani Free.
- Avviso al gestore quando il disco supera l'80%.
- Interruttore per chiudere le nuove iscrizioni Free.
- Copia di sicurezza interna dell'intero server (per esempio settimanale) a tutela del gestore, non promessa ai clienti Free.

## 10-quater. Documentazione di contorno

Tutte le pagine e le informazioni che un'azienda (e il suo consulente o DPO) cerca prima di fidarsi e di inserire dati di dipendenti. Ogni pagina: pubblica, in italiano e inglese, con **data e versione** in testa (BETA40), raggiungibile dal piè di pagina del sito, dall'app e dalla registrazione. Parole semplici, nessuna promessa che l'app non mantenga.

| Pagina | Contenuto | Punto |
|---|---|---|
| **Chi siamo** | Chi è il promotore, perché nasce il progetto, data di inizio, stato (beta / piano Free), come contattarlo | BETA21 |
| **Contatti e note legali** | Nome e recapiti del promotore, email sul dominio ed eventuale PEC, spiegazione trasparente del fatto che oggi il servizio è gratuito e non c'è attività commerciale (nessuna partita IVA), legge italiana | BETA55 |
| **Informativa privacy** ⚖️ | Per i visitatori del sito e per chi si registra: titolare, dati raccolti, finalità e basi giuridiche, conservazione, destinatari, trasferimenti fuori UE, diritti, reclamo al Garante | BETA11 |
| **Cookie e archiviazione del browser** | Cosa si salva nel browser e perché; banner solo se ci sono cookie non tecnici (oggi non previsti) | BETA12 |
| **Condizioni d'uso** ⚖️ | Servizio gratuito "così com'è", limiti del piano Free, i dati restano dell'azienda, uso consentito, sospensione, preavviso di 90 giorni sui cambi, legge italiana; accettazione esplicita salvata con data e versione | BETA13 |
| **Accordo sul trattamento dei dati (DPA)** ⚖️ | Nomina di nvxapp a responsabile (art. 28 GDPR) da parte dell'azienda titolare; istruzioni, misure di sicurezza, sub-responsabili, assistenza, cancellazione a fine rapporto | BETA14 |
| **Elenco dei sub-responsabili** | Hosting, email, AI, eventuale backup esterno: nome, servizio, paese, garanzie per i trasferimenti | BETA15 |
| **Come usiamo l'intelligenza artificiale** ⚖️ | L'AI serve **solo a interpretare i testi** scritti o dettati dall'utente e a trasformarli in ricerche, risposte o azioni dell'app: non prende decisioni sui dipendenti al posto delle persone; quali dati vengono inviati al fornitore e quali no; fornitore e paese; i dati non sono usati per addestrare modelli (da verificare nei termini del fornitore); l'AI si può spegnere; limite di 100 domande nel Free; le risposte vanno controllate. Trasparenza richiesta anche dall'AI Act (il contenuto va confermato dal consulente) | BETA56 |
| **Conservazione e cancellazione dei dati** | Per quanto tempo si conservano i dati, cosa succede alla disdetta o alla cancellazione dell'azienda (cancellazione fisica già presente), export finali, tempi | BETA57 |
| **Diritti dei dipendenti e degli interessati** | Il titolare è l'azienda: a chi rivolgersi per accesso, rettifica, cancellazione; come nvxapp aiuta l'azienda a rispondere (export, cancellazione) | BETA58 |
| **Modello di informativa per i dipendenti** ⚖️ | Testo di partenza che l'azienda può adattare e consegnare ai propri dipendenti sull'uso di nvxapp (presenze, documenti, dati sanitari riservati); avviso sugli obblighi di legge per i controlli a distanza (art. 4 dello Statuto dei lavoratori) se si usano funzioni come le timbrature con posizione | BETA63 |
| **Sicurezza e dati** | In parole semplici: dove sono i server (UE), cifratura, accessi per ruolo, separazione tra aziende, cosa succede in caso di violazione | BETA31 |
| **Cosa include il piano Free** | Funzioni incluse, quantità, cosa è "In arrivo", cosa succede ai limiti, promessa di preavviso | BETA42, BETA59 |
| **Domande frequenti** | Costi, limiti, dati, AI, esportazione, cancellazione, assistenza | BETA60 |
| **Novità e stato del servizio** | Elenco delle modifiche, lavori in corso, interruzioni | BETA24, BETA26 |
| **Accessibilità** ⚖️ | Verificare se la dichiarazione di accessibilità è dovuta (European Accessibility Act, esenzioni per le microimprese) e in ogni caso indicare come segnalare problemi | BETA61 |

**Dove sono le pagine e come si aggiornano** (03/12/2026, Infrastructure_Dev: valgono uguali in tutti i rami)
- **Rotte**: `/legal` (elenco di tutti i documenti) e `/legal/<id>` (una pagina), pubbliche anche dopo il login (non hanno la guardia dello showcase). Id: `about`, `contact`, `privacy`, `cookies`, `terms`, `dpa`, `subprocessors`, `ai`, `retention`, `rights`, `employeeNotice`, `security`, `freePlan`, `faq`, `accessibility`. Una sola pagina Angular (`legal-page`) le mostra tutte.
- **Testi**: in `nvxapp.client/src/assets/legal/it.json` e `en.json` (chiave = id), caricati solo quando si apre una pagina legale. Scelta motivata: testi lunghi, rivedibili da un consulente senza toccare l'interfaccia, senza appesantire il caricamento delle traduzioni dell'app. Struttura: `intro` e `sections` (titolo, paragrafi, elenco, tabella, blocco `limits`); nei testi, `{promotore}`, `{email}`, `{pec}`, `{indirizzo}`, `{dataInizio}`, `{servizio}` e i limiti del Free (`{domandeAI}`, ...) sono segnaposto, e `[testo](/legal/id)` è un collegamento. I titoli (piè di pagina, menu, elenco) sono nelle traduzioni `legal.pages.<id>`.
- **Versione e data**: in un solo punto, `nvxapp.client/src/nvx/Utility/infrastructure/legal-documents.ts` (`LEGAL_VERSION`, `LEGAL_UPDATED`, oppure versione/data propria di un documento); compaiono in testa a ogni pagina. Lo stesso file elenca i documenti e dice quali mostrano l'avviso "testo in revisione" (`review`, tolto con `LEGAL_SHOW_REVIEW_NOTICE = false` dopo la verifica del consulente).
- **Dati del promotore**: colonne di `BaseConfiguration` (nome, nome del servizio, email, PEC, indirizzo, data di inizio), modificabili dal SuperUser in `/superuser`, lette senza login da `BaseConfiguration/PublicInfoGet`. Campo vuoto = "in corso di definizione". Vedi ANALISI_INFRASTRUCTURE_LICENZE.md §5.3.
- **Limiti del Free**: letti senza login da `License/FreePlanLimitsGet` (valori `Licenze_*_Free`), mai scritti nei testi.
- **Collegamenti**: piè di pagina della vetrina (`app-showcase-footer`), registrazione (sotto la casella di accettazione: condizioni, informativa e DPA), app dopo il login (sezione Assistenza, voce "Informative e documenti legali").

## 10-quinquies. Cookie, archiviazione del browser e conferme sul trattamento (verifica del 03/12/2026)

**Cookie: nessuno.** Nel client non c'è `document.cookie` e il server non imposta cookie (niente autenticazione a cookie, sessioni o antiforgery); il token di accesso resta solo in memoria. Non ci sono statistiche, pixel pubblicitari, font esterni o reCAPTCHA (`index.html` non carica risorse esterne).

**Archiviazione del browser** (`localStorage` e IndexedDB), tutta tecnica o di preferenza:
- preferenze: lingua (`LanguageService`), tema (`ThemeService`), menu aperto o chiuso (`MenuLayoutService`), voce (`SpeechOutputService`, `SpeechService`), posizione del personaggio (`assistant-drag.ts`), periodo di elaborazione, vista delle attività CRM, parametri del controllo di gestione;
- funzionamento offline: coda delle timbrature, chiosco e postazione (`KioskOfflineService`, `TimbraturaOfflineService`, pagine kiosk e postazione), PIN offline (`OfflinePinService`), identità e codice del dispositivo (`OfflineStoreService`), dati delle presenze offline in IndexedDB (`presenze-offline-db.ts`);
- segno di accesso già effettuato (`AuthService`).

Secondo le linee guida del Garante sui cookie (2021) gli strumenti tecnici e di preferenza **non richiedono consenso**: **nessun banner**, basta descriverli nella sezione "Cookie e archiviazione del browser" dell'informativa (BETA12), segnalando che su un dispositivo condiviso (chiosco) i dati offline restano sul dispositivo. Il banner servirà solo se un domani si aggiungono statistiche o servizi di terze parti non tecnici.

**Servizi esterni chiamati dal browser**
- **OpenStreetMap**: la pagina della timbratura per sede (`timbratura-sede-page`) carica le mappe da `tile.openstreetmap.org` e ricava l'indirizzo dalle coordinate con Nominatim (`nominatim.openstreetmap.org`); il browser invia a quei server indirizzo IP e coordinate. Va indicato nell'informativa e tra i fornitori. Le regole d'uso di Nominatim e dei tile pubblici sono restrittive (da verificare per un servizio pubblico): valutare un fornitore dedicato o un'installazione propria.
- **Riconoscimento vocale del browser**: i comandi vocali e la chat vocale usano il riconoscimento del browser; in Chrome l'audio viene elaborato sui server di Google. Va spiegato nella pagina sull'AI e sulla voce (BETA56) e tra i fornitori.

**Conferme sul trattamento**

Oggi la registrazione dell'azienda ha la casella `AccettaCondizioni`, ma il server (`RegistrationService`) controlla solo che sia vera: **non salva data, versione né utente**. L'impostazione dell'accesso per gli assistenti AI esterni (MCP) ha già un avviso sulla riservatezza dei dati inviati al fornitore.

| Chi | Cosa conferma | Come |
|---|---|---|
| Azienda (chi si registra) | Condizioni d'uso, presa visione dell'informativa, DPA | Caselle separate alla registrazione; si salvano data, versione del documento e utente. Se un documento cambia versione, nuova accettazione al primo accesso dell'amministratore |
| Dipendenti e utenti | **Presa visione** dell'informativa dell'azienda (non consenso) | Al primo accesso si mostra l'informativa e si salva "letta il…"; si può riusare la presa visione del documentale |
| Chiunque, solo se ci sarà una newsletter | Consenso alle comunicazioni commerciali | Casella separata, non spuntata, facoltativa |

**Stato (03/12/2026, BETA64 e BETA65).** Tabella Public `LegalAcceptance` (utente, azienda se c'è, documento, tipo accettazione/presa visione, versione, data, IP), repository `ILegalAcceptanceRepository`, migration `LegalAcceptances` (anche cinque colonne su `CompanyRegistrationRequest` per ricordare cosa è stato accettato tra la richiesta e la conferma dell'email).
- **Versioni**: fonte unica il **server** (`LegalDocumentCatalog`, versione e data di condizioni d'uso, informativa privacy e DPA). Scelta motivata: il server non deve fidarsi di una versione mandata dal client e la versione di ciò che si accetta deve essere una sola. Il client legge le versioni da `LegalAcceptance/LegalVersionsGet` (anonimo) e le mostra in testa alle tre pagine (le altre pagine legali restano su `legal-documents.ts`); alla registrazione e all'accettazione rimanda la versione che ha mostrato, ma il server salva sempre la propria e rifiuta con un messaggio ("documenti aggiornati, ricarica") se non coincide. Per cambiare un documento: testo in `assets/legal/*.json` e versione/data nel catalogo.
- **Registrazione**: tre caselle separate (condizioni, informativa, DPA). Alla richiesta il server salva sulla richiesta data, IP e versioni; alla conferma dell'email le trasforma in accettazioni dell'utente PowerAdmin creato (per lo studio, del PowerAdmin dello studio, senza azienda). Se il salvataggio fallisce la registrazione resta valida e l'accettazione si chiede al primo accesso.
- **Per ruolo** (`LegalAcceptanceManager`, mai dal solo primo ruolo): `CompanyPowerAdmin` = accettazione di Condizioni e DPA **a nome dell'azienda** (basta che la faccia uno dei PowerAdmin: se un altro l'ha già fatta per la versione corrente non si richiede) più la presa visione personale dell'informativa; ogni altro utente di un'azienda (CompanyAdmin, User, anche insieme) = **presa visione** dell'informativa privacy, che non è un consenso; **SuperUser, centro, studio e utenti senza azienda: nessun blocco** (gestiscono il servizio o altre aziende e non sono dipendenti di un'azienda cliente, il blocco sarebbe privo di senso); durante l'**impersonificazione** non si chiede e non si salva niente a nome dell'utente impersonato (`UserLoad` calcola `LegalPending` solo con il proprio login e `LegalAcceptPut` rifiuta se la sessione non è quella del login). Le aziende già esistenti, create dai menu o prima di questa funzione, ricevono la richiesta al primo accesso.
- **Blocco**: `UserLoad` restituisce `legalPending`; `legalAcceptanceGuard` (applicata da `RouteService` a tutte le rotte, come la guardia delle voci di menu) porta alla pagina `/legalaccept` (un solo Conferma e un solo Annulla, che porta all'uscita; collegamenti ai testi) tutto ciò che non sia `/legal`, `/legalaccept`, `/login` e `/logout`. È un aiuto all'interfaccia: le API restano protette dai ruoli, non si bloccano sul server.
- Decisione aperta per l'utente: l'informativa mostrata agli utenti è quella di nvxapp (`/legal/privacy`); se si vuole che l'azienda carichi la propria informativa per i dipendenti serve una nuova funzione (BETA65 resta parziale). L'informativa privacy dovrebbe citare il salvataggio di data, versione e IP delle accettazioni (testo ⚖️, non modificato per non cambiarne la versione).

**Da evitare**: chiedere ai dipendenti il consenso per le presenze. Nel rapporto di lavoro il consenso non è considerato libero; la base giuridica è il contratto o l'obbligo di legge, indicata dall'azienda titolare. Ai dipendenti serve l'informativa, con la presa visione.

**Permessi del dispositivo**: posizione (timbratura per sede e con QR) e microfono (voce) li chiede il browser; prima della richiesta l'app mostra una breve spiegazione di cosa si usa e perché. Per la posizione vale l'avviso sui controlli a distanza (BETA63).

## 11. Decisioni aperte per l'utente

| # | Decisione | Proposta |
|---|---|---|
| D1 | Durata e numero di aziende della beta | 6 mesi, 3–10 aziende su invito |
| D2 | Dati reali subito o prima dati fittizi | Prima fittizi, reali dopo DPA firmato |
| D3 | Fornitore AI durante la beta | Fornitore con trattamento UE, oppure AI spenta con dati personali |
| D4 | Testi del sito (§4) | Riscrivere in chiave beta, togliere piani e prezzi |
| D5 | Chi redige privacy, DPA e condizioni | Consulente privacy/legale, partendo da modelli |
| D6 | Forma giuridica futura | Da decidere con il commercialista |
| D7 | Nome e marchio | Verifica di disponibilità prima del lancio |
| D8 | Beta su invito o piano Free aperto (§10-ter) | Prima la beta su invito (D1) con le aziende pilota, poi apertura del piano Free con i limiti del §10-ter; testi del sito (D4) riscritti di conseguenza |

## 12. Stato e checklist

| Area | Punti | Svolti |
|---|---|---|
| Decisioni e consulenze | BETA1–BETA5 | 0 |
| Testi del sito | BETA6–BETA10 | 0 |
| Privacy e documenti legali | BETA11–BETA20 | 5 |
| Identità e contatti | BETA21–BETA26 | 1 |
| Sicurezza | BETA27–BETA31 | 1 |
| Avvio della beta | BETA32–BETA36 | 0 |
| Fine del rodaggio | BETA37–BETA38 | 0 |
| Spunti da aNotepad (§10-bis) | BETA39–BETA42 | 2 |
| Offerta Free (§10-ter) | BETA43–BETA54 | 5 |
| Documentazione di contorno (§10-quater) | BETA55–BETA63 | 8 |
| Cookie e conferme sul trattamento (§10-quinquies) | BETA64–BETA69 | 2 |

### CHECKLIST

Decisioni e consulenze
- [ ] **BETA1** (Doc) Prendere le decisioni D1–D8 del §11 e riportarle qui.
- [ ] **BETA2** ⚖️ Incontro con il commercialista: beta gratuita senza partita IVA, limiti, forma futura.
- [ ] **BETA3** ⚖️ Incontro con un consulente privacy/legale: DPA, informative, condizioni d'uso, fornitori.
- [ ] **BETA4** Verifica disponibilità del nome "HR++" e del dominio (marchi UIBM/EUIPO).
- [ ] **BETA5** ⚖️ Valutare un'assicurazione di responsabilità civile/cyber prima dei dati reali.

Testi del sito (Infrastructure_Dev, `it.json`/`en.json` e vetrina)
- [ ] **BETA6** Sostituire "Prova gratis" con "Richiedi l'accesso alla beta".
- [ ] **BETA7** Togliere "Vedi i piani" e i riferimenti ai piani Pro, oppure la frase sui prezzi a fine beta.
- [ ] **BETA8** Verificare o riformulare "Completamente integrata con Claude, ChatGPT e Gemini".
- [ ] **BETA9** Nascondere listini e pagina prezzi durante la beta.
- [ ] **BETA10** Indicatore "Beta" visibile nel sito e nell'app.

Privacy e documenti legali
- [x] **BETA11** ⚖️ Informativa privacy del sito e dell'app (pagina pubblica, it/en). _(pagina creata, testo da far verificare al consulente, 03/12/2026: `/legal/privacy`)_
- [x] **BETA12** Verifica di cookie e archiviazione del browser; cookie policy e banner solo se servono. _(pagina `/legal/cookies` creata il 03/12/2026: nessun cookie, nessun banner; voci di localStorage e IndexedDB elencate come da §10-quinquies)_
- [x] **BETA13** ⚖️ Condizioni d'uso della beta (§6), accettate al primo accesso con data e versione salvate. _(pagina creata, testo da far verificare al consulente, 03/12/2026: `/legal/terms`; il salvataggio dell'accettazione con data e versione resta in BETA64)_
- [x] **BETA14** ⚖️ Modello di DPA (nomina a responsabile, art. 28) da far firmare a ogni azienda pilota. _(pagina creata, testo da far verificare al consulente, 03/12/2026: `/legal/dpa`; la versione da firmare si fornisce su richiesta, non esiste ancora come file)_
- [x] **BETA15** Elenco pubblico dei sub-responsabili (hosting, email, AI, backup). _(pagina `/legal/subprocessors` creata il 03/12/2026: hosting (fornitore da completare), Brevo, DeepSeek, OpenStreetMap, voce del browser; nessun backup esterno dichiarato)_
- [ ] **BETA16** Registro dei trattamenti come responsabile (art. 30 par. 2).
- [ ] **BETA17** Procedura scritta per le violazioni di dati.
- [ ] **BETA18** Scelta del fornitore AI per la beta (D3) e relativa configurazione.
- [ ] **BETA19** Esportazione completa dei dati di un'azienda (verificare cosa esiste e cosa manca).
- [ ] **BETA20** Procedura di cancellazione a fine beta o su richiesta (cancellazione fisica già presente: documentarla).

Identità e contatti
- [x] **BETA21** Pagina "Chi siamo" con promotore, storia e stato beta. _(pagina `/legal/about` creata il 03/12/2026; la motivazione del progetto è generica, da personalizzare)_
- [ ] **BETA22** Email sul dominio del sito ed eventuale PEC.
- [ ] **BETA23** Canale di assistenza (ticket) con tempi di risposta dichiarati.
- [ ] **BETA24** Pagina delle novità (changelog).
- [ ] **BETA25** Elenco dei lavori in corso / prossimi passi.
- [ ] **BETA26** Pagina di stato del servizio.

Sicurezza
- [ ] **BETA27** Chiudere i rilievi bloccanti di SICUREZZA prima dei dati reali.
- [ ] **BETA28** Login precompilato e utenti di prova disattivati in produzione.
- [ ] **BETA29** Verifica in due passaggi almeno per gli amministratori (verificare se esiste).
- [ ] **BETA30** Backup cifrati fuori dal VPS e prova di ripristino (PUBBLICAZIONE).
- [x] **BETA31** Pagina "Sicurezza e dati" in parole semplici. _(pagina creata, testo da far verificare al consulente, 03/12/2026: `/legal/security`; non promette backup)_

Avvio della beta
- [ ] **BETA32** Scelta delle aziende pilota e dei referenti.
- [ ] **BETA33** Avvio con dati fittizi, poi dati reali dopo DPA firmato (D2).
- [ ] **BETA34** Chiamata di avvio e verifiche mensili.
- [ ] **BETA35** Questionario a metà beta.
- [ ] **BETA36** Misure del rodaggio (uso, costi, richieste) raccolte ogni mese (§1).

Fine del rodaggio
- [ ] **BETA37** Questionario finale e decisione su prosecuzione, forma giuridica e prezzi.
- [ ] **BETA38** ⚖️ Documenti contrattuali definitivi e attivazione dei pagamenti solo dopo la forma giuridica.

Spunti da aNotepad (§10-bis)
- [ ] **BETA39** Azienda dimostrativa con dati fittizi, raggiungibile dal sito con "Prova la demo" (sola lettura o azzerata ogni notte).
- [x] **BETA40** Data di ultimo aggiornamento e versione in testa a privacy, condizioni della beta e DPA. _(03/12/2026: versione e data in testa a tutte le pagine legali, definite in un unico punto, `legal-documents.ts`)_
- [ ] **BETA41** Esportazione dei dati e richiesta di cancellazione completa fatte da sé dall'amministratore dell'azienda, nell'app.
- [x] **BETA42** Pagina "Cosa include la beta e cosa succede dopo". _(pagina `/legal/freePlan` creata il 03/12/2026 ("Cosa include il piano Free"): limiti letti dal server, promessa del preavviso di 90 giorni)_

Offerta Free (§10-ter)
- [ ] **BETA43** (Doc) Confermare l'offerta Free del §10-ter e la decisione D8.
- [x] **BETA44** Valori Free nei limiti delle licenze: utenti da 10 a 25, spazio da 1 GB a 250 MB, clienti 100 (`LicenseDefaults` e valori iniziali di `AppSetting`). Fatto il 03/12/2026 (migration `AddFreeLimits`, aggiorna i valori esistenti solo se ancora ai vecchi predefiniti); tutti i limiti sono parametri del SuperUser, vedi ANALISI_INFRASTRUCTURE_LICENZE.md §5.2.
- [ ] **BETA45** Limiti Free su dipendenti senza accesso (25), sedi (2), reparti (5) e una sola azienda per account (verificare cosa esiste già). Parziale (03/12/2026): fatti in Infrastructure parametri per livello (`Licenze_MaxSedi_*`, `Licenze_MaxReparti_*`, `Licenze_MaxDipendentiSenzaAccesso_*`), colonne su piano e abbonamento, forzatura Pro, pagine SuperUser, pagina legale del Free e i metodi `EnsureCanAddLocationAsync`, `EnsureCanAddDepartmentAsync`, `EnsureCanAddEmployeeWithoutAccessAsync` di `ILicenseGuard` (sedi, reparti e dipendenti si creano solo nei rami dei moduli, quindi non sono ancora applicati: restano da collegare `Az_SediService.AzSediPut` e `Az_SediRepartoService.Az_SediRepartoPut` in AttendanceTracking e `Hr_DipendenteService` in HumanResources, vedi ANALISI_INFRASTRUCTURE_LICENZE.md §5.5); resta anche "una sola azienda per account" (oggi un utente può avere più collegamenti `UserCompany`, nessun limite). Il 03/12/2026 i limiti su sedi e reparti sono collegati nelle Presenze (`Az_SediService`, `Az_SediRepartoService`) e quello sui dipendenti senza accesso nelle Risorse Umane (`Hr_DipendenteService`); resta aperto "una sola azienda per account".
- [x] **BETA46** Contatore mensile delle domande AI (100 per azienda), con avviso prima della fine della quota, messaggio al raggiungimento e risposte di lunghezza limitata. Fatto il 03/12/2026: contatore mensile per azienda (limite parametrico), avviso con 10 domande o meno e blocco con messaggio; contano anche riepilogo settimanale e risoluzione ticket (a limite raggiunto il riepilogo esce senza AI, il ticket resta agli operatori); risposte limitate a `MaxTokenRisposta` (Free 800 token, parametrico). Da provare in esecuzione; import ed export con AI stanno nei rami dei moduli.
- [x] **BETA47** Documentale Free: file al massimo di 5 MB e al massimo 3 versioni per documento. Fatto il 03/12/2026 nel Documentale (ramo DocumentManagement_Dev): `EnsureFileSizeAsync` prima di `ReserveAsync` in documento nuovo, nuova versione, invio multiplo e canale presa visione/firma; `EnsureCanAddVersionAsync` prima di ogni nuova versione (conta le versioni presenti). Oltre il limite nessuna cancellazione, si blocca solo l'aggiunta. Il client riceve `MaxFileMB` e `MaxVersioni` da `Doc_SetupGet`, mostra il limite e blocca i file troppo grandi prima dell'invio. Da provare nel browser con un'azienda Free.
- [x] **BETA48** Pulizia automatica degli export generati dopo 7 giorni. _(03/12/2026: parametro `Licenze_GiorniExport_*` per livello, Free 7, Standard 30, Pro 90; `JobFileCleanupService` ora notturno e per piano dell'azienda di chi ha lanciato il job, conservazione tecnica di 24 ore per chi non ha azienda; ANALISI_INFRASTRUCTURE_LICENZE.md §5.5; da provare su file veri)_
- [x] **BETA49** Email di notifica spente per il piano Free; restano solo conferma della registrazione, invito e recupero della password. Fatto il 03/12/2026 (parametro `EmailNotifiche` per piano; escluse le email delle notifiche e degli avvisi di spazio; le email dell'account, comprese scadenza licenza e pagamenti ai centri, partono sempre; l'invito via email non esiste ancora). Resta da valutare di nascondere l'opzione email nelle preferenze di notifica.
- [ ] **BETA50** Standard e Pro nascosti nel sito e nella sottoscrizione; lucchetto "In arrivo" sulle funzioni evolute, con il conteggio dei clic. Parziale (03/12/2026): fatta la parte Standard e Pro nascosti, con la configurazione di base del SuperUser "Solo Free" (sito, registrazione, sottoscrizione e gestione licenze, controlli anche sul server; vedi ANALISI_INFRASTRUCTURE_LICENZE.md §5.3); resta il lucchetto "In arrivo" con il conteggio dei clic.
- [ ] **BETA51** Pagina prezzi con il solo piano Free: togliere "piani superiori", "30 giorni gratis" e la frase sui backup giornalieri. Parziale (03/12/2026): con "Solo Free" la pagina Piani mostra solo il Free, senza "risparmi fino al…" e senza "Compreso in tutti i piani" (dove stava la frase sui backup), la registrazione senza "30 giorni gratis" e "nessuna carta di credito", la home senza il richiamo ai piani Pro; resta da verificare nel browser e, per i testi dei rami, la risposta "Serve una carta di credito?" del ramo Infrastructure (cita il piano superiore).
- [ ] **BETA52** Tetto di spesa mensile sull'account del fornitore AI, con AI fermata per i piani Free al raggiungimento.
- [x] **BETA53** Avviso al gestore con il disco oltre l'80% e interruttore per chiudere le nuove iscrizioni Free. _(03/12/2026: job ogni 30 minuti che misura il volume dei file e degli export e manda una notifica nell'app ai SuperUser, una sola volta per superamento, soglia in `BaseConfiguration` predefinita 80; interruttore `FreeSignupsClosed` in `/superuser`, la registrazione rifiuta lato server e la pagina mostra un messaggio; ANALISI_INFRASTRUCTURE_LICENZE.md §5.5; da provare in esecuzione)_
- [ ] **BETA54** Copia di sicurezza interna dell'intero server, non promessa ai clienti Free.

Documentazione di contorno (§10-quater)
- [x] **BETA55** Pagina "Contatti e note legali" con recapiti del promotore e spiegazione del servizio gratuito senza partita IVA. _(pagina `/legal/contact` creata il 03/12/2026; dati del promotore parametrici)_
- [x] **BETA56** ⚖️ Pagina "Come usiamo l'intelligenza artificiale": l'AI interpreta solo i testi, dati inviati, fornitore e paese, niente addestramento (verificato sui termini del fornitore), come spegnerla, limiti del Free. _(pagina creata, testo da far verificare al consulente, 03/12/2026: `/legal/ai`; resta da verificare sui termini di DeepSeek se i testi servono per l'addestramento (oggi non garantito))_
- [x] **BETA57** Pagina "Conservazione e cancellazione dei dati". _(pagina `/legal/retention` creata il 03/12/2026: cancellazione fisica, registro della cancellazione, nessuna promessa di backup)_
- [x] **BETA58** Pagina "Diritti dei dipendenti e degli interessati". _(pagina `/legal/rights` creata il 03/12/2026)_
- [x] **BETA59** Pagina o sezione sui limiti del piano Free e su cosa succede quando si raggiungono. _(pagina `/legal/freePlan` creata il 03/12/2026: limiti letti dal server (`FreePlanLimitsGet`), cosa succede al limite)_
- [x] **BETA60** Pagina "Domande frequenti". _(pagina `/legal/faq` creata il 03/12/2026)_
- [ ] **BETA61** ⚖️ Verifica dell'obbligo di dichiarazione di accessibilità e modo per segnalare problemi. _(pagina `/legal/accessibility` creata il 03/12/2026 con il modo per segnalare i problemi; la verifica dell'obbligo di dichiarazione resta ⚖️ da fare)_
- [x] **BETA62** Piè di pagina del sito e dell'app con i collegamenti a tutte le pagine di contorno, anche nella pagina di registrazione. _(03/12/2026: piè di pagina della vetrina (`app-showcase-footer`) con tutti i collegamenti; nella registrazione sotto la casella di accettazione; nell'app voce "Informative e documenti legali" della sezione Assistenza)_
- [x] **BETA63** ⚖️ Modello di informativa per i dipendenti, con l'avviso sui controlli a distanza (art. 4 dello Statuto dei lavoratori). _(pagina creata, testo da far verificare al consulente, 03/12/2026: `/legal/employeeNotice`, con l'avviso sull'art. 4 dello Statuto dei lavoratori)_

Cookie e conferme sul trattamento (§10-quinquies)
- [x] **BETA64** Salvataggio dell'accettazione di condizioni, informativa e DPA alla registrazione (data, versione, utente), con nuova accettazione quando la versione cambia. _(03/12/2026: tabella `LegalAcceptance` (migration `LegalAcceptances`), tre caselle separate alla registrazione, versioni decise dal server (`LegalDocumentCatalog`) e confrontate con quelle mostrate, accettazione salvata alla conferma per l'amministratore creato; nuova accettazione al primo accesso del CompanyPowerAdmin se cambia una versione; vedi §10-quinquies; da provare in esecuzione)_
- [ ] **BETA65** Presa visione dell'informativa dell'azienda al primo accesso di ogni utente, con data salvata. Parziale (03/12/2026): fatta la presa visione dell'**informativa privacy di nvxapp** (`/legal/privacy`) al primo accesso di ogni utente di un'azienda, con utente, data, versione e IP salvati e nuova richiesta se la versione cambia; non esiste ancora un'informativa propria di ogni azienda per i suoi dipendenti (oggi solo il modello `/legal/employeeNotice` da adattare e consegnare fuori dall'app), quindi la voce resta aperta finché non si decide se e come l'azienda carica la propria.
- [ ] **BETA66** OpenStreetMap (mappe e Nominatim) nell'informativa e tra i fornitori; verifica delle regole d'uso o scelta di un'alternativa. _(dichiarato il 03/12/2026 in `/legal/subprocessors`, `/legal/privacy` e `/legal/cookies`; resta la verifica delle regole d'uso di tile e Nominatim)_
- [x] **BETA67** Riconoscimento vocale del browser (Google in Chrome) spiegato nella pagina sull'AI e sulla voce e tra i fornitori. _(03/12/2026: spiegato in `/legal/ai`, `/legal/subprocessors` e `/legal/privacy`)_
- [ ] **BETA68** Spiegazione nell'app prima della richiesta dei permessi di posizione e microfono.
- [ ] **BETA69** Casella separata e facoltativa per le comunicazioni commerciali, solo se ci sarà una newsletter.
