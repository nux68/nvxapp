# Monitoraggio dell'utilizzo per il SuperUser — analisi

Ramo **Infrastructure**. Strumenti con cui il **SuperUser** e gli **amministratori di piattaforma** (Admin e PowerAdmin,
stesso livello del SuperUser) vedono **cosa** viene usato
(applicativi, pagine, funzioni, assistente) e **come** (quando, da quale dispositivo, con quali tempi ed errori).

**Decisioni dell'utente (03/12/2026)**: statistiche d'uso **solo per azienda** (nessun dettaglio per persona, salvo accessi
e operazioni delicate); tutte le funzioni in un **menu dedicato "Monitoraggio"**, visibile a SuperUser, PowerAdmin e Admin.

Collegati: `ANALISI_INFRASTRUCTURE_SICUREZZA.md` (SIC-06 tentativi di accesso, SIC-23 dati personali nei log, SIC-33
pannello Hangfire), `ANALISI_INFRASTRUCTURE_LICENZE.md` (quota AI), `ANALISI_INFRASTRUCTURE_MCP.md` (`McpCallLog`),
`ANALISI_INFRASTRUCTURE_CANCELLAZIONE.md` (`DeletionLog`), `ANALISI_INFRASTRUCTURE_DOCKER.md` (volumi e log).

---

## 1. Obiettivo

Il SuperUser deve poter rispondere, senza aprire il database o i file di log, a domande come:

- quante aziende e quanti utenti usano davvero la piattaforma (oggi, questa settimana, questo mese) e quali sono ferme;
- quali applicativi, pagine e funzioni si usano di più e quali quasi mai (licenze pagate ma non usate);
- da quali dispositivi si lavora (PC, telefono, app installata, offline), in quali orari;
- quanto si usa l'assistente (chat e voce), cosa non capisce, quanto costa;
- dove l'applicazione è lenta o va in errore, se i job notturni sono riusciti, se il sistema è in salute;
- chi è entrato, da dove, chi ha "lavorato come" un altro utente, chi ha fatto operazioni delicate.

## 2. Situazione attuale (verificata nel codice)

| Area | Cosa c'è | Cosa manca |
|---|---|---|
| Ruolo | `RoleCode.SuperUser`; controllo nei servizi con `IApplicationActivationAuthorizer.IsSuperUserAsync()` (usa l'utente del login, non l'impersonato); guard client `RoleGuard4SuperUser`; menu `Pages4SuperUser` | nessuna policy per ruolo sui controller (SIC-33); `aiaccesslog` è visibile con il solo login |
| Log tecnico | Serilog su console e file `Logs/nvxapp.log` (10 MB × 200 file); sink Postgres `log.Logs` predisposto ma spento (`LogOnDB=false`); `LogSanitizer` | nessuna consultazione dall'app, nessuna scadenza (SIC-23) |
| Richieste HTTP | — | nessun middleware di misura, niente OpenTelemetry, health check o metriche |
| Accessi | `OfflineDevice.LastUsedAt` (solo dispositivi offline) | nessuno storico login, nessun "ultimo accesso" sull'utente, nessuna traccia di "lavora come" (solo i rifiuti nel log) |
| Audit | `DeletionLog`, `McpCallLog` (con utente del login, durata, esito), `Doc_Log`, `Dip_GG_FormuleLog`, `CompanyStorageHistory`; su ogni entità `CreationDate`, `ModifiedDate`, `ChangeUser` | registro generale delle operazioni delicate |
| Assistente | `AiConsumoMensile` (domande per azienda e mese); frasi non capite scritte nel log | intenti usati, canale (voce/testo), token e costo, tempi di risposta |
| Job | job di manutenzione in `nvxapp.server/Utility`; Hangfire spento | storico esiti consultabile |
| Email | `Pag_InvioEmail` (solo pagamenti) | registro generale degli invii |
| Infrastruttura | compose con Postgres, RabbitMQ, Caddy; log Docker limitati | nessuno strumento di monitoraggio (Grafana, Seq, Prometheus) |

