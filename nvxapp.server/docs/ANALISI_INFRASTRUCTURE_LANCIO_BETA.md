# Analisi: lancio in beta gratuita e affidabilità senza partita IVA

> Analisi del 02/12/2026, branch `Infrastructure_Dev` (worktree `wt_pubblicazione`, ramo `Infrastructure_Dev_pubblicazione`). **Solo documento.**
>
> Domanda dell'utente: mettere online il sito senza avere ancora una partita IVA (quindi senza poter fatturare né incassare), con un periodo di rodaggio per saggiare le potenzialità dell'iniziativa, e risultare comunque affidabile.
>
> **Avvertenza**: queste sono indicazioni organizzative, non una consulenza fiscale o legale. I punti segnati ⚖️ vanno confermati da un commercialista (fisco, forma giuridica) e da un consulente privacy/legale (GDPR, condizioni d'uso).
>
> Documenti collegati: `ANALISI_INFRASTRUCTURE_PUBBLICAZIONE.md` (VPS, ambienti, backup, sicurezza del server, di seguito **PUBBLICAZIONE**), `ANALISI_INFRASTRUCTURE_SICUREZZA.md` (rilievi `SIC-xx`, di seguito **SICUREZZA**), `ANALISI_INFRASTRUCTURE_DOCKER.md`.

**Stato al 02/12/2026: 0 punti su 42 svolti.** Tabella di stato e checklist in fondo (§12).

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

## 12. Stato e checklist

| Area | Punti | Svolti |
|---|---|---|
| Decisioni e consulenze | BETA1–BETA5 | 0 |
| Testi del sito | BETA6–BETA10 | 0 |
| Privacy e documenti legali | BETA11–BETA20 | 0 |
| Identità e contatti | BETA21–BETA26 | 0 |
| Sicurezza | BETA27–BETA31 | 0 |
| Avvio della beta | BETA32–BETA36 | 0 |
| Fine del rodaggio | BETA37–BETA38 | 0 |
| Spunti da aNotepad (§10-bis) | BETA39–BETA42 | 0 |

### CHECKLIST

Decisioni e consulenze
- [ ] **BETA1** (Doc) Prendere le decisioni D1–D7 del §11 e riportarle qui.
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
- [ ] **BETA11** ⚖️ Informativa privacy del sito e dell'app (pagina pubblica, it/en).
- [ ] **BETA12** Verifica di cookie e archiviazione del browser; cookie policy e banner solo se servono.
- [ ] **BETA13** ⚖️ Condizioni d'uso della beta (§6), accettate al primo accesso con data e versione salvate.
- [ ] **BETA14** ⚖️ Modello di DPA (nomina a responsabile, art. 28) da far firmare a ogni azienda pilota.
- [ ] **BETA15** Elenco pubblico dei sub-responsabili (hosting, email, AI, backup).
- [ ] **BETA16** Registro dei trattamenti come responsabile (art. 30 par. 2).
- [ ] **BETA17** Procedura scritta per le violazioni di dati.
- [ ] **BETA18** Scelta del fornitore AI per la beta (D3) e relativa configurazione.
- [ ] **BETA19** Esportazione completa dei dati di un'azienda (verificare cosa esiste e cosa manca).
- [ ] **BETA20** Procedura di cancellazione a fine beta o su richiesta (cancellazione fisica già presente: documentarla).

Identità e contatti
- [ ] **BETA21** Pagina "Chi siamo" con promotore, storia e stato beta.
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
- [ ] **BETA31** Pagina "Sicurezza e dati" in parole semplici.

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
- [ ] **BETA40** Data di ultimo aggiornamento e versione in testa a privacy, condizioni della beta e DPA.
- [ ] **BETA41** Esportazione dei dati e richiesta di cancellazione completa fatte da sé dall'amministratore dell'azienda, nell'app.
- [ ] **BETA42** Pagina "Cosa include la beta e cosa succede dopo".
