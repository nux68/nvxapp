# ANALISI_ATTENDANCETRACKING_TIMBRATURA_OFFLINE

Timbratura **senza rete** anche quando l'app non è già aperta e collegata: app apribile offline, identità del dipendente sul dispositivo, dati di supporto (attività, sedi, regole) salvati in locale e verifica completa del server all'invio.

Stato: **analisi** (27/11/2026). Nessuna implementazione ancora. Completa `ANALISI_ATTENDANCETRACKING_TIMBRATURA.md` §4.4.

---

## 1. Situazione attuale

### 1.1 Cosa funziona
- Pagina **Timbratura in sede** (`/timbraturaqr`, `timbratura-qr-page`): se la chiamata `TimbraturaEvoluta/Stamp` fallisce per rete (o il browser è offline) la timbratura va in coda nel `localStorage` (`TimbraturaOfflineService`, chiave `nvx.timbrature.offline`) con l'ora del dispositivo.
- Invio della coda all'evento `online`, all'apertura della pagina e con «Invia ora», con `Offline = true` e `DataDispositivo`.
- Il server accetta l'ora del dispositivo se non è nel futuro (tolleranza 5 minuti) ed entro `Az_SediTimbratura.DifferitaMaxOre` (default 24, 0 = differite non accettate); la timbratura è marcata `Differita` in `Dip_GG_TimbraturaInfo` (con `DataDispositivo` e `DataRicezione`). Le rifiutate restano in elenco come scartate.

### 1.2 Limiti
| # | Limite | Effetto |
|---|---|---|
| L1 | **L'app non si apre senza rete**: nessun service worker, solo `manifest.webmanifest` | Telefono senza rete all'apertura = nessuna timbratura possibile |
| L2 | **Login solo in memoria**: il token di sessione è in `AuthService` (BehaviorSubject), non salvato | Chiusura dell'app, ricarica della pagina o scadenza (~20 minuti senza chiamate: `Jwt:ExpireMinutes` = 1200 sommato come secondi da `UtilToken`) = serve il login, quindi la rete |
| L3 | **Coda senza utente**: le timbrature in coda non ricordano a chi appartengono | Se al ritorno della rete fa il login un altro utente sullo stesso dispositivo, la coda parte **a nome suo** (difetto, vedi §3.1) |
| L4 | **Attività non disponibili offline**: `Opzioni` (reparto – attività della sede) richiede la rete | Senza rete la lista non compare e si timbra con l'attività di default (in pratica l'ultima usata), non sempre corretta |
| L5 | **QR offline**: il ticket di `Opzioni` vale 3 minuti; senza rete il QR non viene verificato al momento | Una timbratura accodata con un ticket scade prima dell'invio; il codice del QR va conservato per la verifica differita |
| L6 | **Solo Timbratura in sede**: la timbratura normale (`time-clock-user-page`, `Dip_GG_Timbratura/PrepareStamp` + `Stamp`) non ha coda offline | Chi usa la timbratura normale perde la timbratura se manca la rete |
| L7 | **Kiosk**: PIN e badge li verifica il server (`KioskIdentifica`/`KioskStamp`), il kiosk richiede la sessione di un amministratore | Kiosk inutilizzabile senza rete |

---

## 2. Obiettivo