Conclusione: oggi **non esiste alcun dato d'uso** (pagine, funzioni, accessi). Vanno prima **raccolti**, poi mostrati.

## 3. Strumenti proposti

Ogni strumento è una scheda della nuova pagina **Monitoraggio** del SuperUser (§6). Priorità: **A** prima versione,
**B** subito dopo, **C** quando servirà.

### M1 — Registro accessi (A)

- Ogni **login** riuscito o fallito, **logout**, rinnovo con dispositivo offline, inizio e fine di **"lavora come"**.
- Dati: data e ora, utente (e utente del login se impersona), azienda, esito e motivo del rifiuto, IP, tipo di
  dispositivo e browser (dal user agent, riassunto: "Android · Chrome · app installata"), canale (web, app installata, offline, MCP).
- Sull'utente: **ultimo accesso** (data e dispositivo), mostrato anche nell'elenco utenti.
- Viste: elenco filtrabile; tentativi falliti raggruppati per utente e per IP (aiuta SIC-06); utenti mai entrati.

### M2 — Utilizzo di applicativi, pagine e funzioni (A)

- **Client**: a ogni cambio di pagina (router `NavigationEnd`) si registra un evento con la **rotta** (es. `/timesheetpoweradmin`,
  senza parametri né id), l'applicativo e il tipo di dispositivo. Gli eventi si accumulano e partono **a gruppi**
  (ogni 30 secondi, alla chiusura con `sendBeacon`); offline restano in coda.
