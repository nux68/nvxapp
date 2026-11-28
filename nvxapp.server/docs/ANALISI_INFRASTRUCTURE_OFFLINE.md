# ANALISI_INFRASTRUCTURE_OFFLINE

Parte comune (Infrastructure) del **lavoro senza rete**. Sta sotto a quanto faranno i moduli (timbrature e note spese del modulo Presenze: `ANALISI_ATTENDANCETRACKING_TIMBRATURA_OFFLINE.md`): qui non c'è nessun riferimento ai moduli, c'è l'interfaccia che usano.

## 1. Obiettivo

L'app si apre anche senza rete e, se il dispositivo è già stato usato da un utente, permette di lavorare "offline" con le funzioni che i moduli registrano. I dati raccolti restano sul dispositivo (li gestiscono i moduli) e partono quando la rete torna, **senza login**, con una credenziale personale e revocabile del dispositivo.

## 2. Soluzione

### 2.1 Credenziale offline del dispositivo (server)
- Tabelle `OfflineDevice` (utente, azienda, centro/studio, `DeviceId`, nome, impronta SHA-256 del token, prefisso, impronta del security stamp, creata il, scadenza, ultimo uso, revocata il) e `OfflineCompanySetting` (una riga per azienda). Contesto `PublicDbContext`, migration `AddOfflineAccess`.
- Token `hrpo_` + 32 byte casuali (come `McpToken`, prefisso diverso `hrpp_`): nel database solo l'impronta, il valore si vede una sola volta nella risposta di `Registra`.
- **Registra** (`OfflineAccess/OfflineDeviceRegister`, dopo il login): rilascia il token, scadenza **30 giorni** (`Offline:DeviceDays`), rinnovata a ogni login (nuova registrazione = nuovo token). Un dispositivo = una credenziale attiva (indice univoco filtrato su `DeviceId` non revocato): una nuova registrazione dallo stesso dispositivo sostituisce la precedente. Massimo 10 attive per utente (le più vecchie si revocano). Non si rilascia a chi sta impersonando o non lavora in un'azienda (risposta `enabled = false`, senza errore).
- **Revoca** (`OfflineDeviceRevoke`, per id o per `DeviceId`), **I miei dispositivi** (`OfflineDeviceList`), revoca dell'HR (`OfflineDeviceUserList` / `OfflineDeviceUserRevoke`: CompanyAdmin e CompanyPowerAdmin, solo utenti collegati all'azienda corrente). Proprietario = utente del login (anche durante un'impersonificazione).
- **Revoca automatica**: cambio password (reset e cambio: `PasswordRecoveryService`), disattivazione dell'utente nell'azienda (`AccountService.UserCompanyPut`), spegnimento della funzione per l'azienda. In più la verifica a ogni uso controlla il security stamp (copre ogni altro cambio password), il collegamento non disabilitato dell'utente all'azienda e l'impostazione dell'azienda.
- **Attivazione per azienda**: `OfflineCompanySetting.Enabled`, senza riga = **attivo** (siamo in beta). Pagina `/offlinesetting` (CompanyPowerAdmin), dove stanno le altre impostazioni d'azienda.
- **PIN locale per azienda**: `OfflineCompanySetting.PinRequired`, **spento di default** (migration `AddOfflinePinRequired`, una colonna). `OfflineDeviceRegister` restituisce `PinRequired`; il server non riceve mai il PIN (vedi 2.4).

### 2.2 Come vale la credenziale (sicurezza)
- Schema di autenticazione dedicato `DeviceOffline`, policy `DeviceOffline`, attributo **`[OfflineDeviceOnly]`**: l'unico modo per far accettare la credenziale a un endpoint. Intestazione dedicata **`X-Offline-Credential`** (non `Authorization`): le API normali (`[Authorize]`, solo JWT) la ignorano, quindi con la credenziale **nessun'altra API funziona**; e sugli endpoint `DeviceOffline` il JWT non vale.
- La richiesta autenticata ha gli stessi claim del token dell'applicazione (utente, azienda, centro, studio) più `offlinedeviceid` / `offlinedevicename`: i servizi lavorano senza accorgersene.
- `ServiceBase.OkResponse` **non emette** il JWT rinnovato se la richiesta arriva da una credenziale offline: altrimenti la credenziale frutterebbe un login completo.
- Limite di frequenza: 120 richieste al minuto per credenziale (rate limiter globale, solo per le richieste con l'intestazione). I tentativi falliti non bloccano mai chi ha una credenziale valida (un ufficio o un proxy condividono l'IP): se ne segnala nel log un eccesso (20 in 10 minuti per indirizzo); la protezione vera è il token a 256 bit. Due registrazioni contemporanee dello stesso dispositivo: una sola passa (indice univoco), l'altra riceve un messaggio pulito e ritenta al login successivo. Al login di un utente diverso l'identità salvata si toglie subito, prima della chiamata al server.
- Il token non è nei log: viaggia in un'intestazione, nei modelli è `[LogSensitive]`.
- Sul dispositivo la credenziale sta in `localStorage` (come ogni dato del browser: chi ha accesso al browser può leggerla). Mitigazioni: scadenza, revoca, vale solo per l'invio sugli endpoint dei moduli.

### 2.3 Client
- **Service worker**: `provideServiceWorker` solo con `environment.production`, `serviceWorker` solo nella configurazione `production` di `angular.json`, cache della shell e di `assets/i18n/**`, nessuna chiamata API in cache; `OfflineUpdateService` avvisa con SwUpdate «Nuova versione disponibile» (Aggiorna / Più tardi).
- `OfflineStoreService`: identificativo del dispositivo (resta dopo il logout) e identità offline (credenziale, utente, nome, azienda, date).
- `OfflineService`: stato rete (`IsOnline`, `Online$`, `IsServerReachable`), `RegisterAfterLogin`, `RevokeOnLogout`, `SendAll`.
- Avvio senza rete: con identità valida si apre `/offlinework` (ingresso del sito, showcase, login); senza identità il login mostra «serve la rete per il primo accesso». Rete tornata: la pagina avvisa e offre «Accedi»; le code partono da sole.
- «I miei dispositivi» (`/offlinedevices`), revoca dell'HR nella scheda utente (`/usercompanyedit`), impostazione dell'azienda (`/offlinesetting`). Testi it/en.

### 2.4 PIN locale (decisione OFF-D7, generica per tutto il lavoro senza rete)
- Se l'azienda lo attiva, alla registrazione del dispositivo (dopo il login) l'utente sceglie un PIN di 4-6 cifre (con conferma). `OfflinePinService` salva in `localStorage` solo `{ userId, sale, impronta, iterazioni, tentativi falliti }`: impronta PBKDF2-SHA256 (WebCrypto, 210.000 iterazioni, sale casuale di 16 byte), mai il PIN. Senza WebCrypto (contesto non sicuro, non https/localhost) il PIN non si puo' scegliere e il lavoro senza rete non si attiva (messaggio all'utente).
- **Punto unico**: `consentiOffline()` in `offline-guard.ts` (identita' offline valida + PIN se presente, una sola richiesta anche con piu' guardie insieme). Lo usano `offlineIdentityGuard`, `offlineWorkGuard`, `offlineOr(...)` e `applicationGuard` per le rotte `data: { offline: true }`: i moduli non reimplementano il PIN.
- Lo sblocco vale finche' la pagina resta aperta (in memoria): a ogni riapertura dell'app si richiede. Il login con la rete vale come sblocco. L'invio automatico delle code a rete tornata non richiede il PIN (spedisce soltanto cio' che c'e' in coda con la credenziale).
- **5 tentativi sbagliati** (`OfflinePinService.MaxAttempts`, il contatore e' salvato: ricaricare la pagina non lo azzera): si cancellano identita' offline e PIN e serve di nuovo il login con la rete. Le code dei moduli non si toccano. Chi annulla la richiesta va al login, che in quel caso non lo rimanda subito al lavoro senza rete (resta il pulsante "Lavora senza rete").
- Il PIN e' dell'utente della credenziale: resta dopo il logout (stesso utente), si toglie se entra un altro utente, se l'azienda non lo chiede piu' (al login successivo) o dopo il blocco.
- **Cambio PIN**: da "I miei dispositivi" (pulsante "Cambia PIN", solo per chi e' collegato, quindi senza chiedere il vecchio). Se l'azienda attiva il PIN dopo, al login successivo il dispositivo senza PIN lo fa scegliere; se l'utente rinuncia, la credenziale appena rilasciata si revoca e il lavoro senza rete resta spento su quel dispositivo.
- Limite dichiarato: il PIN protegge dall'uso dell'app da parte di altri, non cifra i dati in coda (restano nel browser) ne' protegge da chi ha accesso agli strumenti del browser.

### 2.5 Pagina "Lavoro senza rete" e menu
- Senza login il menu laterale non mostra piu' lo showcase (voci che richiedono la rete) quando c'e' un'identita' offline valida e la rete manca o si e' nelle pagine del lavoro senza rete: mostra "Lavoro senza rete", le azioni registrate dai moduli e, a rete tornata, "Accedi" (`AppComponent.menuSenzaRete`). La pagina mostra azioni, code da inviare e il pulsante "Accedi" a rete tornata.

## 3. Interfaccia per i moduli

**Server**
- Endpoint di invio: `[OfflineDeviceOnly]` al posto di `[Authorize]`. L'utente è `CurrentUserId`, l'azienda `CurrentCompany` come sempre. Esempio: `OfflineAccess/OfflineDevicePing`.
- Mai fidarsi del client: l'invio si convalida come una chiamata normale dell'utente; la credenziale non ha altri permessi.

**Client**
- `OfflineUiService` (registro, vuoto in Infrastructure): un modulo aggiunge un fornitore `iOfflineUiProvider` (`offline-ui-<ramo>.service.ts`, nell'elenco `fornitori`, come `RequestUiService`) oppure `Register(fornitore)` a runtime.
  - `Actions`: `{ key, title (transloco), description?, icon?, url }`: voci della pagina «Lavoro senza rete» e del menu senza login. La route del modulo si protegge con **`offlineIdentityGuard`** (non `authenticatedGuard`).
  - `Senders`: `{ key, title, pending(), send(context) }`: chiamato a rete tornata (e dopo il login) con `context.identity` (`userId`: inviare **solo** gli elementi di quell'utente) e `context.http.post(path, body)`; deve restituire `{ sent, failed }` e non lanciare.
- **Rotte offline di un modulo** (senza guardie proprie): `RouteService` aggiunge `applicationGuard` a tutte le rotte del modulo. Per le pagine che devono aprirsi anche senza login basta marcare la rotta:
  `{ path: 'xxxoffline', loadChildren: ..., data: { offline: true }, canActivate: [offlineIdentityGuard] }`
  - senza login, con identita' offline valida (e PIN, se attivo) `applicationGuard` lascia passare; con login vale come oggi (applicativo attivo per l'azienda). Senza identita' o con il PIN annullato/bloccato: login.
  - le guardie di ruolo che il modulo mette sulla rotta bloccano senza login: per la rotta offline si usa `offlineIdentityGuard`, oppure `offlineOr(RoleGuard4User)` per mantenere il ruolo quando si e' collegati (senza login vale l'identita' offline). Non serve piu' un guard proprio messo per primo ne' segnare l'applicativo attivo a mano.
  - e' un aiuto all'interfaccia: ogni invio lo ricontrolla il server (credenziale, ruolo, applicativo).
  - Adeguamento di Presenze (non fatto qui): togliere `attendanceOfflineGuard`, mettere `data: { offline: true }` e `canActivate: [offlineOr(RoleGuard4User)]` sulle tre rotte `*offline`.
- `OfflineHttpService.post(path, body)` / `Headers()`: chiamate con la credenziale (`NVX_OFFLINE_CREDENTIAL` nell'interceptor: niente `Authorization`, nessun dialog errori, un 401 toglie solo l'identità, non fa il logout).
- `OfflineService.IsOnline` / `Online$`; `OfflineStoreService.Identity` (utente e nome per le pagine offline).
- La coda e i dati dei moduli sono dei moduli: la parte comune non li cancella mai.

## 4. Decisioni

| # | Decisione | Scelta |
|---|---|---|
| OFF-D1 | Attivazione per azienda | Attivo di default (beta); l'HR lo spegne |
| OFF-D2 | Durata | 30 giorni, rinnovata a ogni login (nuovo token a ogni login) |
| OFF-D3 | Logout | Solo il logout **esplicito** (`/logout`, uscita dalla pagina di impersonificazione) revoca sul server e cancella sul dispositivo; una sessione scaduta (401) non tocca la credenziale, altrimenti chi resta senza rete non potrebbe più lavorare. Cambio utente: la nuova registrazione sostituisce la precedente (stesso `DeviceId`) |
| OFF-D4 | Impersonificazione | Nessuna credenziale mentre si impersona; «I miei dispositivi» e il logout riguardano l'utente del login |
| OFF-D5 | Intestazione | `X-Offline-Credential`, non `Authorization`: separa nettamente le due autenticazioni |
| OFF-D6 | Rilevare la rete | `navigator.onLine` + prova del server (`IsServerReachable`) all'apertura del login |
| OFF-D7 | PIN locale | Per azienda, spento di default; 4-6 cifre; sul dispositivo solo PBKDF2 con sale, il server non lo conosce; 5 tentativi poi si cancella l'identita' (non le code); sblocco in memoria per la sessione della pagina |
| OFF-D8 | Rotte offline dei moduli | `data: { offline: true }` letto da `applicationGuard` + `consentiOffline` comune; i moduli non hanno guardie proprie |
| OFF-D9 | Menu senza login | Con identita' offline: solo "Lavoro senza rete", azioni dei moduli e "Accedi" (a rete tornata), non lo showcase |

## 5. Punti aperti
- Service worker: collegato (solo produzione). Le traduzioni con `?v=<build>` sono servite dalla cache perché il service worker confronta il percorso senza query; da provare nel browser con rete spenta.
- Provare nel browser (login, registrazione, spegnimento rete, ritorno rete, revoca) e con un database reale: non fatto.
- PIN: uno sblocco ricordato oltre la sessione della pagina (o un blocco per inattivita') non e' previsto; da valutare dopo le prove sul campo.
- Contatore dei tentativi falliti in memoria: con più istanze del server ognuna conta per conto suo.

## 6. Checklist

- [x] Analisi (questo documento)
- [x] Tabelle `OfflineDevice` e `OfflineCompanySetting`, repository, migration `AddOfflineAccess` (`has-pending-model-changes` pulito)
- [x] API `Registra`, `Revoca`, «I miei dispositivi», revoca dell'HR, impostazione dell'azienda, `Ping`
- [x] Revoca automatica a cambio password, disattivazione utente, spegnimento funzione (più security stamp alla verifica)
- [x] Schema `DeviceOffline`, policy, attributo `[OfflineDeviceOnly]`, intestazione dedicata
- [x] Nessun JWT emesso a una richiesta con credenziale offline
- [x] Limite di frequenza e blocco dei tentativi falliti; token fuori dai log
- [x] Messaggi server it/en (resx)
- [x] Client: store, servizio, registro `OfflineUiService`, helper HTTP, guardie, interceptor
- [x] Client: registrazione dopo il login, revoca al logout esplicito
- [x] Client: avvio senza rete (`/offlinework`), login con «serve la rete per il primo accesso»
- [x] Client: «I miei dispositivi», revoca dell'HR nella scheda utente, impostazione dell'azienda, testi it/en
- [x] Build server e client (sviluppo e produzione)
- [x] Service worker (`@angular/service-worker` 22.2.1, solo configurazione `production`, `ngsw-config.json` senza cache delle API) e avviso «nuova versione disponibile» (`OfflineUpdateService`, SwUpdate, it/en); la build di produzione genera `ngsw.json`
- [x] PIN locale: `PinRequired` nell'impostazione d'azienda (migration `AddOfflinePinRequired`, `has-pending-model-changes` pulito), scelta alla registrazione, impronta PBKDF2 sul dispositivo, richiesta nel punto unico, blocco a 5 tentativi, cambio da «I miei dispositivi», testi it/en
- [x] Pagina e menu «Lavoro senza rete» senza login: solo azioni registrate e «Accedi» a rete tornata
- [x] Rotte offline dei moduli: `data: { offline: true }` in `applicationGuard`, `consentiOffline`, `offlineOr` (documentato in 3)
- [x] Manuale utente (Manuals, it/en): «Lavorare senza rete», «I miei dispositivi» (PIN e revoca), «Lavoro senza rete» (impostazione), anche nelle guide
- [x] Build server, `has-pending-model-changes` e client (sviluppo e produzione) dopo il PIN
- [x] Adeguamento di Presenze alla rotta offline comune (ramo Presenze, fatto il 28/11/2026)
- [x] Prova nel browser (service worker offline, PIN, blocco, menu senza rete) su copia del database di sviluppo: 28/11/2026, Chrome headless, tutti gli scenari ok. Dopo la prova: nuovo tentativo periodico della coda (ogni minuto) e messaggio della pagina «Lavoro senza rete» a rete tornata secondo identità e coda. Resta la prova su un telefono vero
