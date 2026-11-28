# ANALISI_ATTENDANCETRACKING_TIMBRATURA_OFFLINE

Timbratura **senza rete** anche quando l'app non è già aperta e collegata: app apribile offline, identità del dipendente sul dispositivo, dati di supporto (attività, sedi, regole) salvati in locale e verifica completa del server all'invio.

Stato: **implementata** (28/11/2026), da provare nel browser (vedi §8 e checklist). Completa `ANALISI_ATTENDANCETRACKING_TIMBRATURA.md` §4.4. Sta sopra la parte comune di Infrastructure (`ANALISI_INFRASTRUCTURE_OFFLINE.md`: service worker, credenziale del dispositivo, registro «Lavoro senza rete»). Le note spese senza rete hanno un'analisi propria: `ANALISI_ATTENDANCETRACKING_NOTE_SPESE_OFFLINE.md`.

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

### 3.2 App apribile senza rete (L1) — coperto dalla parte comune
Service worker Angular (solo configurazione `production`, cache della shell e di `assets/i18n/**`, mai delle API) e avviso «nuova versione disponibile»: sono di Infrastructure (`ANALISI_INFRASTRUCTURE_OFFLINE.md` §2.3). All'avvio senza rete, con un'identità offline valida sul dispositivo, si apre la pagina comune **Lavoro senza rete** (`/offlinework`), che elenca le azioni registrate dai moduli. Per le Presenze: **Timbratura in sede** (`/timbraturaqroffline`), **Timbratura** (`/timeclockuseroffline`), **Nota spese** (`/notaspesarequestoffline`): sono le stesse pagine dell'uso normale (stessi moduli) con una rotta protetta da `attendanceOfflineGuard` invece che dal login; senza identità il login mostra «serve la rete per il primo accesso».

### 3.3 Credenziale del dispositivo (L2) — coperta dalla parte comune
Non c'è una tabella di credenziali di timbratura: vale la **credenziale offline comune** di Infrastructure (token `hrpo_…` personale e revocabile, 30 giorni rinnovati a ogni login, revoca da «I miei dispositivi» e dall'HR, revoca automatica a cambio password e disattivazione, attivazione per azienda con l'impostazione «Lavoro senza rete», attiva di default).
- **Uso**: l'API di invio della timbratura `TimbraturaEvoluta/OfflineStamp` è marcata `[OfflineDeviceOnly]` (intestazione `X-Offline-Credential`; nessun'altra API accetta la credenziale, il JWT su questo endpoint non vale). Imposta sempre `Offline = true` e rifà tutti i controlli della timbratura normale; l'utente e l'azienda sono quelli della credenziale (`CurrentUserId`, `CurrentCompany`).
- **Con il login**: se il dispositivo ha la sessione quando la rete torna, la coda parte con `TimbraturaEvoluta/Stamp` (stessa logica, stesso anti-doppione).
- **PIN locale (D6/OFF.15)**: escluso per ora.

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

