# ANALISI_ATTENDANCETRACKING_NOTE_SPESE_OFFLINE

Note spese **senza rete**: il dipendente compila la nota (descrizione, spese, giustificativi in foto o PDF) anche aprendo l'app senza rete; la nota resta sul dispositivo, legata a lui, e parte da sola al ritorno della rete, anche senza rifare il login, con la credenziale offline comune. Il server rifà gli stessi controlli della richiesta online.

Stato: **implementata** (28/11/2026), da provare nel browser (§8). Sta sopra la parte comune di Infrastructure (`ANALISI_INFRASTRUCTURE_OFFLINE.md`) e affianca `ANALISI_ATTENDANCETRACKING_TIMBRATURA_OFFLINE.md` (timbrature, stessi principi: coda legata all'utente, id univoco anti-doppione, copia locale dei dati con scadenza a 7 giorni).

---

## 1. Situazione attuale (prima)

| # | Limite | Effetto |
|---|---|---|
| L1 | La pagina `nota-spesa-request-user-page` carica tipi di spesa (`Par_TipoSpesa/GetAll`) e autovetture (`Dip_RapportoAutovetture/GetAll4User`) dal server | Senza rete la pagina non si compila |
| L2 | L'invio è `Dip_GG_Richiesta/Send` (tipo `NotaSpesa`) con spese e allegati in base64 nel corpo | Senza rete l'invio fallisce e la nota compilata si perde |
| L3 | L'app non si apre senza rete e senza login | Risolto dalla parte comune (service worker, credenziale del dispositivo, pagina «Lavoro senza rete») |
| L4 | `Dip_GG_Richiesta` sta nello schema Common (Infrastructure) | Per l'anti-doppione non si può aggiungere una colonna alla richiesta su questo ramo |

---

## 2. Soluzione

### 2.1 Pagina utilizzabile senza rete
- Stessa pagina e stesso modulo dell'uso normale, raggiungibili anche da `/notaspesarequestoffline` (rotta protetta dal meccanismo comune `offlineOr` + `consentiOffline`, come per le timbrature): voce **Nota spese** della pagina comune «Lavoro senza rete».
- Si lavora con la **copia locale** dei dati di supporto (`PresenzeOfflineDatiService`) quando manca il login o la rete: tipi di spesa e autovetture dell'azienda e del dipendente, scaricati a ogni collegamento (dopo il login, al ritorno della rete, all'apertura delle pagine) con la data; **validità 7 giorni**; la copia è di un solo utente e si cancella quando ne lavora un altro. Senza copia valida non si può compilare (mancano i tipi di spesa): la pagina lo dice.
- Con il login e la rete la pagina funziona come prima; se il server non risponde (errore di rete) la nota va in coda invece di perdersi. Le note già inviate si modificano solo con la rete.