- **Server**: le funzioni "di valore" (timbratura, richiesta di giustificativo, export paghe, firma, caricamento
  documento, comando dell'assistente…) registrano un evento con un **codice funzione** fisso, non con i dati.
- **Aggregazione giornaliera** (job notturno): per giorno × azienda × applicativo × pagina/funzione × ruolo → numero di
  eventi e **utenti distinti**. Gli eventi singoli si cancellano dopo 90 giorni, gli aggregati restano 24 mesi.
- Viste: utenti attivi giornalieri / settimanali / mensili; aziende attive e **aziende ferme da N giorni**; classifica di
  applicativi, pagine e funzioni; **applicativi con licenza attiva ma non usati**; orari e giorni di utilizzo;
  dispositivi (PC / telefono / tablet, browser / app installata).
- Il traffico del SuperUser e quello in "lavora come" si **escludono** dalle statistiche (si marcano, non si buttano).

### M3 — Cruscotto riassuntivo (A)

Prima scheda della pagina: numeri chiave del periodo con confronto col periodo precedente (utenti attivi, aziende attive,
accessi, errori, domande all'assistente), andamento giornaliero, le 10 aziende più attive e quelle ferme, gli
applicativi più usati. Filtri comuni a tutte le schede: **periodo**, **centro → studio → azienda**, **applicativo**.
Da ogni azienda si apre la **scheda azienda** (utilizzo, licenze, accessi, assistente, errori di quell'azienda).

### M4 — Assistente e MCP (B)

- Per ogni comando: intento riconosciuto o "non capito", canale (testo / voce), pagina di partenza, durata, esito,
  **token** in ingresso e uscita del modello e **costo stimato** (prezzi per modello in configurazione).
- Le **frasi non capite** passano dal log a una tabella: servono a migliorare gli intenti. Si salvano **solo** se
  l'azienda non lo ha disattivato e con nomi propri e numeri mascherati.
- Viste: intenti più usati, percentuale di non capiti, costo per azienda e per mese a confronto con la quota
  (`AiConsumoMensile`), tempi di risposta. MCP: la pagina `aiaccesslog` esistente diventa una scheda, protetta per ruolo.

### M5 — Prestazioni ed errori (B)

- **Middleware** leggero sul server: per ogni API durata ed esito, aggregati al minuto per endpoint (numero, errori
  4xx/5xx, tempo medio e 95° percentile). Nessun corpo della richiesta.
- **Errori del client**: un `ErrorHandler` Angular invia gli errori non gestiti (messaggio, pagina, versione dell'app,
  browser), raggruppati per firma per non riempire la tabella.
- **Errori del server**: ogni eccezione non gestita in una tabella con firma, conteggio, prima e ultima volta, e il
  `GuidCall` per ritrovarla nel file di log.
- Viste: endpoint più lenti, più chiamati, con più errori; errori nuovi dall'ultimo rilascio.

### M6 — Salute del sistema e job (B)

- **Health check** (`/health`, non pubblico o con token): database, RabbitMQ, spazio disco dei volumi, coda email,
  versione e ora di avvio dell'app. Caddy o un controllo esterno possono interrogarlo.
- **Storico dei job**: ogni esecuzione (inizio, fine, esito, elementi trattati, errore). Vista "ultimi giri" con semaforo.
- **Utenti collegati ora**: conteggio delle connessioni SignalR attive per azienda (dalle connessioni dell'hub), senza
  rimandare nomi a tutti i client (SIC-13).

### M7 — Registro operazioni delicate (B)

Tabella unica di audit per: "lavora come", cambi di ruolo e di permessi, attivazione/disattivazione di licenze e
applicativi, cancellazioni (si collega a `DeletionLog`), export paghe, modifiche di configurazione, token MCP creati o
revocati, dispositivi offline revocati. Sempre con **utente del login** e utente effettivo. Non modificabile dall'app.

### M8 — Avvisi (C)

Regole con soglia, controllate da un job: picco di errori 5xx, molti accessi falliti dallo stesso IP, job fallito,
quota AI all'80%, disco quasi pieno, azienda pagante ferma da 30 giorni. L'avviso arriva come **notifica** e/o **email**
al SuperUser; in più un **riepilogo settimanale** (riusa il meccanismo del digest).

### M9 — Strumenti esterni (C, facoltativo)

Per l'analisi tecnica fine (tracce, log in tempo reale) si può aggiungere **OpenTelemetry** al server e un servizio
nel compose (**Seq** per i log, oppure Grafana + Prometheus + Loki). Sono strumenti da sistemista, non sostituiscono le
schede M1–M7, che sono legate ad aziende, licenze e applicativi e restano dentro l'app.

## 4. Decisioni proposte

| # | Decisione | Motivo |
|---|---|---|
| D1 | Strumenti **dentro l'app** (pagine SuperUser), strumenti esterni solo facoltativi (M9) | i dati utili sono di business (aziende, licenze, applicativi); nessun servizio in più da gestire sul VPS |
| D2 | Tabelle in uno **schema `monitor`** dedicato, fuori dai tenant (come `log`) | statistiche trasversali alle aziende; conservazione e backup separabili |
| D3 | Si registrano **rotte, codici funzione, esiti e tempi**, mai i **contenuti** (dati dei dipendenti, testi, importi, parametri) | privacy (SIC-23) e volumi contenuti |
| D4 | Scrittura **in differita**: gli eventi vanno in una coda in memoria (`Channel`) e un servizio in background li scrive a gruppi | nessun rallentamento delle richieste; se la coda è piena gli eventi si scartano (contatore degli scartati) |
| D5 | **Aggregati giornalieri** + eventi singoli con scadenza | consultazione veloce anche su mesi; tabelle piccole |
| D6 | Conservazione: eventi d'uso 90 giorni, accessi 12 mesi, audit 24 mesi, aggregati 24 mesi, errori 90 giorni; tutto configurabile | proporzionalità (GDPR) e disco |
| D7 | **Deciso**: utilizzo, assistente, prestazioni **solo aggregati per azienda** (utenti distinti, conteggi); il dettaglio per persona solo in M1 (accessi) e M7 (operazioni delicate), per sicurezza e assistenza | vedi §7: lo strumento non deve diventare un controllo dell'attività dei lavoratori |
| D8 | **Deciso**: menu dedicato **"Monitoraggio"** (sezione di primo livello come "Assistenza") visibile a **SuperUser, PowerAdmin e Admin**; gli amministratori di centri, studi e aziende non lo vedono | strumenti di piattaforma |
| D9 | Protezione su due livelli: guard client `RoleGuard4Admin` (SuperUser o gruppo Admin, come le pagine Admin) e controllo nel servizio sul ruolo dell'utente corrente (SuperUser, PowerAdmin, Admin) su ogni endpoint | oggi i controller non hanno policy per ruolo |
| D10 | Il traffico del SuperUser e in "lavora come" è **marcato ed escluso** dalle statistiche | altrimenti l'assistenza falsa i numeri |
| D11 | Interruttore generale `Monitoring:Enabled` e uno per ciascun gruppo (accessi, utilizzo, prestazioni, assistente) | si può spegnere senza rilasciare |

## 5. Modello dati (schema `monitor`)

| Tabella | Contenuto principale | Scadenza |
|---|---|---|
| `AccessEvent` | data, IdUser, IdUserLogin, IdCompany, tipo (login, login fallito, logout, lavora come inizio/fine, offline), motivo, IP, dispositivo, browser, canale | 12 mesi |
| `UsageEvent` | data, IdUser, IdCompany, applicativo, tipo (pagina / funzione), codice (rotta o codice funzione), dispositivo, marcato SuperUser/impersona | 90 giorni |
| `UsageDaily` | giorno, IdCompany, applicativo, codice, ruolo, dispositivo, eventi, utenti distinti | 24 mesi |
| `AssistantEvent` | data, IdUser, IdCompany, intento o "non capito", canale, pagina, durata, esito, token in/out, costo stimato, modello | 90 giorni (aggregato in `UsageDaily`) |
| `AiCallEvent` | data, IdCompany, provider, modello, tipo (chat / visione), token in/out, esito, durata, origine | 90 giorni (aggregato in `AiUsageDaily`, 24 mesi) |
| `UnrecognizedPhrase` | data, IdCompany, testo mascherato, pagina | 90 giorni |
| `ApiStatMinute` | minuto, endpoint, chiamate, errori 4xx, errori 5xx, tempo medio, p95 | 30 giorni (poi orario) |
| `ErrorGroup` | firma, origine (server / client), messaggio, prima e ultima volta, conteggio, ultimo `GuidCall`, versione | 90 giorni |
| `JobRun` | job, inizio, fine, esito, elementi, errore | 90 giorni |
| `AuditEvent` | data, IdUserLogin, IdUser, IdCompany, operazione, oggetto (tipo e id), riassunto senza dati personali | 24 mesi |
| campo `LastAccessAt` / `LastAccessDevice` su `ApplicationUser` (public) | ultimo accesso | — |

Accesso solo tramite repository in `nvxapp.server.data/Repositories` (regola del progetto); un `MonitorDbContext` (o
il `PublicDbContext`) con le proprie migration. Pulizia con un job notturno `JobMonitorCleanup` che fa anche
l'aggregazione di `UsageDaily`.

## 6. Pagine e menu

- Sezione di menu dedicata **Monitoraggio** (`Pages4Monitoring`, dopo gli applicativi e prima di "Assistenza"), una voce
  per scheda: Riepilogo (`/monitoring/summary`), Utilizzo (`/monitoring/usage`), Accessi (`/monitoring/access`),
  Assistente (`/monitoring/assistant`), Prestazioni ed errori (`/monitoring/performance`), Sistema e job
  (`/monitoring/system`), Operazioni delicate (`/monitoring/audit`). Una sola pagina, la scheda dipende dalla rotta.
- Filtri in alto comuni (periodo, centro/studio/azienda, applicativo); grafici con lo stile esistente; esportazione in Excel.
- Dalla lista aziende e dalla lista utenti: link a "Utilizzo di questa azienda" / "Accessi di questo utente".
- Testi it/en, voce nel manuale del SuperUser.

## 7. Privacy e lavoratori (da decidere prima dello sviluppo)

- I dati d'uso riguardano i **dipendenti delle aziende clienti**: per la piattaforma il gestore è **responsabile del
  trattamento** per conto delle aziende. Va indicato nell'informativa e nel contratto (finalità: sicurezza, assistenza,
  miglioramento del servizio, statistiche aggregate).
- Lo strumento **non** deve permettere di controllare l'attività del singolo lavoratore (art. 4 dello Statuto dei
  lavoratori): da qui D7 (deciso), e il dettaglio per persona limitato ad accessi e operazioni delicate.
- Gli eventi d'uso conservano l'utente solo per contare gli **utenti distinti**; nessuna vista li mostra per persona.
- Minimizzazione: niente contenuti (D3), IP conservati 12 mesi (eventualmente troncati nelle statistiche), scadenze (D6).
- Le stesse regole vanno applicate al log su file esistente (SIC-23), altrimenti il monitoraggio ordinato convive con un
  log disordinato pieno di dati.
- Da confermare con il consulente privacy prima dei punti M2 e M4.

## 8. Fasi e stime

| Fase | Contenuto | Stima |
|---|---|---|
| F1 | Schema `monitor`, coda in differita, `AccessEvent` e ultimo accesso (M1), pagina con schede Riepilogo e Accessi | M |
| F2 | Raccolta pagine dal client e funzioni dal server, aggregazione notturna, scheda Utilizzo e scheda azienda (M2, M3) | M-G |
| F3 | Assistente e MCP (M4) | S-M |
| F4 | Middleware tempi, errori client e server, health check, storico job, utenti collegati (M5, M6) | M |
| F5 | Registro operazioni delicate (M7) | M |
| F6 | Avvisi e riepilogo settimanale (M8); eventuale OpenTelemetry + Seq (M9) | S-M |

## 9. Rischi

- **Prestazioni**: una scrittura per ogni richiesta rallenterebbe tutto → coda in differita e scrittura a gruppi (D4).
- **Crescita delle tabelle** → aggregati e scadenze (D5, D6), indici su data e azienda.
- **Privacy e lavoratori** → §7; senza la decisione si rischia uno strumento non utilizzabile.
- **Dati falsati** da assistenza e prove → marcatura ed esclusione (D10).
- **Accesso ai dati di tutte le aziende**: le schede sono il punto più sensibile della piattaforma → D9, e conviene
  chiudere prima SIC-33 (policy per ruolo).
- **Client offline**: gli eventi in coda possono arrivare in ritardo → si usa l'ora dell'evento, non quella di arrivo.

## 10. Implementazione (03/12/2026)

| Parte | Dove |
|---|---|
| Tabelle (schema `monitor`), migration `AddMonitoring`, ultimo accesso su `AspNetUsers` | `Entities/Public/Monitor.cs`, `PublicDbContext_Infrastructure.cs` (`Gen_Monitor`), `Repositories/Public/MonitorRepository.cs` |
| Coda in memoria (eventi, contatori API, utenti collegati, dispositivo dal user agent) | `nvxapp.server.service/Helpers/MonitorQueue.cs` |
| Scrittura a gruppi, azienda e ruolo dell'utente, esclusione del SuperUser | `nvxapp.server/Utility/MonitorWriterService.cs` |
| Aggregato giornaliero e pulizia a scadenza (ogni ora / una volta al giorno) | `MonitorMaintenanceService.cs` |
| Middleware `/api`: tempi ed esiti per endpoint, **operazioni** (chiamate che non sono letture) per azienda, **operazioni delicate** con regole sui nomi (delete, export, revoke, licenze, applicativi, utenti...); `/health` | `MonitorEndpoint.cs` (valgono anche per i controller dei rami degli applicativi) |
| Accessi: login riusciti e falliti, "lavora come" (anche come operazione delicata); uscita e fine sessione dal client | `AccountService` (`RegistraAccesso`, `RegistraLavoraCome`), `MonitoringService.MonitoringTrack` |
| Errori tecnici del server (in `ServiceBase.ExecuteAction`) e del browser (`MonitorErrorHandler`) raggruppati per firma | `ServiceBase.RegistraErrore`, `monitor-error-handler.ts` |
| Assistente: comandi eseguiti (intento, esito, durata, testo o voce) e frasi non capite mascherate | `ChatAIService.RegistraComando`, campo `Channel` di `ChatAIInModel` |
| Job: esiti di spazio file, licenze, pagamenti, scadenzario, pulizia file e del monitoraggio | `MonitorQueue.Job` nei servizi di `nvxapp.server/Utility` |
| Utenti collegati ora | `SignalRHub` (`MonitorQueue.Connected/Disconnected`) |
| Viste e controllo del ruolo (SuperUser, PowerAdmin, Admin) | `MonitoringService`, `MonitoringController` |
| Client: pagine visitate a gruppi (fetch con keepalive, fuori dall'interceptor), intestazione `X-Nvx-Display` (app installata / browser) | `monitor-tracker.service.ts`, `http-interceptor.ts` |
| Menu dedicato "Monitoraggio" (7 voci), rotta `monitoring/:scheda`, pagina unica con filtri comuni ricordati nel browser | `main-menu-infrastructure.service.ts` (`Pages4Monitoring`), `app.component.ts`, `pages/infrastructure/monitoring-page` |
| Configurazione `Monitoring:*` (interruttori e giorni di conservazione), testi it/en, manuale | `appsettings.json`, `InfrastructureMessages`, `assets/i18n/infrastructure`, `Manuals/infrastructure.*.md` |

**Scelte fatte in implementazione**
- Le "funzioni usate" (M2) sono ricavate **in automatico** dalle chiamate al server che non sono letture (`Controller/Azione`): niente
  codici da aggiungere a mano nei rami degli applicativi. L'applicativo si ricava dalla cartella del controller quando c'e'
  (es. `GestionePresenze`); per le pagine dalla voce di menu.
- Le operazioni delicate (M7) sono riconosciute con regole sui nomi di controller e azioni, piu' "lavora come" e il registro
  delle cancellazioni gia' esistente (`DeletionLog`), mostrato nella stessa scheda.
- I tempi delle API sono di tutta la piattaforma (non per azienda); gli errori si filtrano per azienda.
- Token e modello delle chiamate AI: vedi il paragrafo 10b.

### 10b. Utilizzo AI, modelli e token (04/12/2026)

- Entita' `Mon_AiCallEvent` (schema `monitor`): data, azienda (null = sistema o job senza azienda), provider, modello, tipo
  (chat o visione), token in e out (null se il provider non li comunica: non si stimano), esito, durata in ms, origine
  (nome dello schema JSON della funzione, oppure `chat`). Nessun utente (D7) e nessun contenuto del prompt.
- Scrittura in differita come gli altri eventi (`MonitorQueue.AiCall`, interruttore `Monitoring:Ai`). Le chiamate fallite si
  registrano con esito errore e token null. Il comportamento delle chiamate e la quota non cambiano.
- Registrate due strade: `LlmClient` (tutti i moduli, tramite `ILlmClient`; il tipo e' visione quando c'e' l'immagine) e il
  percorso diretto di `ChatAIService` (Groq, DeepSeek, OpenRouter, Ollama), origine `chat`. I token si leggono da `usage`
  (`prompt_tokens`, `completion_tokens`) e, per Ollama, da `prompt_eval_count` e `eval_count`.
- Aggregato giornaliero `Mon_AiUsageDaily` (giorno, azienda, provider, modello, tipo, chiamate, errori, token in, token out):
  stesso job orario di `Mon_UsageDaily`; i totali sopravvivono alla pulizia degli eventi (`Monitoring:Retention:AiCalls`, 90
  giorni; l'aggregato segue `Daily`, 730).
- Scheda Utilizzo, due tabelle che rispettano periodo e filtri azienda/studio/centro (non il filtro applicativo): totali per
  modello e, per azienda, chiamate chat, chiamate visione e token in/out/totali, ordinate per token; le chiamate senza azienda
  compaiono come "Sistema". Stessa visibilita' della scheda (SuperUser, PowerAdmin, Admin; senza filtro azienda si vedono tutte).
  Nessun costo stimato.
- Le tabelle `monitor.*` non si puliscono alla cancellazione di un'azienda (voluto: gli eventi restano leggibili dopo la
  cancellazione, nessuna chiave esterna); idem per i nuovi log.
- Migration: `MonitorAiUsage` (PublicDbContext).

## 11. Checklist

- [x] 1. Decisioni D7 (solo per azienda) e D8 (menu dedicato) confermate dall'utente il 03/12/2026; le altre applicate come proposte
- [ ] 2. Verifica privacy (§7) con il consulente: informativa, ruolo di responsabile, limiti del dettaglio per persona
- [x] 3. Schema `monitor`, migration, repository; coda in differita con servizio in background
- [x] 4. Interruttori `Monitoring:*` e conservazione `Monitoring:Retention:*` in configurazione
- [x] 5. M1: login, login falliti, uscita/fine sessione, lavora come; `LastAccessAt` sull'utente
- [ ] 5b. M1: accessi con la credenziale offline (oggi solo `OfflineDevice.LastUsedAt`)
- [x] 6. Menu dedicato "Monitoraggio" (guard `RoleGuard4Admin`, controllo nel servizio), testi it/en
- [x] 7. Scheda Accessi (elenco, falliti per utente e indirizzo, dispositivi, mai entrati)
- [x] 8. M2: pagine visitate dal client a gruppi (coda offline, invio alla chiusura)
- [x] 9. M2: operazioni ricavate dalle chiamate al server (vale per tutti i rami)
- [x] 10. Aggregato giornaliero `Mon_UsageDaily` e pulizia a scadenza
- [x] 11. Scheda Utilizzo con elenco aziende (clic = utilizzo dell'azienda), licenze attive non usate, aziende ferme
- [x] 12. M3: Riepilogo con confronto col periodo precedente e filtri comuni
- [x] 13. M4: comandi dell'assistente, testo/voce, frasi non capite mascherate, quota, strumenti MCP
- [x] 13b. M4: token e modello delle chiamate AI (costo stimato escluso per decisione)
- [x] 13c. `Mon_AiCallEvent` e `Mon_AiUsageDaily`, migration `MonitorAiUsage`, scrittura in differita, aggregato e pulizia
- [x] 13d. Registrazione in `LlmClient` e nel percorso diretto di `ChatAIService` (tutti i provider), token da `usage`
- [x] 13e. Scheda Utilizzo: utilizzo AI per modello e per azienda (it/en), manuale
- [ ] 13f. Prova con chiamate reali per ogni provider (campo `usage` e tempi) e con volumi reali
- [x] 14. M5: tempi per endpoint, errori del server e del browser raggruppati
- [x] 15. M6: `/health`, storico job, utenti collegati ora, disco, memoria, coda
- [x] 16. M7: operazioni delicate (regole sui nomi, lavora come, cancellazioni)
- [ ] 17. M8: avvisi a soglia e riepilogo settimanale
- [ ] 18. M9 (facoltativo): OpenTelemetry e Seq nel compose
- [ ] 19. Esportazione Excel delle schede (manuale fatto)
- [ ] 20. Prova con dati reali: volumi delle tabelle e tempi delle richieste prima e dopo