### 3.8 Come è realizzato (28/11/2026)
- **Server**: `Dip_GG_TimbraturaInfo.IdDispositivo` (max 64) con indice univoco filtrato `(IdDip_RapportoLavoro, IdDispositivo)` e `Anomalia` (`AnomaliaTimbraturaOffline`: Nessuna, DaCompletare, AttivitaNonValida); migration `AttendanceTracking_OfflineTimbratureNoteSpese` (contesto `AttendanceTrackingDbContext`, una sola per il contesto, `has-pending-model-changes` pulito).
- `TimbraturaEvoluta/Stamp` (sessione) e `TimbraturaEvoluta/OfflineStamp` (`[OfflineDeviceOnly]`): nuovi campi `IdDispositivo`, `Normale` e `AttivitaDaCompletare`. `Normale` e `AttivitaDaCompletare` valgono **solo con `Offline = true`** (sulla rotta online `/Stamp` senza `Offline` si ignorano: la timbratura normale online resta quella di prima). Una timbratura normale differita non ha mai meno vincoli della timbratura in sede: il server ignora sede e QR del client, usa la sede del dipendente e ne applica **tutti** i vincoli (limite `DifferitaMaxOre`, QR obbligatorio, geofence che blocca) oltre ai controlli della timbratura normale (rapporto di lavoro, giorni nel rapporto, attività consentita); l'attività è scelta tra le consentite, non tra le opzioni della sede. Conseguenza: in una sede con QR obbligatorio o geofence che blocca la normale differita è scartata con il motivo (senza posizione il geofence «Blocca» la rifiuta). Un id già ricevuto restituisce la timbratura esistente (`Duplicato = true`), prima di ogni altro controllo (un QR già usato risulterebbe rifiutato); in caso di invii contemporanei vince l'indice univoco e il perdente restituisce l'esistente. Attività non più valida (non tra le opzioni della sede o non più consentita) o dati scaduti: si salva con l'attività di default, l'anomalia nella riga `Dip_GG_TimbraturaInfo` e un avviso nella risposta.
- `TimbraturaEvoluta/OfflineDati` (sessione): sedi **senza coordinate** né stato del kiosk (D7), opzioni reparto – attività di ogni sede con l'indice di default, attività della timbratura normale con quella proposta, ultima timbratura del giorno, `ValiditaGiorni` (7). Solo dati dell'utente collegato.
- **Anomalie presenze**: nuovi tipi `TimbraturaDaCompletare` (10) e `AttivitaNonValida` (11), gravità **Avviso**: non contano come «giornata da sistemare» e **non bloccano l'export paghe** (che guarda solo gli Errori); testi it/en nelle resx (`AnomaliaTipo_*`, `Anomalia_*`), il client mostra le descrizioni del server e il filtro «solo da sistemare» è per gravità, quindi non serve altro.
- **Guardia delle rotte**: `attendanceOfflineGuard` con il login controlla ruolo User e applicativo attivo (come `RoleGuard4User`); senza login segna l'applicativo attivo solo per la durata della navigazione verso le tre rotte `*offline` e poi lo ripristina (navigazione finita, annullata o fallita); il login normale lo sostituisce (`UserPush`), il logout lo azzera.
- **Client**: `TimbraturaOfflineService` (coda in `localStorage` legata all'utente, id del dispositivo, stato inCoda / inviata / scartata con il motivo, inviate e scartate visibili 7 giorni; invio con sessione o con la credenziale tramite l'inviatore del registro comune), `PresenzeOfflineDatiService` (copia locale per utente, scadenza 7 giorni, cancellata quando lavora un altro utente), `OfflineUiAttendanceTrackingService` (azioni e inviatori nel registro comune, aggiornamento della copia dopo il login e al ritorno della rete), `attendanceOfflineGuard`, componente `app-presenze-offline-stato` (elementi in coda, inviati, scartati; di altri utenti solo il numero).
- **Pagine**: `timbratura-qr-page` e `time-clock-user-page` usano la copia locale (sedi, opzioni, attività) quando manca il login o la rete e mettono in coda; con il login e la rete funzionano come prima (se il server non risponde la timbratura va comunque in coda).
- **QR differito**: in coda si salva il **codice** (mai il ticket, che vale 3 minuti); il server lo verifica con lo slot dell'ora del dispositivo (già previsto da `VerificaCodiceQr` con l'ora di riferimento della differita) e l'anti-replay sullo slot resta.
- **Elementi della versione precedente** (senza utente): non partono da soli; l'elenco di stato offre «Invia come utente attuale» o il cestino.

## 4. Sicurezza

- La credenziale offline comune permette, per le Presenze, **solo** di inviare timbrature differite (`TimbraturaEvoluta/OfflineStamp`, sempre con `Offline = true`) e note spese (`Dip_GG_NotaSpesaOffline/Invia`) dell'utente a cui appartiene; nessuna lettura, nessun'altra API.
- Token casuale (32 byte), nel database solo l'impronta SHA-256; revoca da utente e HR; revoca automatica a cambio password / disattivazione (tutto nella parte comune).
- Dati salvati sul dispositivo: solo quelli dell'utente (attività, sedi). Nessun dato di colleghi (kiosk escluso, §3.7 A).
- Le timbrature differite restano **marcate** (cartellino: icona e popup «Fatta senza rete», `DataDispositivo`, `DataRicezione`): l'HR le vede e può verificarle.
- Limite di frequenza: quello comune della credenziale (120 richieste al minuto, parte comune); non c'è un limite orario specifico per le timbrature.
- L'id del dispositivo si accetta solo con lettere, cifre, `-` e `_` (max 64) e vale per rapporto di lavoro: non si può usare per scavalcare le timbrature di un altro dipendente.
- Log delle chiamate senza il token (`[LogSensitive]`) come per le altre autorizzazioni di timbratura.