### 2.2 Coda: dove e come
- **IndexedDB** (`nvx-presenze-offline`, archivio `noteSpese`, `PresenzeOfflineDb`): gli allegati non stanno nel `localStorage` (circa 5 MB per sito, contro 15 MB di allegati ammessi a nota). Ogni elemento contiene il corpo della nota (`Dip_GG_Richiesta_Body_NotaSpesa`: descrizione, spese, allegati con il contenuto in base64), l'utente (`idUtente`), l'id del dispositivo, l'ora, il totale, il numero di spese, i byte degli allegati, lo stato.
- **Limiti**: gli stessi dell'online, già controllati dalla pagina prima del salvataggio: 5 MB per allegato, 10 per spesa, 15 MB per nota, tipi PDF / JPEG / PNG / WebP / HEIC / HEIF. Il contenuto resta in base64 (circa un terzo in più): una nota da 15 MB pesa circa 20 MB nell'archivio; le code di più note si sommano ma il browser concede di norma centinaia di MB.
- **Salvataggio che non riesce** (archivio non disponibile, spazio esaurito, navigazione privata): la nota **non** è salvata, l'utente lo vede con un avviso e il modulo resta com'è (nessun dato perso).
- **Legata all'utente**: si inviano solo le note dell'utente collegato o della credenziale del dispositivo; quelle di un altro utente restano e l'elenco di stato mostra solo il loro numero («verranno inviate al suo prossimo collegamento»).
- **Stato visibile**: componente `app-presenze-offline-stato` in fondo alla pagina: in coda, inviata (visibile 7 giorni, gli allegati si cancellano subito dopo l'invio), scartata con il motivo del server; azioni: riprova (scartata), togli.

### 2.3 Invio al ritorno della rete
- **Con la credenziale** (nessun login): inviatore `at.noteSpese` registrato nel registro comune, API `Dip_GG_NotaSpesaOffline/Invia` con `[OfflineDeviceOnly]` (intestazione `X-Offline-Credential`). **Con il login** (se c'è la sessione): `Dip_GG_NotaSpesaOffline/InviaConSessione` (`[Authorize]`), stesso servizio.
- In ordine di compilazione; si ferma al primo errore di rete, 401 o 429 (restano in coda e si riprova); una risposta di rifiuto (`success = false`) segna la nota come **scartata** con il motivo e **non** la riprova da sola.

### 2.4 Controlli all'invio (server)
Il servizio (`Dip_GG_NotaSpesaOfflineService`) non duplica nessuna regola: costruisce la richiesta e la passa a `Dip_GG_RichiestaService.Send` (non come sotto processo: restano attivi i controlli del client, le notifiche e il ciclo di approvazione). Quindi, come online: rapporto di lavoro del dipendente, giorni dentro il rapporto, almeno una spesa, importi positivi, tipo di spesa dell'azienda (un tipo cancellato nel frattempo → scartata con il motivo), rimborsi km ricalcolati con l'autovettura del rapporto, descrizioni e allegati per tipo e dimensione, periodo ricalcolato dalle spese. Utente e azienda sono quelli della credenziale.

### 2.5 Doppioni
- Ogni nota in coda ha un **id univoco generato dal dispositivo**. Tabella AT `Dip_GG_RichiestaOffline` (id del dispositivo con indice univoco, utente, richiesta creata, ora di ricezione): la richiesta comune (schema Common) non si tocca.
- L'id si **prenota prima** di creare la nota e **viaggia dentro la nota**: `Dip_GG_Richiesta_Body_NotaSpesa.IdDispositivo` resta nel riepilogo (`Dati`) salvato nella richiesta, quindi la nota è sempre rintracciabile per id e utente (`TrovaRichiesta`), anche se la prenotazione è persa o il collegamento non è stato scritto.
- A **ogni tentativo** si cerca prima una nota già creata con quell'id (prenotazione collegata o ricerca nel riepilogo): se c'è, `Duplicato = true`, nessuna seconda nota (e la prenotazione si ricollega). Se `Send` va in errore o restituisce esito negativo, si cerca di nuovo la nota: se è stata salvata si considera inviata, se non esiste la prenotazione si toglie e l'invio si può ripetere.
- Prenotazione senza nota: un altro invio è in corso, risposta `InCorso = true` (non scartata, il client riprova); solo oltre 30 minuti (nessun invio dura tanto) la prenotazione si riprende. Rischio residuo teorico: un invio durato più di 30 minuti. Due invii contemporanei: vince l'indice univoco. Un id già usato da un altro utente è rifiutato.

---

## 3. Sicurezza
- La credenziale permette di inviare **solo** note spese dell'utente a cui appartiene (e timbrature, vedi l'altra analisi); nessuna lettura, nessun'altra API; il JWT su `Invia` non vale.
- Il corpo con gli allegati è `[LogSensitive]`: mai nei log.
- Sul dispositivo la nota (con i giustificativi) sta in IndexedDB senza cifratura, come ogni dato del browser: chi accede al browser può leggerla. Si cancellano gli allegati a invio riuscito; le note scartate restano finché l'utente non le toglie o per 7 giorni.
- I dati di supporto sul dispositivo sono solo dell'utente (tipi di spesa dell'azienda e sue autovetture).

---

