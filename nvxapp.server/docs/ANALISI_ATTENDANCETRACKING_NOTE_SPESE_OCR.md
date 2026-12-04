# Lettura automatica di scontrini e fatture nella nota spese — analisi

Ramo **AttendanceTracking** (lettura, pagina della nota spese) con una parte nel ramo **Infrastructure** (modello per le
immagini, informativa). Collegati: `ANALISI_ATTENDANCETRACKING_NOTE_SPESE_OFFLINE.md` (note spese senza rete),
`ANALISI_INFRASTRUCTURE_LICENZE.md` §5.2 (limite mensile di domande AI), pagine legali `ai`, `subprocessors`, `employeeNotice`.

---

## 1. Obiettivo

Chi compila una nota spese allega lo scontrino o la fattura e scrive a mano data, tipo di spesa, importo e descrizione.
Con la lettura automatica l'app **legge il documento allegato e precompila i campi**; l'utente controlla, corregge se serve
e invia (la conferma resta sempre sua, come oggi).

## 2. Situazione attuale

| Area | Cosa c'è |
|---|---|
| Nota spese | `Dip_GG_NotaSpesa` (data, tipo, importo, descrizione, km) con `Dip_GG_NotaSpesa_Allegato` (PDF e immagini, 5 MB, 10 per spesa, 15 MB per richiesta); pagina `nota-spesa-request-user-page`; invio come richiesta `NotaSpesa`; anche senza rete (coda sul dispositivo) |
| AI con immagini | `LlmClient.CompleteJsonAsync(..., LlmImage)`: con un'immagine usa il fornitore `AI:VisionLLM` (vuoto = `AI:UseLLM`) e il suo `AI:<provider>:VisionModel`; senza modello con visione `LlmVisionUnavailableException`. Già usato dall'importazione dei dipendenti da foto |
| Testo dai file | `ImportFileText`: riconosce le immagini (JPEG, PNG, WEBP, GIF) ed estrae il testo dai PDF |
| Limiti | ogni richiesta al fornitore conta una domanda nel limite mensile dell'azienda (`IAiQuotaService`) |
| Informativa | pagine `ai` (cosa va al fornitore AI), `subprocessors` (DeepSeek), `employeeNotice` (testo per i dipendenti) |

## 3. Decisioni

| # | Decisione | Motivo |
|---|---|---|
| D1 | **Fornitore: l'aggancio esistente** (`AI:VisionLLM` + `VisionModel`, compatibile OpenAI), oggi DeepSeek con `deepseek-flash`; `AI:VisionLLM` impostato esplicitamente | scelta dell'utente (04/12/2026): nessun fornitore nuovo da gestire; si cambia da configurazione |
| D2 | **Fatture elettroniche XML (FatturaPA)**: lette **direttamente** dal file, senza AI | dati certi, gratis, nessun invio a terzi |
| D3 | **Immagini** (foto dello scontrino): lette dal modello con visione | il caso principale |
| D4 | **PDF**: si estrae il testo (`ImportFileText`) e lo si passa al modello; PDF senza testo (scansioni) → messaggio "documento non leggibile, inserisci i dati a mano" | i modelli compatibili OpenAI non leggono i PDF come immagine |
| D5 | HEIC/HEIF (foto iPhone): si allegano come oggi ma non si leggono (i modelli non li accettano); il telefono di solito converte già in JPEG | |
| D6 | **Mai salvataggio automatico**: il risultato riempie i campi della spesa, l'utente controlla e invia | l'AI può sbagliare |
| D7 | Lettura **automatica** al primo allegato di una spesa ancora vuota (importo non inserito) + pulsante **"Leggi"** su ogni allegato per rileggere | comodo senza sorprese: non sovrascrive ciò che l'utente ha già scritto |
| D8 | Campi riempiti: data, importo totale, descrizione (esercente e cosa), tipo di spesa scelto **solo tra quelli dell'azienda** (nessuno se incerto). Non si tocca il rimborso km | |
| D9 | Controlli sul risultato: data valida e non futura (oltre oggi) né più vecchia di 2 anni, importo > 0 e < 100.000, tipo di spesa esistente; altrimenti il campo resta vuoto | anti-errore |
| D10 | Ogni lettura con AI conta **una domanda** nel limite mensile dell'azienda; l'XML no | come le altre funzioni AI |
| D11 | Senza rete la lettura non c'è (si compila a mano); il documento resta allegato | la nota offline funziona come prima |
| D12 | **Informativa**: pagina AI (nuova funzione e dati inviati), sub-responsabili (DeepSeek riceve anche le immagini degli scontrini), testo per i dipendenti (lettura automatica delle note spese) | trasparenza GDPR e AI Act |
| D13 | Allegati: si accettano anche gli **XML** delle fatture elettroniche (`application/xml`, `text/xml`) | per D2 |