---

## 5. Impatti

| Area | Impatto |
|---|---|
| Client (Infrastructure) | già fatto nella parte comune: service worker, avvio senza rete, registro «Lavoro senza rete», «I miei dispositivi» |
| Client (Presenze) | coda legata all'utente, pagine usabili senza rete, copia locale dei dati, coda anche nella timbratura normale, stato visibile all'utente, fornitore del registro offline comune |
| Server (Presenze) | API `TimbraturaOffline` (Registra, Dati, Invia, Revoca, elenco), schema di autenticazione della credenziale, verifica dell'attività sul giorno, QR differito, id univoco anti-doppione, anomalie «da completare» / «attività non più valida» |
| Database | tabella delle credenziali di timbratura; colonna dell'id del dispositivo in `Dip_GG_TimbraturaInfo` (indice univoco filtrato) |
| Configurazione azienda/sede | attivazione della timbratura offline con credenziale, giorni di validità della copia dei dati, PIN locale sì/no |
| Calcolo | nessuno: le timbrature differite restano normali `Dip_GG_Timbratura` |
| Cartellino / anomalie | nuove anomalie; icone già presenti per le differite (popup «Fatta senza rete») |
| Manuali | Manuals presenze: timbratura senza rete, dispositivi registrati |

---

## 6. Decisioni

