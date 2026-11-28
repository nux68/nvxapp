# Presenze: timbratura evoluta (AT-TIMB)

Data: 11/11/2026. Ramo di lavoro `AttendanceTracking_Dev_f4` (worktree `wt_at-f4`), da `AttendanceTracking_Dev`.
Area `AT-TIMB` di `ANALISI_INFRASTRUCTURE_NUOVI_MODULI.md` (§3.1, §10.2).

## 1. Obiettivo

1. **QR per sede**: una pagina "postazione" mostra un QR firmato che cambia ogni pochi secondi; il dipendente lo legge con il telefono e timbra. NFC come estensione.
2. **Geofencing**: coordinate e raggio della sede; la posizione inviata dal telefono si confronta con la sede e l'esito resta sulla timbratura; regola configurabile (segnala o blocca).
3. **Kiosk**: un dispositivo condiviso a schermo intero in sede, il dipendente si identifica con PIN o badge.
4. **Offline (PWA)**: senza rete la timbratura resta in una coda locale con l'ora del dispositivo e parte alla riconnessione; il server accetta le timbrature differite entro un limite e le marca.
5. **Sicurezza**: nessuna timbratura per conto di altri senza permesso, QR non riutilizzabile.

## 2. Situazione di partenza

- `Dip_GG_TimbraturaService.Stamp`: timbra l'utente corrente con data e ora **mandate dal client** (la pagina `/timeclockuser` permette di cambiarle), su un'attività consentita, poi ricalcola il giorno.
- `Dip_GG_TimbraturaPut`: inserimento/modifica (HR) con mappatura completa modello → entità: campi aggiunti a `Dip_GG_Timbratura` e non presenti nel modello verrebbero azzerati a ogni modifica e nel salvataggio del motore.
- Le sedi (`Az_Sedi`) sono nello schema **Common** e non si modificano da questo ramo.
- Il client non ha un service worker (`@angular/service-worker` non installato) né librerie QR; sul server è disponibile nella cache NuGet `QRCoder` 1.6.0.

## 3. Modello dati (contesto `AttendanceTrackingDbContext`, migration `AttendanceTracking_Timbratura`)

| Tabella | Campi | Note |
|---|---|---|
| `Az_SediTimbratura` | `IdAz_Sedi` (univoco), `Latitudine`?, `Longitudine`?, `RaggioMetri`, `RegolaGeofence` (Nessuna, Segnala, Blocca), `QrAttivo`, `QrObbligatorio`, `QrSegreto`(64), `QrDurataSecondi`, `KioskAttivo`, `KioskToken`(64)?, `DifferitaMaxOre` | Configurazione della timbratura per sede, **tabella Presenze collegata alla sede comune** (FK Cascade su `Az_Sedi`), Common non cambia |
| `Dip_GG_TimbraturaInfo` | `IdDip_GG_Timbratura` (univoco), `IdDip_RapportoLavoro`, `IdAz_Sedi`?, `Origine` (App, Qr, Kiosk), `Differita`, `DataDispositivo`?, `DataRicezione`, `Latitudine`?, `Longitudine`?, `PrecisioneMetri`?, `DistanzaMetri`?, `EsitoGeofence` (NonRichiesto, Dentro, Fuori, PosizioneMancante, LavoroAgile), `QrSlot`?, `IdAspNetUsers_Operatore`? | Esito registrato **sulla timbratura** in una tabella 1:1 (FK Cascade): non si perde nelle modifiche dell'HR. Indice univoco filtrato (`IdAz_Sedi`, `QrSlot`, `IdDip_RapportoLavoro`) = anti-replay |
| `Dip_TimbraturaPin` | `IdDip_Anagrafica` (univoco), `IdAz_Anagrafica`, `PinHash`(100)?, `Badge`(50)? | Credenziali del kiosk. PIN come HMAC-SHA256 (chiave del server + azienda), indici univoci azienda+PIN e azienda+badge |

## 4. Regole