1. Il dipendente apre l'app **anche senza rete** e trova una schermata «Timbra» con il suo nome.
2. Sceglie reparto e attività **come online** (dati salvati sul dispositivo all'ultimo collegamento).
3. La timbratura resta sul dispositivo con ora, posizione ed eventuale codice QR, **legata all'utente**.
4. Al ritorno della rete parte **da sola**, anche senza rifare il login, e il server rifà tutti i controlli con l'ora del dispositivo.
5. Quello che non torna non si perde: diventa un'anomalia «da completare» visibile all'HR.

---

## 3. Soluzione proposta

### 3.1 Coda legata all'utente (correzione del difetto L3)
- Ogni elemento della coda salva `idAspNetUsers` (e l'azienda) dell'utente collegato al momento della timbratura.
- `inviaCoda` invia **solo** gli elementi dell'utente collegato (o della credenziale del dispositivo, §3.3); gli altri restano in coda e la pagina li mostra come «di un altro utente: verranno inviati al suo prossimo collegamento».
- Elementi già in coda senza utente (versione precedente): non si inviano in automatico, si mostrano con «Invia come utente attuale» / «Elimina».
- È indipendente dal resto: si può fare subito.

### 3.2 App apribile senza rete (L1)
- Service worker Angular (`@angular/service-worker`, `ngsw-config.json`) che mette in cache la shell dell'app (index, bundle JS/CSS, icone, font, traduzioni `assets/i18n/**` usate dalla schermata).
- Le chiamate alle API **non** vanno in cache (dati personali, sempre dal server): offline falliscono e la pagina lo gestisce.
- All'avvio senza rete e senza sessione: invece del login, se sul dispositivo c'è una credenziale di timbratura (§3.3), si apre la **schermata «Timbra offline»** (nome dell'utente, ora, attività, verso, posizione, coda); altrimenti il login con il messaggio «serve la rete per il primo accesso».
- Aggiornamento dell'app: con il service worker la nuova versione si attiva al riavvio; avviso «nuova versione disponibile» (SwUpdate) per non restare su versioni vecchie.
- Attenzione: in sviluppo e con Caddy locale il service worker va disattivato o gestito (cache che nasconde le modifiche); attivarlo solo nella configurazione di produzione.

### 3.3 Credenziale di timbratura del dispositivo (L2)
Token **personale e revocabile**, come i token dell'Accesso AI, ma con un solo permesso: inviare timbrature differite.
- **Rilascio**: dopo un login riuscito, se la funzione è attiva per l'azienda, il client chiede `TimbraturaOffline/Registra` (nome del dispositivo, es. «Telefono di Mario» dallo user agent) e salva la credenziale nel dispositivo (IndexedDB/localStorage).
- **Server**: nuova tabella (es. `Dip_TimbraturaDispositivo`: utente, azienda, nome, impronta SHA-256 del token, creato il, ultimo uso, revocato il). Nel database solo l'impronta, mai il token.
- **Uso**: `TimbraturaOffline/Invia` accetta **solo** questa credenziale (schema di autenticazione dedicato, come `McpToken`) e **solo** timbrature con `Offline = true`; nessun'altra API la accetta, nessuna lettura di dati.
- **Validità**: scadenza lunga (es. 30 giorni, rinnovata a ogni login), revoca dall'utente («I miei dispositivi») e dall'HR (scheda utente), revoca automatica al cambio password e alla disattivazione dell'utente.
- **PIN locale (facoltativo, per azienda)**: per timbrare offline si chiede un PIN scelto dall'utente alla registrazione; il dispositivo salva solo una sua impronta. Protegge da chi trova il telefono sbloccato. Il server non lo conosce (il PIN locale non sostituisce la credenziale).
- Senza credenziale (funzione disattivata o non ancora rilasciata) resta il comportamento attuale: la coda parte al prossimo login dello stesso utente.

### 3.4 Dati di supporto salvati sul dispositivo (L4)
A ogni collegamento (login, apertura della pagina di timbratura, rinnovo periodico) il client scarica e salva i **dati di timbratura** dell'utente con la data di aggiornamento: nuova API `TimbraturaOffline/Dati` (o estensione di `Sedi` + `Opzioni`).

| Dato | Uso offline | Fonte attuale |
|---|---|---|
| Sedi dell'utente con configurazione (nome, coordinate, raggio, `RegolaGeofence`, `QrObbligatorio`, `QrDurataSecondi`, `DifferitaMaxOre`) | scelta della sede, avvisi (es. «in questa sede serve il QR»), limite delle differite | `TimbraturaEvoluta/Sedi` (le coordinate oggi solo all'HR: per il dipendente servono solo per l'avviso «sei fuori sede», valutare se mandarle) |
| Opzioni reparto – attività per sede, con l'opzione di default | lista da scegliere come online | `OpzioniAsync` per sede |
| Attività della timbratura normale (`Par_Attivita`) e attività proposta | timbratura normale offline | `Dip_GG_Timbratura/PrepareStamp` |
| Ultimo verso / ultima timbratura nota | proposta entrata/uscita | calendario o nuova informazione in `Dati` |
| Giorni di lavoro agile approvati nei prossimi giorni | niente avviso di fuori sede in quei giorni | richieste AT-SW |

- **Scadenza della copia**: oltre N giorni (proposta 7, configurabile) i dati non si usano più: si può timbrare lo stesso ma **senza attività**, e la timbratura arriva al server come «da completare».
- **Dimensione**: pochi KB per utente; nessun dato di altri dipendenti.
- **Al cambio utente** sul dispositivo: i dati dell'utente precedente si cancellano (restano solo i suoi elementi in coda, §3.1).

### 3.5 Verifica all'invio (server)
`Stamp` con `Offline = true` (o `TimbraturaOffline/Invia`) rifà **tutti** i controlli riferiti all'**ora del dispositivo**, come oggi più:
- **Attività**: deve essere tra le opzioni valide **in quel giorno** (consentite, competenze, reparto). Se non lo è più: la timbratura **si salva comunque** con l'attività di default e un'anomalia «attività non più valida» per l'HR, invece di essere scartata. Da decidere (D3).
- **Senza attività** (dati scaduti): si salva con l'attività di default e l'anomalia «da completare».
- **QR differito** (L5): il codice `<idSede>.<slot>.<firma>` si verifica con lo slot dell'**ora del dispositivo** (stessa tolleranza di uno slot); l'anti-replay sullo slot resta. Il client in coda salva il **codice**, non il ticket. Con `QrObbligatorio` e senza codice: rifiutata come oggi.
- **Posizione**: il GPS funziona senza rete; posizione e precisione si salvano con la timbratura e il geofence si calcola all'invio (regola `Segnala`/`Blocca` come oggi; nei giorni di lavoro agile `LavoroAgile`).
- **Limite delle differite**: `DifferitaMaxOre` sull'ora del dispositivo, come oggi. Oltre il limite: scartata con messaggio (resta in coda come scartata).
- **Doppioni**: ogni elemento ha un **id univoco generato dal dispositivo**; il server lo salva (es. `Dip_GG_TimbraturaInfo.IdDispositivo`, indice univoco) e ignora un secondo invio dello stesso id (rete caduta dopo il salvataggio ma prima della risposta).
- **Ordine**: invio in ordine di ora del dispositivo; il ricalcolo del giorno avviene dopo ogni timbratura come oggi (valutare un solo ricalcolo per giorno a fine coda).
- **Ora del dispositivo manomessa**: resta il limite di `DifferitaMaxOre` e il controllo «non nel futuro»; in più la timbratura differita è marcata e visibile (icona e popup del cartellino), e `DataRicezione` permette all'HR di vedere ritardi sospetti.

### 3.6 Timbratura normale offline (L6)
- Stessa coda (`TimbraturaOfflineService`) anche in `time-clock-user-page`: se `Dip_GG_Timbratura/Stamp` fallisce per rete, la timbratura va in coda e parte con `TimbraturaEvoluta/Stamp` `Offline = true` (che sa gestire ora del dispositivo e differite), con l'attività scelta dalla copia locale.
- In alternativa: convergere la timbratura normale sulla timbratura evoluta (una sola strada). Da decidere (D5).

### 3.7 Kiosk offline (L7) — ultimo, facoltativo
Il kiosk verifica PIN e badge sul server: offline le strade sono due, entrambe con compromessi.
- **A. Verifica locale**: il kiosk scarica l'elenco dei dipendenti della sede con impronta del PIN (HMAC con una chiave del dispositivo) e badge; offline riconosce il dipendente e mette in coda. Rischio: i dati di riconoscimento di tutta la sede sul tablet (cifrati, revocabili con `KioskAnnulla`).
- **B. Fiducia differita**: offline il kiosk accetta PIN/badge senza verificarli, mette in coda e il server li verifica all'invio; i non riconosciuti diventano scartati con avviso all'HR. Nessun dato sul tablet, ma nessun riscontro immediato al dipendente.
- Richiede comunque una credenziale del kiosk utilizzabile senza la sessione dell'amministratore (estensione del `KioskToken`).
- Proposta: B, solo se il bisogno è reale.

---

## 4. Sicurezza

- La credenziale di timbratura permette **solo** di inviare timbrature differite dell'utente a cui appartiene; nessuna lettura, nessun'altra API.
- Token casuale (32 byte), nel database solo l'impronta SHA-256; revoca da utente e HR; revoca automatica a cambio password / disattivazione.
- Dati salvati sul dispositivo: solo quelli dell'utente (attività, sedi). Nessun dato di colleghi (kiosk escluso, §3.7 A).
- Le timbrature differite restano **marcate** (cartellino: icona e popup «Fatta senza rete», `DataDispositivo`, `DataRicezione`): l'HR le vede e può verificarle.
- Limite di frequenza su `TimbraturaOffline/Invia` (es. 50 timbrature per credenziale all'ora) contro l'abuso.
- Log delle chiamate senza il token (`[LogSensitive]`) come per le altre autorizzazioni di timbratura.

---

## 5. Impatti

| Area | Impatto |
|---|---|
| Client (Infrastructure) | service worker e configurazione di produzione, avvio senza rete (scelta tra login e «Timbra offline»), avviso di nuova versione |
| Client (Presenze) | coda legata all'utente, schermata «Timbra offline», copia locale dei dati, coda anche nella timbratura normale, gestione «I miei dispositivi» |
| Server (Presenze) | API `TimbraturaOffline` (Registra, Dati, Invia, Revoca, elenco), schema di autenticazione della credenziale, verifica dell'attività sul giorno, QR differito, id univoco anti-doppione, anomalie «da completare» / «attività non più valida» |
| Database | tabella delle credenziali di timbratura; colonna dell'id del dispositivo in `Dip_GG_TimbraturaInfo` (indice univoco filtrato) |
| Configurazione azienda/sede | attivazione della timbratura offline con credenziale, giorni di validità della copia dei dati, PIN locale sì/no |
| Calcolo | nessuno: le timbrature differite restano normali `Dip_GG_Timbratura` |
| Cartellino / anomalie | nuove anomalie; icone già presenti per le differite (popup «Fatta senza rete») |
| Manuali | Manuals presenze: timbratura senza rete, dispositivi registrati |

---

## 6. Decisioni da prendere

| # | Decisione | Proposta |
|---|---|---|
| D1 | Credenziale di timbratura del dispositivo: sì/no, attivabile per azienda | Sì, disattivata di default, attivabile dall'HR |
| D2 | Validità della credenziale | 30 giorni, rinnovata a ogni login |
| D3 | Attività non più valida all'invio | Si salva con l'attività di default + anomalia per l'HR (non si scarta) |
| D4 | Validità della copia locale dei dati | 7 giorni, poi timbratura senza attività «da completare» |
| D5 | Timbratura normale offline | Coda condivisa che invia con `TimbraturaEvoluta/Stamp` (`Offline = true`) |
| D6 | PIN locale per timbrare offline | Facoltativo per azienda, disattivato di default |
| D7 | Coordinate della sede al dipendente (avviso «sei fuori sede» offline) | No: il geofence lo calcola il server all'invio; offline solo l'avviso generico |
| D8 | Kiosk offline | Rimandato; se serve, variante B (fiducia differita) |

---

## 7. Checklist

- [ ] `OFF.1` Coda legata all'utente: utente e azienda in ogni elemento, invio solo per l'utente collegato, elementi di altri utenti visibili e non inviati, gestione degli elementi vecchi senza utente (§3.1)
- [ ] `OFF.2` Id univoco del dispositivo in ogni elemento della coda e anti-doppione sul server (colonna + indice in `Dip_GG_TimbraturaInfo`, migrazione) (§3.5)
- [ ] `OFF.3` QR differito: in coda il codice e non il ticket; verifica sul server con lo slot dell'ora del dispositivo (§3.5)
- [ ] `OFF.4` API `TimbraturaOffline/Dati`: sedi con configurazione, opzioni reparto – attività per sede con default, attività della timbratura normale, ultimo verso, giorni di lavoro agile (§3.4)
- [ ] `OFF.5` Copia locale dei dati con data di aggiornamento, scadenza (D4), cancellazione al cambio utente (§3.4)
- [ ] `OFF.6` Lista reparto – attività offline nella Timbratura in sede dalla copia locale (§3.4)
- [ ] `OFF.7` Verifica all'invio: attività valida nel giorno, senza attività / non più valida → attività di default + anomalia (D3) (§3.5)
- [ ] `OFF.8` Anomalie «timbratura da completare» e «attività non più valida» nelle Anomalie presenze
- [ ] `OFF.9` Timbratura normale offline con la coda condivisa (D5) (§3.6)
- [ ] `OFF.10` Credenziale di timbratura: tabella, migrazione, `Registra` / `Revoca` / elenco, schema di autenticazione dedicato, `Invia` solo con `Offline = true`, limite di frequenza, revoca a cambio password e disattivazione (§3.3)
- [ ] `OFF.11` Configurazione azienda: attivazione della timbratura offline con credenziale (D1), validità (D2), PIN locale (D6)
- [ ] `OFF.12` «I miei dispositivi» per l'utente e revoca dalla scheda utente per l'HR
- [ ] `OFF.13` Service worker in produzione (shell, icone, font, traduzioni; API escluse), avviso di nuova versione (§3.2)
- [ ] `OFF.14` Avvio senza rete: schermata «Timbra offline» con la credenziale, altrimenti login con messaggio (§3.2)
- [ ] `OFF.15` PIN locale facoltativo (D6) (§3.3)
- [ ] `OFF.16` Prova completa: telefono in modalità aereo dall'apertura, timbratura con attività e QR, ritorno della rete senza login, doppio invio, dati scaduti, attività revocata, altro utente sullo stesso dispositivo, credenziale revocata
- [ ] `OFF.17` Manuali presenze (Manuals/*.md) e aggiornamento di `ANALISI_ATTENDANCETRACKING_TIMBRATURA.md` §4.4
- [ ] `OFF.18` (facoltativo, D8) Kiosk offline, variante B (§3.7)