## 4. Impatti
| Area | Impatto |
|---|---|
| Server (Presenze) | `Dip_GG_NotaSpesaOfflineService` + controller `Dip_GG_NotaSpesaOffline` (`Invia`, `InviaConSessione`), tabella `Dip_GG_RichiestaOffline` (migration `AttendanceTracking_OfflineTimbratureNoteSpese`, la stessa delle timbrature), messaggi resx it/en |
| Client (Presenze) | `NotaSpesaOfflineService`, `PresenzeOfflineDb`, pagina di inserimento con copia locale e coda, componente di stato, azione e inviatore nel registro offline comune |
| Parte comune | nessuna modifica di contratto (vedi i punti aperti dell'altra analisi per la guardia delle rotte) |
| Manuali | `attendance.it/en.md`: sezione note spese e FAQ |

---

## 5. Decisioni

| # | Decisione | Scelta |
|---|---|---|
| NS-D1 | Dove salvare gli allegati | IndexedDB (la nota intera, con gli allegati in base64), non `localStorage` |
| NS-D2 | Limiti degli allegati offline | Quelli online (5 MB / 10 per spesa / 15 MB a nota); salvataggio fallito = nota non salvata e avviso |
| NS-D3 | Anti-doppione | Tabella AT `Dip_GG_RichiestaOffline` con prenotazione dell'id prima della creazione, più l'id nel riepilogo della nota per ritrovarla a ogni tentativo |
| NS-D4 | Copia locale | Quella delle timbrature (7 giorni, un solo utente); senza copia valida non si compila |
| NS-D5 | Modifica di una nota già inviata | Solo con la rete (resta com'è) |
| NS-D6 | Nota scartata | Resta visibile con il motivo, «riprova» manuale; non si ripete da sola |
| NS-D7 | Cifratura delle note sul dispositivo | No (come per ogni dato del browser) |

---

## 6. Punti aperti
- ~~Non c'è un limite complessivo della coda; valutare `navigator.storage.persist()`~~ — **fatto il 28/11/2026 (NS.12)**: `PresenzeOfflineDb.richiediPersistenza()` chiama `navigator.storage.persist()` (se non è già concesso) all'apertura dell'archivio e a ogni accodamento di nota, di timbratura e di timbratura del kiosk; vale per tutto l'archivio del sito (IndexedDB e `localStorage`), quindi copre anche le code delle timbrature e del kiosk. Il browser può rifiutare (o chiedere il permesso all'utente): si lavora lo stesso. Limite complessivo della coda delle note spese (di tutti gli utenti del dispositivo, solo le note ancora in attesa): **20 note** e **100 MB** di allegati (`NotaSpesaOfflineService.MaxNote` / `MaxMb`), più il controllo dello spazio libero stimato dal browser (`navigator.storage.estimate()`, allegati in base64 ≈ 1,4 volte il peso). Oltre, la nota **non si salva**, il modulo resta com'è e un messaggio dice quale limite è stato superato (it/en: `notaCodaPiena`, `notaCodaPesante`, `notaSpazio`); le note inviate o scartate non contano (gli allegati delle inviate sono già cancellati).
- Il limite di dimensione della richiesta del server (Kestrel, default 30 MB) vale anche per l'invio offline: una nota da 15 MB di allegati in base64 sta dentro.

---

## 7. Checklist

- [x] `NS.1` Analisi (questo documento)
- [x] `NS.2` Archivio IndexedDB (`PresenzeOfflineDb`) e coda delle note (`NotaSpesaOfflineService`) legata all'utente, con stato inCoda / inviata / scartata
- [x] `NS.3` Copia locale di tipi di spesa e autovetture (`PresenzeOfflineDatiService`), scadenza 7 giorni, cancellazione al cambio utente
- [x] `NS.4` Pagina di inserimento utilizzabile senza rete (copia locale, salvataggio in coda, avviso se non salvata) e rotta `/notaspesarequestoffline`
- [x] `NS.5` Server: `Dip_GG_NotaSpesaOffline/Invia` (`[OfflineDeviceOnly]`) e `InviaConSessione`, stessi controlli di `Send`
- [x] `NS.6` Anti-doppione con id del dispositivo (`Dip_GG_RichiestaOffline`, migration)
- [x] `NS.7` Azione «Nota spese» e inviatore nel registro offline comune
- [x] `NS.8` Stato visibile: in coda, inviate, scartate con il motivo, elementi di altri utenti non inviati
- [x] `NS.9` Testi it/en (transloco e resx) e manuale (`attendance.it/en.md`)
- [x] `NS.10` Build server e client (sviluppo e produzione), `has-pending-model-changes` pulito
- [x] `NS.11` Prova nel browser (modalità aereo, foto come allegato, ritorno della rete senza login, doppio invio, tipo di spesa cancellato nel frattempo, altro utente sullo stesso dispositivo, credenziale revocata) e su database reale — 28/11/2026: provato su copia del DB di sviluppo con Chrome headless e service worker, tutti gli scenari ok (non provati: telefono vero, GPS reale, tipo di spesa cancellato nel frattempo; allegato iniettato dallo strumento di prova)
- [x] `NS.12` `navigator.storage.persist()` e limite complessivo della coda (§6) — fatto il 28/11/2026: persistenza richiesta al primo uso dell'archivio e a ogni accodamento; limite di 20 note e 100 MB di allegati più controllo dello spazio, con messaggio chiaro (it/en); non provato nel browser (build server e client sviluppo/produzione pulite)