### 4.1 Timbratura evoluta (`TimbraturaEvoluta/Stamp`)
Dati dal client: attività, codice QR (facoltativo), posizione (lat, lon, precisione; facoltativa), `Offline` e data/ora del dispositivo, sede (facoltativa).
1. **Sede**: quella del QR; altrimenti quella indicata; altrimenti la sede del primo reparto del dipendente (`Az_SediRepartoUser.UserInDepartment`). Sede senza configurazione = nessun controllo (come la timbratura di oggi, ma con l'ora del server).
2. **Ora**: online vale **l'ora del server**. Offline (`Offline = true`) vale l'ora del dispositivo, accettata se non nel futuro (tolleranza 5 minuti) e non più vecchia di `DifferitaMaxOre` (0 = differite non accettate); la timbratura è marcata `Differita` con data del dispositivo e data di ricezione.
3. **QR**: codice `<idSede>.<slot>.<firma>` con `slot = secondi Unix / QrDurataSecondi` e `firma = HMAC-SHA256(QrSegreto, idSede.slot)` (base64url, 16 byte). Valido se la firma torna e lo slot è quello dell'ora della timbratura o il precedente. Lo stesso codice usato una seconda volta dallo stesso dipendente è rifiutato (anti-replay); più colleghi possono usare lo stesso codice esposto. Con `QrObbligatorio` la timbratura senza QR è rifiutata.
4. **Geofence**: con coordinate e regola ≠ Nessuna si calcola la distanza (formula dell'emisenoverso). Dentro se distanza ≤ raggio + precisione (massimo 100 m di tolleranza). Fuori o posizione mancante: con `Segnala` la timbratura si salva con l'esito; con `Blocca` è rifiutata. Nei giorni di **lavoro agile approvato** (AT-SW) il geofence non si applica (esito `LavoroAgile`).
5. Si salva la timbratura con `Dip_GG_TimbraturaPut` (stesse regole: attività proposta, giorno nel rapporto) e poi `Dip_GG_TimbraturaInfo`; ricalcolo del giorno.

### 4.2 Postazione QR (`TimbraturaEvoluta/QrCode`)
Solo CompanyAdmin/CompanyPowerAdmin: restituisce il codice corrente della sede, la scadenza e l'immagine PNG (QRCoder) dell'indirizzo `<origine del client>/timbraturaqr?c=<codice>`. Il telefono lo legge con la fotocamera (o con il lettore della pagina, `BarcodeDetector` dove disponibile) e apre la pagina `/timbraturaqr`, che legge la posizione e timbra.

### 4.3 Kiosk (`TimbraturaEvoluta/KioskRegistra`, `KioskStamp`)
- Il kiosk è un dispositivo con un utente **CompanyAdmin/CompanyPowerAdmin** collegato (permesso di timbrare per altri) e **registrato** sulla sede: `KioskRegistra` genera un `KioskToken` casuale (32 byte) salvato nel dispositivo; registrare di nuovo invalida il precedente.
- La registrazione resta nel dispositivo (anche spento e riacceso; serve solo rifare il login). Dalla pagina **Timbratura della sede** il CompanyPowerAdmin può annullarla (`KioskAnnulla`, token azzerato): il dispositivo, all'apertura della pagina Kiosk o al primo esito negativo, la dimentica e torna a "Registra il dispositivo".
- `KioskStamp` (sede, token, PIN o badge): token e `KioskAttivo` verificati, dipendente dell'azienda trovato da PIN (HMAC) o badge, ora del server, `Origine = Kiosk`, operatore = utente del dispositivo. Dopo 5 errori in un minuto per dispositivo il kiosk resta bloccato per un minuto.
- PIN e badge li imposta **solo l'HR** (`TimbraturaEvoluta/PinPut`): il PIN è unico nell'azienda e, se lo scegliesse il dipendente, il controllo di unicità gli rivelerebbe i PIN dei colleghi.

### 4.4 Offline
Coda nel `localStorage` del client (`TimbraturaOfflineService`): se la chiamata fallisce per rete (o il browser è offline) la timbratura resta in coda con `dataDispositivo`; all'evento `online`, all'avvio della pagina e con "Invia ora" si inviano in ordine con `Offline = true`. Le risposte di rifiuto (oltre il limite) tolgono la timbratura dalla coda e restano visibili come scartate.
**Evoluzione realizzata** (app apribile senza rete, credenziale comune del dispositivo, attività salvate in locale, coda legata all'utente, id univoco anti-doppione, anomalie per l'HR, timbratura normale e note spese senza rete): `ANALISI_ATTENDANCETRACKING_TIMBRATURA_OFFLINE.md` e `ANALISI_ATTENDANCETRACKING_NOTE_SPESE_OFFLINE.md`. Le risposte di rifiuto ora restano in coda come "scartate" con il motivo (non si perdono) e le inviate restano visibili 7 giorni.

### 4.5 Terminali (`AT-TIMB.6`)
Postazione QR e Kiosk stanno nella sezione di menu **Terminali** (non più nel fab "+" di Timbratura della sede, che apre solo PIN e badge).
- "Schermo intero" (e, nel kiosk, la registrazione del dispositivo) avvia la **modalità terminale** (`TerminaleService`, client): pagina a tutto schermo, menu a sinistra disattivato (lo split-pane non lo mostra), barra della pagina e scelta della sede nascoste, schermo tenuto acceso (Wake Lock, dove disponibile).
- Si esce solo dal pulsante **Esci**, con la **password di un CompanyPowerAdmin** dell'azienda (password errata: messaggio nella richiesta stessa, che si ripresenta). Indietro del browser o del telefono e altre navigazioni sono bloccati da `terminaleGuard` (`canDeactivate` sulle due route) **senza chiedere nulla**.
- Le chiamate dei terminali non aprono il dialog comune degli errori (opzione `NVX_SENZA_DIALOG_ERRORI` dell'interceptor, Infrastructure): il dialog alla chiusura torna indietro di una pagina. Nel kiosk PIN/badge errati, blocco e altri esiti negativi compaiono solo nella segnalazione in rosso. La verifica è del server, `TimbraturaEvoluta/TerminaleSblocca`: la password si confronta con i CompanyPowerAdmin collegati all'azienda (`UserCompany` non disabilitati); 5 errori in un minuto bloccano lo sblocco per un minuto (per utente collegato). Ricarica o chiusura della scheda: conferma del browser.
- **Sessione**: il token scade dopo `Jwt:ExpireMinutes` (1200, che `UtilToken` somma come secondi: ~20 minuti) senza chiamate; ogni risposta lo rinnova. Col terminale attivo una chiamata leggera (`Sedi`) ogni 5 minuti e al ritorno in primo piano lo tiene vivo. Se scade comunque (dispositivo sospeso a lungo) l'interceptor porta al login e la guardia lascia passare.
- Limiti del browser: Esc esce dallo schermo intero ma non dal terminale (la pagina offre di tornarci); la barra degli indirizzi resta raggiungibile fuori dallo schermo intero, per un blocco completo serve la modalità kiosk del sistema operativo o del browser.

### 4.6 Reparto e attività nel kiosk e nel QR (`AT-TIMB.7`)
Prima: con QR e kiosk l'attività non si chiedeva (proposta: quella dell'ultima timbratura) e il reparto non si registrava; un dipendente su più reparti o sedi riceveva l'attività dell'ultima timbratura anche in un'altra sede.

Ora la timbratura è agganciata alla **sede** (del QR o del kiosk) e il dipendente è noto (sessione nel QR, PIN/badge nel kiosk): si mostra la lista **reparto – attività** della sede compatibili con il dipendente.
- **Opzioni** (`TimbraturaEvolutaService.OpzioniAsync`), per ogni reparto della sede:
  - le attività (sub commessa – attività) **consentite** al dipendente (`GetIdAz_SubCommessaAttivita_Consentite`, la stessa regola della timbratura semplice) e per cui ha le **competenze** (almeno una di quelle richieste dall'attività; senza competenze richieste va bene per tutti, come in `Az_SubCommessa/GetCompatibili`);
  - che si **svolgono nel reparto** (`Az_SediRepartoAttivita`); un reparto senza attività configurate compare solo se il dipendente ne fa parte (`Az_SediRepartoUser.UserInDepartment`, nel periodo `DataDal`/`DataAl`), con tutte le sue attività compatibili.
  - nessuna coppia: le attività compatibili senza reparto; ancora nessuna: l'attività proposta (la timbratura non si blocca mai).
- **Default**: l'attività proposta (ultima timbratura, rapporto, prima consentita) se è tra le opzioni, altrimenti la prima.
- **Una sola opzione: non si chiede nulla** (si timbra subito come prima).
- **Kiosk**: PIN/badge → `KioskIdentifica` (stesso controllo del token e stesso limite dei tentativi di `KioskStamp`) restituisce nome e opzioni; il dipendente tocca la riga; senza scelta entro 10 secondi si timbra il default; `KioskStamp` ripete l'identificazione e registra la coppia scelta.
- **QR**: letto il codice, `Opzioni` lo verifica (firma, scadenza, già usato) e restituisce le opzioni e un **ticket** firmato (3 minuti, legato a utente, sede e slot del QR) che sostituisce il codice nello `Stamp`: la scelta non fa scadere il QR (che vale 30-60 secondi); l'anti-replay resta sullo slot. Senza QR (sede scelta a mano) le opzioni seguono la sede scelta. Senza rete: niente lista, si timbra il default come prima.
- La scelta è **verificata dal server** (deve essere una delle opzioni, altrimenti `ActivityNotAllowed`); il reparto si registra in `Dip_GG_TimbraturaInfo.IdAz_SediReparto` (nuova colonna, migrazione `AttendanceTracking_TimbraturaReparto`); l'attività resta su `Dip_GG_Timbratura.IdAz_SubCommessaAttivita`.

## 5. Impatti sul calcolo
Nessuno: la timbratura evoluta crea una normale `Dip_GG_Timbratura` (stato Diretta). Le informazioni aggiuntive sono solo in `Dip_GG_TimbraturaInfo` e nell'elenco del giorno (`TimbraturaEvoluta/Info4Giorno`).

## 6. Decisioni

| # | Decisione | Esito |
|---|---|---|
| B1 | Dove salvare coordinate e regole della sede senza toccare Common | **Scelta provvisoria**: `Az_SediTimbratura` nelle Presenze, 1:1 con `Az_Sedi` |
| B2 | Dove registrare l'esito | **Scelta provvisoria**: tabella 1:1 `Dip_GG_TimbraturaInfo` (non colonne di `Dip_GG_Timbratura`, che il modello mappato azzererebbe) |
| B3 | QR | **Scelta provvisoria**: HMAC per sede, finestra = slot corrente + precedente (durata default 30 s), anti-replay per dipendente; immagine generata dal server con `QRCoder` 1.6.0 (nuovo pacchetto del servizio) |
| B4 | NFC | **Estensione documentata, non implementata**: un tag NFC statico con l'indirizzo `/timbraturaqr?n=<codice tag>` si leggerebbe con la Web NFC (`NDEFReader`, solo Chrome Android) o aprendo l'URL; un tag statico non ruota e quindi non è anti-replay (va unito al geofence) |
| B5 | Kiosk | **Scelta provvisoria**: dispositivo con un amministratore dell'azienda collegato + token del dispositivo per sede; il dipendente si identifica con PIN (4-8 cifre) o badge |
| B6 | Ora della timbratura evoluta | **Scelta provvisoria**: ora del server online, ora del dispositivo solo per le differite entro `DifferitaMaxOre` (default 24) |
| B7 | PWA offline | Coda in `localStorage` e invio alla riconnessione; app apribile senza rete con service worker e credenziale offline comune (Infrastructure): vedi `ANALISI_ATTENDANCETRACKING_TIMBRATURA_OFFLINE.md` |
| B8 | Timbratura semplice esistente (`/timeclockuser`) | Invariata |
| B9 | Geofence nei giorni di lavoro agile | Non si applica se il giorno ha un giustificativo di lavoro agile approvato (AT-SW) |
| B11 | Reparti mostrati nel kiosk e nel QR | **Scelta provvisoria**: tutti i reparti della sede in cui si svolge un'attività compatibile col dipendente (anche se non ne fa parte); un reparto senza attività configurate solo se il dipendente ne fa parte |
| B10 | Uscita dalla modalità terminale | **Scelta provvisoria**: solo la password (senza utente), valida quella di qualsiasi CompanyPowerAdmin collegato all'azienda; sessione tenuta viva dal client invece di un token del dispositivo lato server |

## 7. Checklist

Legenda: ✅ svolto · ⏳ da fare · 🔄 in corso

- ✅ `AT-TIMB.0` Analisi (questo documento)
- ✅ `AT-TIMB.1` QR per sede: configurazione della sede, codice firmato e rotante, immagine, anti-replay; pagine `/timbraturapostazione` e `/timbraturaqr`; NFC documentato
- ✅ `AT-TIMB.2` Geofencing: coordinate, raggio e regola per sede, esito registrato su `Dip_GG_TimbraturaInfo`, blocca o segnala
- ✅ `AT-TIMB.3` Kiosk: registrazione del dispositivo, PIN/badge, `KioskStamp`, pagina `/timbraturakiosk` a schermo intero, limite dei tentativi
- ✅ `AT-TIMB.4` Offline: coda locale, invio alla riconnessione, differite accettate entro il limite e marcate
- ✅ `AT-TIMB.5` Prova su DB usa e getta (QR valido/riusato, fuori dal geofence, differita accettata/rifiutata, kiosk con PIN) — 41 controlli API: configurazione (permessi, coordinate obbligatorie con il geofence), QR con immagine, QR valido, riusato dallo stesso dipendente (rifiutato), usato da un collega (accettato), firma falsa e QR scaduto rifiutati, fuori area con "segnala" (accettata, esito e distanza registrati) e con "blocca" (rifiutata, anche senza posizione), tolleranza della precisione, QR obbligatorio, differita accettata con l'ora del dispositivo e marcata, oltre il limite / nel futuro / sede senza differite rifiutate, PIN solo dall'HR e salvato come hash, kiosk con token sbagliato, utente non amministratore, PIN errato (rifiutati), PIN e badge corretti, blocco dopo 5 errori, nuova registrazione che invalida il token
- ✅ `AT-TIMB.6` Terminali: sezione di menu "Terminali" (Postazione QR, Kiosk), tolti dal fab di Timbratura della sede; modalità terminale a schermo intero senza menu, uscita con la password di un CompanyPowerAdmin (`TerminaleSblocca`, limite dei tentativi), sessione tenuta viva
- ⏳ `AT-TIMB.6a` Prova sul dispositivo reale (tablet): uscita con indietro/Esc, password errata e blocco, sessione dopo più di 20 minuti di inattività
- ✅ `AT-TIMB.7` Reparto e attività nel kiosk e nel QR (§4.6):
  - ✅ server: opzioni reparto-attività della sede compatibili col dipendente, default, verifica della scelta
  - ✅ server: `IdAz_SediReparto` su `Dip_GG_TimbraturaInfo` + migrazione
  - ✅ server: `KioskIdentifica`, scelta in `KioskStamp`; `Opzioni` con ticket del QR, scelta in `Stamp`
  - ✅ client kiosk: lista dopo PIN/badge, default in 10 secondi, nessuna domanda con una sola opzione
  - ✅ client QR: lista dopo la lettura del codice o la scelta della sede, ticket
  - ✅ prova sul DB usa e getta — 34 controlli API: migrazione; opzioni con una coppia, con più reparti, default; competenze (mancante/assegnata, una su due basta); reparto senza attività solo da membro (anche `DataAl` scaduta e `UserInDepartment` falso); QR → ticket → `Stamp` con reparto e attività registrati, ticket riusato / alterato / di un altro utente rifiutati; scelta fuori dalle opzioni rifiutata, senza scelta il default; kiosk `KioskIdentifica` + `KioskStamp` con reparto registrato, scelta non valida rifiutata, blocco dopo 5 PIN errati; `Stamp` senza sede invariato
  - ✅ correzioni emerse dalla prova: periodo `DataDal`/`DataAl` dell'appartenenza al reparto rispettato anche nelle attività consentite (`GetIdAz_SubCommessaAttivita_Consentite`) e nella sede proposta (`SedeDelDipendente`); ticket in una timbratura differita: l'ora del dispositivo non può precedere l'emissione del ticket
- ✅ `AT-TIMB.6b` Terminali: password chiesta solo con Esci (indietro bloccato senza richiesta); niente dialog degli errori nel kiosk (badge/PIN errati solo in rosso), nella postazione QR e nello sblocco (errore nella richiesta della password); interceptor con `NVX_SENZA_DIALOG_ERRORI` (Infrastructure)