## 4. Flusso

1. L'utente allega un documento a una spesa (foto, PDF o XML).
2. Se la spesa non ha ancora l'importo, il client chiama `Dip_GG_NotaSpesa/LeggiDocumento` con il file.
3. Il server:
   - XML FatturaPA → data (`DatiGeneraliDocumento/Data`), importo (`ImportoTotaleDocumento`, altrimenti somma di imponibile e
     imposta dei `DatiRiepilogo`), fornitore (`CedentePrestatore`), numero, prima riga del dettaglio;
   - immagine → `LlmClient` con l'immagine e lo schema JSON della risposta;
   - PDF → testo del PDF a `LlmClient`;
   - controlla il risultato (D9) e restituisce i campi letti con la fonte (`xml` o `ai`).
4. Il client riempie i campi vuoti (data: anche se è quella di oggi messa in automatico), avvisa "Dati letti dal documento:
   controllali" e lascia tutto modificabile. Con "Leggi" sull'allegato sovrascrive tutti i campi letti.

## 5. Risposta del modello

Schema JSON: `data` (aaaa-mm-gg), `importoTotale` (numero), `valuta`, `esercente`, `partitaIva`, `numeroDocumento`,
`descrizione` (breve), `idTipoSpesa` (uno degli id dei tipi di spesa dell'azienda, passati nel prompt, o null).
Nel prompt: data di oggi, elenco dei tipi di spesa (id e descrizione), regole (totale pagato, non il subtotale; data del
documento, non l'ora; null se un dato non c'è).

## 6. Errori per l'utente

| Caso | Messaggio |
|---|---|
| Nessun modello con visione configurato | le foto non si possono leggere: inserisci i dati a mano |
| Limite mensile di domande AI raggiunto | messaggio del limite (come la chat) |
| Assistente occupato / tempo scaduto | riprova tra poco |
| PDF senza testo, formato non leggibile | documento non leggibile: inserisci i dati a mano |
| Nessun dato trovato | nessun dato riconosciuto nel documento |

## 7. Widget "Spesa veloce"

Widget della dashboard (`attendance.quickExpense`, ruolo User come la voce "Richiesta rimborso"): una nota spese con **una sola
spesa** in tre passi: foto o file dello scontrino (sul telefono fotocamera, galleria o file), lettura automatica che riempie
data, tipo, importo e descrizione, controllo e **Invia** (stessa richiesta della pagina, con il documento allegato).
Per piu' spese, rimborsi km o lavoro senza rete il link porta alla pagina "Richiesta rimborso".

**Aggiornamento (04/12/2026, richiesta dell'utente)**: il widget, nello stile di quello delle richieste, mostra **un solo contatore**, il **totale delle spese del mese** (stessa struttura e taglia S del widget delle richieste): **verde** se sono tutte approvate, **rosso** se nessuna e' approvata, **giallo** se in parte (`Dip_GG_NotaSpesa/Mese4Widget`, escluse annullate e rifiutate); un clic apre la **finestra** di acquisizione, nel formato standard dei dialog (**Invia** e **Annulla** nella barra in basso)
(`QuickExpenseDialogComponent`) con i campi e l'invio. Nella pagina "Richiesta rimborso" il bottone **Acquisisci scontrino o fattura**
aggiunge una spesa (o usa quella ancora vuota) con il documento allegato e i dati letti.

## 8. Checklist

- [x] 1. Analisi (questo documento)
- [x] 2. Infrastructure: `AI:VisionLLM` impostato esplicitamente (modello con visione), commento della configurazione
- [x] 3. Infrastructure: informativa — pagine `ai`, `subprocessors`, `employeeNotice` (it/en), versione e data
- [x] 4. Server: `LeggiDocumento` (XML FatturaPA, immagine con il modello, PDF come testo), controlli D9, quota D10, messaggi
- [x] 5. Server: allegati XML ammessi (D13)
- [x] 6. Client: lettura automatica al primo allegato di una spesa senza importo, pulsante "Leggi" sull'allegato, avviso, testi it/en
- [x] 9. Widget "Spesa veloce" nella dashboard (§7): bottone che apre la finestra di acquisizione
- [x] 10. Pagina "Richiesta rimborso": bottone Acquisisci scontrino o fattura (nuova spesa con i dati letti)
- [ ] 7. Prova con scontrini veri (foto da telefono, termici sbiaditi, PDF, XML di una fattura) e con la chiave del fornitore configurata
- [ ] 8. Verifica del consulente privacy sui testi aggiornati dell'informativa