| # | Decisione | Scelta |
|---|---|---|
| D1 | Credenziale del dispositivo, attivazione per azienda | Credenziale comune di Infrastructure; **attiva di default** (impostazione d'azienda «Lavoro senza rete») |
| D2 | Validità della credenziale | 30 giorni, rinnovata a ogni login (parte comune) |
| D3 | Attività non più valida all'invio | Si salva con l'attività di default + anomalia per l'HR (non si scarta) |
| D4 | Validità della copia locale dei dati | 7 giorni (`ValiditaCopiaOfflineGiorni`), poi timbratura senza attività «da completare» |
| D5 | Timbratura normale offline | Coda condivisa che invia con `TimbraturaEvoluta/Stamp` / `OfflineStamp` (`Offline = true`, `Normale = true`) |
| D6 | PIN locale per timbrare offline | Escluso per ora |
| D7 | Coordinate della sede al dipendente | No: il geofence lo calcola il server all'invio; offline nessun avviso «sei fuori sede» |
| D8 | Kiosk offline | Escluso (OFF.18) |

---

## 7. Checklist (28/11/2026)

- [x] `OFF.1` Coda legata all'utente: utente e azienda in ogni elemento, invio solo per l'utente collegato, elementi di altri utenti visibili e non inviati, gestione degli elementi vecchi senza utente (§3.1) — fatto: stato inCoda / inviata / scartata, di altri utenti solo il numero, elementi vecchi con «Invia come utente attuale»
- [x] `OFF.2` Id univoco del dispositivo in ogni elemento della coda e anti-doppione sul server (colonna + indice in `Dip_GG_TimbraturaInfo`, migrazione) (§3.5) — fatto: migration `AttendanceTracking_OfflineTimbratureNoteSpese`
- [x] `OFF.3` QR differito: in coda il codice e non il ticket; verifica sul server con lo slot dell'ora del dispositivo (§3.5)
- [x] `OFF.4` API `TimbraturaOffline/Dati`: sedi con configurazione, opzioni reparto – attività per sede con default, attività della timbratura normale, ultimo verso, giorni di lavoro agile (§3.4) — fatto come `TimbraturaEvoluta/OfflineDati`; ultima timbratura del giorno al posto del «verso» (tutte le timbrature sono senza verso); i giorni di lavoro agile non servono (D7: il geofence si calcola all'invio)
- [x] `OFF.5` Copia locale dei dati con data di aggiornamento, scadenza (D4), cancellazione al cambio utente (§3.4)
- [x] `OFF.6` Lista reparto – attività offline nella Timbratura in sede dalla copia locale (§3.4)
- [x] `OFF.7` Verifica all'invio: attività valida nel giorno, senza attività / non più valida → attività di default + anomalia (D3) (§3.5)
- [x] `OFF.8` Anomalie «timbratura da completare» e «attività non più valida» nelle Anomalie presenze
- [x] `OFF.9` Timbratura normale offline con la coda condivisa (D5) (§3.6)
- [x] `OFF.10` Credenziale di timbratura: tabella, migrazione, `Registra` / `Revoca` / elenco, schema di autenticazione dedicato, `Invia` solo con `Offline = true`, limite di frequenza, revoca a cambio password e disattivazione (§3.3) — coperto dalla parte comune (credenziale `OfflineDevice`); `OfflineStamp` con `[OfflineDeviceOnly]` e `Offline` forzato
- [x] `OFF.11` Configurazione azienda: attivazione della timbratura offline con credenziale (D1), validità (D2), PIN locale (D6) — coperto dalla parte comune (D1 attivo di default, D2 30 giorni); PIN locale escluso (D6)
- [x] `OFF.12` «I miei dispositivi» per l'utente e revoca dalla scheda utente per l'HR — coperto dalla parte comune
- [x] `OFF.13` Service worker in produzione (shell, icone, font, traduzioni; API escluse), avviso di nuova versione (§3.2) — coperto dalla parte comune
- [x] `OFF.14` Avvio senza rete: schermata «Timbra offline» con la credenziale, altrimenti login con messaggio (§3.2) — parte Presenze: azioni «Timbratura in sede» e «Timbratura» nella pagina comune Lavoro senza rete, pagine usabili senza login
- [ ] `OFF.15` PIN locale facoltativo (D6) (§3.3)
- [ ] `OFF.16` Prova completa: telefono in modalità aereo dall'apertura, timbratura con attività e QR, ritorno della rete senza login, doppio invio, dati scaduti, attività revocata, altro utente sullo stesso dispositivo, credenziale revocata
- [x] `OFF.17` Manuali presenze (Manuals/*.md) e aggiornamento di `ANALISI_ATTENDANCETRACKING_TIMBRATURA.md` §4.4 — manuale `attendance.it/en.md` (sezioni `/timeclockuser`, `/timbraturaqr`, note spese, FAQ) e §4.4 aggiornato; il manuale con «Lavoro senza rete» comune resta alla parte comune
- [ ] `OFF.18` (facoltativo, D8) Kiosk offline, variante B (§3.7)

## 8. Punti aperti e cosa non è provato
- **Non provato nel browser** (né con service worker offline, né su database reale): login, registrazione del dispositivo, modalità aereo dall'apertura, timbratura con QR e posizione, ritorno della rete senza login, doppio invio, dati scaduti, attività revocata, altro utente sullo stesso dispositivo, credenziale revocata (OFF.16). Verificate solo le build (server, client sviluppo e produzione) e la migration.
- **Guardia delle rotte**: `RouteService` aggiunge `applicationGuard` a tutte le rotte del ramo e senza login l'applicativo non risulta attivo; `attendanceOfflineGuard`, messa per prima, lo imposta come attivo solo per la durata della navigazione verso le tre rotte offline. Soluzione pulita (parte comune): una guardia di `RouteService` che salti `applicationGuard` per le rotte dichiarate «offline».
- Il fornitore del registro comune è il file `offline-ui-attendance-tracking.service.ts` (lo stub vuoto viene da Infrastructure, qui è valorizzato); `offline-ui.service.ts` non è toccato.
- Le pagine offline si aprono dal menu della pagina comune; il menu laterale senza login resta quello dello showcase.
- Le timbrature inviate con la sessione in modo normale restano invariate; la timbratura normale online (`Dip_GG_Timbratura/Stamp`) non cambia.
