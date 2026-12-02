# Analisi: pubblicazione di nvxapp su VPS (DEV, TEST, PROD)

> Analisi del 02/12/2026, branch `Infrastructure_Dev` (worktree `wt_pubblicazione`, ramo `Infrastructure_Dev_pubblicazione`). **Solo documento: nessuna modifica a Dockerfile, compose, profili o codice.**
>
> Parte da `ANALISI_INFRASTRUCTURE_DOCKER.md` (di seguito **DOCKER**) e non ne ripete il contenuto: Dockerfile, compose per profilo, segreti `NVXAPP_*`, file di ambiente, profilo Visual Studio `DockerLocale`, preparazione del VPS (§9) e rilascio/rollback a un solo ambiente (§10.2, §10.3) sono lì. I rilievi di sicurezza dell'applicazione sono in `ANALISI_INFRASTRUCTURE_SICUREZZA.md` (di seguito **SICUREZZA**, codici `SIC-xx`).

**Stato al 02/12/2026: 0 punti su 46 svolti.** Tabella di stato e checklist in fondo (§16).

Regola di scrittura: il documento sta in un repository. Niente token, password, chiavi o indirizzi IP reali; dei comandi si indica solo il tipo di operazione.

## 1. Stato attuale (cosa c'è già)

| Cosa | Dove | Note per questa analisi |
|---|---|---|
| Immagine unica dell'app (Angular + .NET), nessuna configurazione dentro | `Dockerfile`; DOCKER §6, §7 | Va bene per la promozione tra ambienti: la differenza è solo nelle variabili `NVXAPP_*`. |
| Compose base + override `local` e `prod` | `docker-compose.yml`, `.local.yml`, `.prod.yml`, `.devdb.yml`; DOCKER §7 punto 9 | Il base ha `name: nvxapp` fisso e Postgres 15, RabbitMQ `3-management`, volumi `pg_data`, `rabbit_data`, `nvxapp_logs`, `nvxapp_files`. Il `prod` include Caddy **dentro** lo stesso progetto: pensato per un ambiente solo. |
| Caddy | `docker/Caddyfile` (VPS), `docker/Caddyfile.local` (PC) | Un solo dominio `{$APP_DOMAIN}`, Let's Encrypt automatico, WebSocket SignalR inclusi. |
| File di ambiente | `.env.example`, `DockerLocale.env`, `DockerVps.env` (fuori da git) | Variabili chiave: `COMPOSE_FILE`, `NVXAPP_TAG`, `POSTGRES_PASSWORD`, `RABBITMQ_PASSWORD`, `APP_PUBLIC_URL`, `APP_DOMAIN`, `ACME_EMAIL`. |
| Profilo Visual Studio | `nvxapp.server/Properties/PublishProfiles/DockerLocale.pubxml` | Publish su cartella + target `DockerLocaleComposeUp` (`docker compose --env-file DockerLocale.env up -d --build`). Controlla che Docker risponda e che esista il file di ambiente. |
| Trasferimento immagine al VPS | DOCKER §9.2, §10.2 | Oggi `docker save` + `scp`; il registry è citato ma non scelto. |
| Migration all'avvio | `DatabaseInitializer`; DOCKER punto 10 | Già presenti. Con più ambienti e rilasci frequenti serve un dump prima di ogni rilascio PROD (§9). |
| Hardening e backup del VPS | DOCKER §9.3, §9.4 | Elenco di base già scritto; qui si estende a tre ambienti e a PROD fuori dal VPS. |
| Pipeline GitHub (`.github/`) | assente | Nessun workflow oggi. |
| Rilievi di sicurezza aperti | SICUREZZA §2.3, §3 | 3 critici (SIC-01, 02, 03) e 4 alti: bloccano PROD (§12). |

**Nota di coerenza**: DOCKER cita .NET 10 nel testo, ma il `Dockerfile` e il profilo `DockerLocale` usano `sdk:11.0` / `aspnet:11.0` e `net11.0`. Per una pipeline conta il `Dockerfile`: va fissato con un tag preciso (§4) e allineata la documentazione.

## 2. Architettura proposta

Un VPS, un Caddy unico con 80/443, tre ambienti isolati come **tre progetti compose** separati.

```
Internet ──80/443──> [ proxy: Caddy ]  (progetto compose "nvx-proxy", rete "edge")
                        │  dev.dominio   (accesso protetto)  ──> nvx-dev-app:8080
                        │  test.dominio  (accesso protetto)  ──> nvx-test-app:8080
                        │  app.dominio   (pubblico)          ──> nvx-prod-app:8080

progetto "nvx-dev"   rete interna nvx-dev    : app + postgres(DEV)  + rabbitmq  + volumi propri
progetto "nvx-test"  rete interna nvx-test   : app + postgres(TEST) + rabbitmq  + volumi propri
progetto "nvx-prod"  rete interna nvx-prod   : app + postgres(PROD) + rabbitmq  + volumi propri

Registry privato (GHCR):  nvxapp:<versione>-<data>   ← una sola immagine, promossa DEV → TEST → PROD
Accessori sul VPS:        runner GitHub (§8), utente/container Claude (§9), job di backup (§10)
```

Principi:

- **Una immagine, tre ambienti.** Si costruisce una volta; DEV, TEST e PROD usano la stessa immagine con tag diverso solo nel momento della promozione. Il tag è `X.Y.Z-AAAAMMGG` (es. `1.4.0-20261215`), più `-<sha7>` del commit per risalire al sorgente. **Mai `latest`** negli ambienti TEST e PROD.
- **Promozione = cambio di tag**, non ricostruzione: `docker tag`/`push` dello stesso digest e `NVXAPP_TAG` nel file di ambiente dell'ambiente. Ciò che è stato provato in TEST è esattamente ciò che va in PROD.
- **Isolamento**: reti, volumi, file di ambiente e segreti propri per ambiente. Un errore in DEV non tocca TEST o PROD.
- **Un solo punto di ingresso**: solo Caddy pubblica porte (le porte pubblicate da Docker scavalcano `ufw`, DOCKER §9.1). Le app si agganciano alla rete `edge` solo con l'interfaccia verso Caddy.

### 2.1 Cosa cambia nei file esistenti (da fare in Infrastructure_Dev, non ora)

| File | Cambio |
|---|---|
| `docker-compose.prod.yml` | Si toglie Caddy dal progetto applicativo e si crea un compose del proxy separato (`docker-compose.proxy.yml`), con rete `edge` esterna condivisa. |
| `docker-compose.yml` | `name: nvxapp` resta come predefinito, ma ogni ambiente lo sovrascrive con `-p nvx-dev` (`COMPOSE_PROJECT_NAME`); il flag della riga di comando ha la precedenza sul nome nel file. |
| Override per ambiente | `docker-compose.env-dev.yml`, `-test.yml`, `-prod.yml`: limiti di memoria diversi, rete `edge`, alias DNS dell'app (`nvx-dev-app`…), `restart`, flag `NVXAPP_*` per ambiente. |
| File di ambiente | `DockerDev.env`, `DockerTest.env`, `DockerProd.env` (stesso schema di `DockerVps.env`), uno per ambiente, sul VPS come `/opt/nvxapp/<amb>/.env` con `chmod 600`. |
| `Caddyfile` | Un blocco per sottodominio (§5). |
| Postgres | Stessa immagine con versione **fissata** (oggi `postgres:15`: fissare il minor, es. `15.x`, e poi non cambiarlo senza una prova di upgrade). |

## 3. Ambienti e configurazione

| Voce | DEV | TEST | PROD |
|---|---|---|---|
| Sottodominio (esempio) | `dev.<dominio>` | `test.<dominio>` | `app.<dominio>` |
| Accesso | protetto (§5) | protetto (§5) | pubblico |
| Origine dell'immagine | ultima build di `AllFunction_Dev` | build del ramo `AllFunction` | tag `vX.Y.Z`, stessa immagine già provata in TEST |
| `ASPNETCORE_ENVIRONMENT` | `Production` (come nell'immagine) | `Production` | `Production` |
| Email | nessun invio reale (§11) | nessun invio reale | Brevo reale |
| PayPal | `sandbox` | `sandbox` | `live` solo dopo chiusura di SIC-17/SIC-30 |
| AI (provider) | chiave a budget basso | chiave a budget basso | chiave di produzione |
| `Swagger__Enabled` | consentito | consentito | `false` |
| Dati | dati di prova | dati di prova, copia anonimizzata di PROD solo se serve | dati reali |
| `DbParameter__MultiTenant` | come PROD | come PROD | si decide al primo avvio e non cambia (DOCKER punto 9) |

Regole sui segreti:

- **Ogni ambiente ha chiave JWT, password Postgres e RabbitMQ proprie** (generate con `openssl rand -hex 32`), diverse da quelle storiche di sviluppo (SIC-18). Una chiave JWT di DEV non deve valere in PROD.
- I file `.env` stanno solo sul VPS (e nel gestore di password), mai in git. Per l'accesso di Claude ai soli file DEV vedi §9.
- **Utenti iniziali**: oggi ogni database nuovo nasce con utenti noti nel codice (SIC-03). Su DEV/TEST è tollerabile solo perché protetti (§5); su PROD è un bloccante (§12).

### 3.1 RabbitMQ: unico con vhost oppure uno per ambiente

Oggi RabbitMQ serve solo la chat AI. Nel codice **non esiste** una chiave per il virtual host (`RabbitQm:Connection` ha host, porta, utente, password): usare i vhost richiede una piccola modifica al client (`RabbitMqConnection`) e un utente per vhost.

| | Un broker con vhost per ambiente | Un broker per ambiente |
|---|---|---|
| RAM | circa 400-600 MB una volta sola | circa 400-600 MB per broker (con limite a 512 MB) |
| Codice | serve la chiave `VirtualHost` (Infrastructure) | nessuna modifica |
| Isolamento | logico: un errore di configurazione o un picco in DEV può toccare le code di PROD; amministrazione condivisa | totale, anche di rete e credenziali |
| Accesso di Claude (§9) | dovrebbe conoscere le credenziali del broker comune: rischio | vede solo il broker DEV |
| Aggiornamenti | un riavvio tocca tutti gli ambienti | indipendenti |
| Console di gestione | una sola | si può togliere (SIC-32: `3-management` non serve) |

**Raccomandazione**: un broker per ambiente, con immagine fissata e senza console di gestione, perché evita una modifica al codice e rende totale la separazione di DEV da PROD (requisito del §9). Se la RAM diventa un vincolo, si passa ai vhost: costo di una modifica piccola e di una decisione sulla sicurezza. **Decisione aperta D7.**

## 4. Immagine, versioni e registry

- **Registry privato**: GitHub Container Registry (`ghcr.io`), pacchetto privato nello stesso repository. Alternativa: Docker Hub privato (un solo repository privato gratis, poi a pagamento).
- **Tag**: `X.Y.Z-AAAAMMGG-<sha7>`. La versione `X.Y.Z` ha origine dal tag git `vX.Y.Z`; per le build di DEV e TEST si usa l'ultima versione + data + sha.
- **Immagini base fissate**: oggi `sdk:11.0`, `aspnet:11.0`, `node:22-bookworm-slim`, `caddy:2`, `rabbitmq:3-management`: tag minori o digest, per avere build ripetibili (SIC-32).
- **Scansione**: aggiungere la scansione delle vulnerabilità dell'immagine (es. Trivy) alla pipeline: non blocca all'inizio, segnala.
- **Retention**: tenere nel registry almeno gli ultimi 10 tag di PROD, gli altri si potano.
- **Piattaforma**: `linux/amd64`, come il VPS.

## 5. HTTPS e protezione di DEV e TEST

- **Dominio** con record A per `dev.`, `test.`, `app.` verso l'IP del VPS **prima** dell'avvio di Caddy (altrimenti il certificato non viene emesso, DOCKER §9.3). In alternativa un record jolly `*.dominio` verso lo stesso IP.
- **Let's Encrypt automatico** da Caddy: un certificato per sottodominio, rinnovo automatico, volume `caddy_data` da conservare (ha limiti settimanali di emissione). Per un certificato jolly servirebbe la sfida DNS con un plugin del provider: **non necessario** con tre sottodomini espliciti.
- **Protezione di DEV e TEST**: due livelli possibili, si possono combinare.
  1. **Basic auth in Caddy** davanti all'app (`basicauth` con hash bcrypt, utente e password condivisi dal team). Semplice, funziona da qualunque rete. Attenzione: l'app usa l'intestazione `Authorization` per il token JWT; una basic auth sullo stesso header **entra in conflitto**. Per questo la protezione davanti all'app va fatta con un cookie/ sessione del proxy o con un livello che non usi `Authorization`, oppure con la lista IP. Da provare prima (punto PUB18).
  2. **Lista IP** (`remote_ip` in Caddy; `ufw` non basta perché la porta è la stessa): accesso consentito solo da IP fissi dell'ufficio o da una VPN. Più solido, ma scomodo con IP dinamici.
  3. **Alternativa più forte**: VPN (WireGuard/Tailscale) per DEV e TEST, che non espongono nulla a Internet. Costo di gestione maggiore.
- **Raccomandazione**: lista IP o VPN per DEV e TEST (più solide della basic auth, che confligge con `Authorization`); PROD pubblico. **Decisione aperta D4.**
- **Intestazioni di sicurezza e HSTS** in Caddy per tutti (SIC-21, SICUREZZA §3 punto 8), e le regole di blocco dei percorsi non necessari dall'esterno (SICUREZZA §3 punto 3). `Strict-Transport-Security` solo su PROD, dopo che l'HTTPS è stabile.
- **Limitazione di frequenza** su login, recupero password e registrazione (SIC-06): in attesa del limitatore nativo, in Caddy con il plugin di rate limit (richiede un Caddy costruito con il modulo: da verificare).

## 6. Pubblicazione da Visual Studio

### 6.1 Profili nuovi accanto a DockerLocale

Tre profili `DockerDev.pubxml`, `DockerTest.pubxml`, `DockerProd.pubxml` in `nvxapp.server/Properties/PublishProfiles/`, sullo schema di `DockerLocale.pubxml` (publish su cartella, `AngularBuilt=true`, target dopo `Publish`). Passi del target:

1. Controlli: Docker risponde, file `Docker<Amb>.env` locale con host SSH, utente e tag.
2. **Build** dell'immagine locale (`docker build`, tag `X.Y.Z-data-sha`), `linux/amd64`.
3. **Push** su GHCR (login con token a soli permessi di pacchetto, nel credential store di Docker, non nel profilo).
4. **SSH sul VPS** e, nella cartella dell'ambiente, `docker compose pull` + `up -d`; poi controllo dell'esito (healthcheck e `docker compose ps`).
5. Messaggio finale con tag pubblicato e URL.

Regole:

- **DEV**: nessuna domanda.
- **TEST**: conferma sul tag.
- **PROD**: **conferma esplicita** (finestra con tag, ambiente e riepilogo del dump); ammesso solo se lo stesso tag è già in TEST (promozione, non nuova build) e se il ramo corrente è quello previsto. Il dump prima del rilascio PROD parte dal target (§9.1).
- Chiave SSH dedicata alla pubblicazione, con comando ristretto lato server (`command=` in `authorized_keys`) per eseguire solo lo script di rilascio dell'ambiente.

### 6.2 Alternativa: `docker context` via SSH

`docker context create` con endpoint `ssh://utente@host` permette di lanciare `docker compose --context vps-dev up -d` dal PC, con il demone del VPS. Valutazione:

| | Registry + SSH con script | `docker context` ssh |
|---|---|---|
| Semplicità | un passo in più (script sul VPS) | molto semplice: gli stessi comandi del PC |
| Dove si costruisce | sul PC, poi push | sul PC si può costruire e **pushare** comunque; con `--context` `build` costruirebbe sul VPS (RAM, §13) |
| Sicurezza | chiave SSH con comando ristretto: superficie minima | chi ha il contesto ha **il controllo completo del demone Docker** del VPS (equivale a root) |
| Rollback e log | script con tag e dump | comandi diretti |
| Controllo PROD | conferma nel profilo | difficile separare i privilegi DEV/PROD sullo stesso demone |

**Raccomandazione**: registry + SSH con script a comando ristretto per i profili; `docker context` solo come strumento di diagnostica manuale dell'utente. Alla fine la pipeline GitHub (§7) copre i casi automatici.

## 7. Pubblicazione da GitHub con compilazione sul VPS

### 7.1 Mappa dei rami e degli ambienti

| Evento | Ambiente | Approvazione |
|---|---|---|
| push su `AllFunction_Dev` | DEV | nessuna |
| push su `AllFunction` | TEST | nessuna (o manuale, a scelta) |
| tag `vX.Y.Z` (su un commit già in TEST) | PROD | **manuale** con GitHub *environments* (revisori obbligatori, solo il proprietario) |

Rispetta il flusso di CLAUDE.md (i merge vanno da Infrastructure verso i rami, mai al contrario); il lavoro di GitHub è solo **pubblicare** da `AllFunction_Dev` e `AllFunction`, che sono i punti d'arrivo del flusso. Le modifiche ai rami `Infrastructure*` e ai moduli restano per le catene di merge.

### 7.2 Self-hosted runner sul VPS oppure build su GitHub

| | Self-hosted runner sul VPS | Build su GitHub (runner ospitati) + `pull` sul VPS |
|---|---|---|
| Come | il runner riceve i sorgenti, costruisce l'immagine e aggiorna l'ambiente | GitHub costruisce e fa push su GHCR; il VPS riceve un comando (SSH o runner minimo) e fa `pull`/`up` |
| RAM/CPU | l'`ng build` + `dotnet publish` richiedono parecchia memoria (DOCKER §9.2: build sul VPS "lento"): picchi di alcuni GB insieme ai tre ambienti | zero carico sul VPS |
| Minuti Actions | nessun costo di minuti | consumo di minuti (repo privato: quota gratuita limitata) |
| Sicurezza | il runner esegue codice del repository **sulla macchina che ospita PROD**: se un ramo compromesso lancia un workflow, ha il VPS | i segreti di PROD non stanno nel runner; i runner di GitHub sono effimeri |
| Segreti | il runner deve poter leggere o scrivere nelle cartelle degli ambienti | il VPS riceve solo un tag |
| Velocità | cache Docker locale: build incrementali rapide | cache da configurare (cache di buildx) |
| Un solo filo | build e deploy nello stesso posto | immagine unica e promossa (più pulito per la promozione §2) |

**Raccomandazione**: *build su GitHub + push su GHCR + deploy sul VPS* per TEST e PROD (promozione dello stesso digest, nessun codice del repository eseguito sul VPS di PROD). **Self-hosted runner** sul VPS solo se si rinuncia ai minuti di GitHub e solo con le cautele: runner dedicato a DEV, utente non privilegiato, non nello stesso demone Docker di PROD (idealmente un secondo VPS piccolo per runner e Claude, §13), repository non pubblico, nessun workflow su `pull_request` da fork. **Decisione aperta D3.**

Se si adotta il runner sul VPS, le regole da fissare: etichette separate (`nvx-dev`, `nvx-test`, `nvx-prod`) con runner distinti e permessi distinti; il runner di PROD si attiva solo da job con ambiente approvato.

### 7.3 Prerequisiti Git (da decidere e fare prima)

- **CLAUDE.md oggi vieta il push su origin** ("non effettuare mai commit verso origin"). La pubblicazione da GitHub e il Claude remoto richiedono che i rami `AllFunction_Dev`, `AllFunction` e i tag arrivino su GitHub. **Serve una decisione dell'utente e una modifica di CLAUDE.md** (e della memoria "no-commit") che circoscriva l'eccezione: push solo di quei rami e dei tag di versione, da parte dell'utente o della pipeline, mai di altri.
- **Token GitHub in chiaro nell'URL del remote locale** (SIC-19, SICUREZZA §3 punto 7): va **revocato e rigenerato**; il remote si rimette senza credenziali e si usa Git Credential Manager o una chiave SSH (deploy key). Il nuovo token ha permessi minimi (un solo repository). Il valore non va scritto in nessun documento.
- Storia di git con segreti storici (SIC-18, decisione SIC-D4): se il repository diventa visibile a terzi o si usano runner non fidati, va valutata la riscrittura; altrimenti solo rotazione dei valori.
- **Protezione dei rami su GitHub**: `AllFunction` e il ramo di PROD protetti (nessun push diretto, conferma del proprietario), `AllFunction_Dev` consentito solo ai merge previsti.

## 8. Claude sul VPS che lavora in DEV

### 8.1 Cosa dice la documentazione ufficiale (verificato il 02/12/2026)

| Funzione | Esito | Fonte |
|---|---|---|
| **Claude Code GitHub Action** (`anthropics/claude-code-action@v1`): risponde a `@claude` in commenti di issue/PR, può implementare modifiche, fare push di commit e aprire PR; modalità *interactive* (trigger `@claude`) e *automation* (con `prompt`); legge `CLAUDE.md` del repository | **Esiste.** | https://code.claude.com/docs/en/github-actions |
| Autenticazione: `ANTHROPIC_API_KEY` (chiave API della Console) oppure `CLAUDE_CODE_OAUTH_TOKEN` (abbonamento Pro/Max/Team/Enterprise, generato con `claude setup-token`); anche federazione OIDC senza segreti a lunga durata | **Esiste.** | stessa pagina |
| Chi può attivarlo: solo utenti con permesso di **scrittura** sul repository; i bot sono respinti salvo `allowed_bots` | **Esiste.** | stessa pagina |
| Limiti di costo: `--max-turns`, timeout di workflow, concorrenza | **Esiste.** | stessa pagina |
| Installazione con `/install-github-app`, con GitHub App ufficiale che chiede **permessi estesi** (Actions, Administration in lettura, Workflows, ecc.); alternativa: GitHub App personalizzata con soli Contents, Issues, Pull requests | **Esiste.** | stessa pagina |
| **Esecuzione su self-hosted runner** | **Non confermata** nella pagina ufficiale letta: la pagina dice che l'azione gira su runner ospitati da GitHub e consuma i loro minuti. L'azione è un'azione di workflow standard, quindi tecnicamente `runs-on: [self-hosted, …]` è plausibile, ma **da verificare** nel README/FAQ del repository `anthropics/claude-code-action` prima di progettare su questa ipotesi. | pagina sopra |
| **Modalità non interattiva** `claude -p "…"` con `--allowedTools`, `--permission-mode`, `--output-format json` (con costo `total_cost_usd`), `--max-budget-usd`, `--bare` consigliata per script/CI; il processo termina con codice di uscita; senza `--bare` carica hook, MCP e CLAUDE.md del progetto | **Esiste.** | https://code.claude.com/docs/en/headless |
| **Remote Control**: `claude remote-control` (server) o `claude --remote-control`; si raggiunge da claude.ai/code e dall'app iOS/Android; la sessione gira **sul VPS**, con il suo filesystem; opzioni `--spawn`, `--capacity`, `--permission-mode`, `--settings` | **Esiste.** **Richiede l'abbonamento** (Pro/Max/Team/Enterprise): **le chiavi API non sono supportate** e non funziona con `ANTHROPIC_BASE_URL` diverso da `api.anthropic.com`. Su Team/Enterprise un amministratore deve abilitarlo. Richiede login interattivo con `/login` una volta. | https://code.claude.com/docs/en/remote-control |

Conseguenza: **modalità A** (Action) si può fare con chiave API o con abbonamento; **modalità B** (Remote Control) **solo con abbonamento**. Se si sceglie "solo account API" la modalità B non è possibile (decisione D5).

### 8.2 Modalità A (consigliata): Claude Code nelle GitHub Actions

Flusso:

1. L'utente apre un'issue o commenta `@claude <richiesta>` (solo chi ha permesso di scrittura può attivarlo).
2. Il workflow parte (runner di GitHub o runner dedicato a DEV, §7.2), fa checkout e lancia l'azione con `--max-turns` e timeout.
3. Claude lavora su un **ramo dedicato** secondo CLAUDE.md (nome tipo `X_Dev_<etichetta>`, in un clone/worktree isolato), compila e fa i test (`dotnet build`, `dotnet test`, `ng build`), e fa push **solo del ramo di lavoro**.
4. Il risultato arriva come **PR** verso il ramo del modulo di competenza; il merge su `AllFunction_Dev` è fatto da una persona oppure da un secondo workflow se il controllo di qualità passa (decisione D6).
5. Il push su `AllFunction_Dev` fa partire il deploy **DEV** automatico (§7.1).

Note:
- La catena dei merge di CLAUDE.md (Infrastructure → moduli → AllFunction) **non va affidata** all'istanza remota senza regola esplicita: richiede conferma a ogni passo, e i rami di moduli e Infrastructure restano mergiati dal proprietario. Opzione prudente: il Claude remoto lavora e propone la PR sul ramo giusto; l'utente conferma la catena. **Decisione D6.**
- Il workflow deve usare l'`allowedTools` più ristretto possibile (niente accesso a segreti di TEST/PROD, niente `docker` sul demone di PROD).
- Per far partire CI sui commit di Claude non va usato `GITHUB_TOKEN` (la documentazione avverte che non fa scattare altri workflow).

### 8.3 Modalità B: sessione persistente con Remote Control

Una sessione `claude remote-control` sul VPS, in un utente dedicato, con `--spawn worktree` (ogni sessione in un worktree git) e `--permission-mode` prudente, raggiungibile da claude.ai/code o dall'app. Pro: interattiva, vede i log reali di DEV. Contro: serve abbonamento e login interattivo; processo da mantenere in vita (servizio systemd o tmux); le richieste passano per l'account personale; la sicurezza dipende dall'account (chi lo controlla comanda il VPS). Adatta come **strumento dell'utente**, non come automazione.

### 8.4 Regole di sicurezza comuni (modalità A e B)

| Regola | Come |
|---|---|
| Utente e contenitore dedicati | utente di sistema `claude` senza `sudo` e senza gruppo `docker` (il gruppo docker equivale a root); in alternativa Claude gira in un container senza socket Docker montato. |
| Accesso **solo a DEV** | Claude può leggere solo `/opt/nvxapp/dev/`, il suo `.env` e il demone dell'ambiente DEV. Nessun accesso a cartelle, volumi, reti, file `.env`, chiavi SSH e segreti di TEST e PROD. Idealmente **un secondo VPS** o una VM separata per runner e Claude (§13), così non c'è un confine solo di permessi su file. |
| Permessi GitHub minimi | GitHub App personalizzata (Contents, Issues, Pull requests) invece di quella ufficiale; token con scrittura solo sui **rami di lavoro** e su `AllFunction_Dev`; `AllFunction` e il ramo/tag di PROD **protetti** (nessun push diretto); niente permessi di amministrazione. |
| Segreti | in GitHub Secrets (ambiente `dev`) o nel VPS, mai nel repository; chiave API dedicata a Claude/DEV, distinta da quella dell'app. |
| Limite di spesa | limite mensile sull'account/chiave nella Console Anthropic; nel workflow `--max-turns`, `--max-budget-usd` (se usato con `-p`), timeout e concorrenza; allarme sul consumo. |
| Registro delle azioni | log dei workflow, commit con autore riconoscibile, `--output-format json`/`stream-json` salvato per ogni esecuzione, log di Docker; il registro non viene cancellato dall'utente `claude`. |
| Superficie di input | l'azione si attiva solo da autori con scrittura; in un repository privato niente workflow da fork; prompt injection: le issue sono dati, non istruzioni (le regole di CLAUDE.md valgono). |
| CLAUDE.md | va adattato al lavoro remoto (rami, assenza di merge automatici fuori da AllFunction_Dev, divieto di toccare TEST/PROD). |

## 9. Database, migration, backup, rollback

### 9.1 Migration e dump prima del rilascio

- Le migration partono **all'avvio** (`DatabaseInitializer`, DOCKER punto 10). Con tre ambienti restano accettabili finché c'è **un'istanza sola per ambiente**.
- **Dump automatico prima di ogni rilascio PROD** (non facoltativo): lo script di rilascio fa `pg_dump -Fc` (comando in DOCKER §10.4), conserva il file con data e tag, controlla che sia non vuoto e di dimensione plausibile, e **si ferma** se fallisce. In più il tar del volume `nvxapp_files` (documenti: DOCKER §9.4).
- **Snapshot Contabo** prima di rilasci con migration "grosse" (ne sono inclusi pochi: §13).

### 9.2 Rollback

1. Tag precedente in `NVXAPP_TAG` + `docker compose up -d` (DOCKER §10.3).
2. Se il rilascio ha cambiato lo schema: **ripristino del dump** di prima del rilascio (con l'app ferma). I dati inseriti dopo il rilascio vanno persi: il rollback con migration irreversibili ha un costo, da dichiarare prima di rilasciare.
3. Le migration scritte da ora in poi devono essere **compatibili con la versione precedente dell'app** (aggiunte, mai rimozioni nello stesso rilascio): rende il rollback del solo codice sicuro. Regola da inserire nelle convenzioni di migration.
4. Prova di rollback in TEST **prima** del primo PROD.

### 9.3 Backup

- **Notturno di PROD fuori dal VPS**: `pg_dump` + tar dei file di PROD, cifrati (es. con `age`/`gpg`) e copiati su storage esterno, ad esempio **Contabo Object Storage** (compatibile S3, regione UE: circa **€9,96 per TB al mese**, da riverificare) con `rclone`/`aws s3`. Rotazione: 14 giorni giornalieri + 8 settimanali + 6 mensili. Chiave di cifratura **fuori** dal VPS.
- DEV e TEST: nessun backup obbligatorio (dati di prova); dump facoltativo prima di migration rischiose.
- **Prova di ripristino** su un database di prova almeno una volta prima di PROD e poi ogni trimestre.
- **Controllo**: il job notifica il fallimento (§11); un backup non provato non conta.

## 10. Sicurezza del VPS

Estende DOCKER §9.3:

| Misura | Dettaglio |
|---|---|
| Firewall | `ufw` con solo 22, 80 e 443; nessuna porta pubblicata da Docker oltre a 80/443 di Caddy. Per DEV/TEST con lista IP: regole in Caddy. |
| SSH | solo a chiave, login root e password disattivati, porta 22 (o cambiata), utente non root. Chiavi separate per: amministratore, rilascio da Visual Studio (comando ristretto), pipeline GitHub. |
| `fail2ban` | su SSH e, se serve, sui log di Caddy. |
| Aggiornamenti | `unattended-upgrades` per la sicurezza; riavvio programmato controllato; aggiornamento delle immagini base con finestra di manutenzione. |
| Snapshot | snapshot Contabo prima di cambi importanti (Docker, kernel, rilasci con migration grosse). |
| Docker | `no-new-privileges`, `cap_drop`, `pids_limit`, immagini fissate (SIC-32); utente `claude` mai nel gruppo `docker`. |
| Cifratura | disco e backup cifrati prima di caricare dati reali (SIC-24, SICUREZZA §3 punto 10). |
| Segreti | `.env` con `chmod 600`, proprietà dell'utente di deploy; copia nel gestore di password. |
| Separazione | idealmente secondo VPS per runner/Claude (§13). |

## 11. Email, log, monitoraggio

- **Email**: DEV e TEST **senza invii reali**: `NVXAPP_Email__Host` vuoto (la registrazione risponde "non disponibile", SICUREZZA §3 punto 2) oppure **Mailpit** in un container per ambiente (porta SMTP interna, interfaccia web dietro Caddy protetto). Solo PROD su Brevo. Controllo: `Email__Host` non valorizzato nei file di DEV/TEST. Nota: con host vuoto i link di conferma/reset password non sono testabili; con Mailpit sì.
- **Log**: log Docker limitati (5 × 10 MB, già nel compose); log su file in `/app/Logs` (volume); rotazione; **dati personali nei log** (SIC-23): politica di conservazione prima di PROD.
- **Monitoraggio minimo**:
  - healthcheck HTTP dell'app (oggi manca: SIC-32) e controllo esterno gratuito (Uptime Kuma sul VPS o servizio esterno) con avviso email/messaggio;
  - spazio disco (soglia 80%), memoria, riavvii dei container;
  - **scadenza dei certificati** (controllo esterno: il rinnovo è automatico ma va visto se fallisce);
  - esito dei backup e dei dump (§9);
  - `docker system prune` programmato per immagini vecchie (cautela: non toccare i tag di PROD).
- Strumenti più pesanti (Prometheus/Grafana) non servono ora.

## 12. Prerequisiti e criticità da chiudere prima di PROD

Rimando a SICUREZZA per il dettaglio; qui l'elenco dei bloccanti per la pubblicazione.

| Criticità | Riferimento | Stato |
|---|---|---|
| Utenti iniziali con password predefinita su ogni database nuovo | SIC-03 (decisione SIC-D9) | aperto: in PROD un solo SuperUser con password da variabile d'ambiente |
| Creazione utenti con ruolo arbitrario / registrazione pubblica | SIC-01, SIC-15 | aperto: registrazione spenta (`Email__Host` vuoto) finché non chiuso |
| Lettura/modifica per id di altri tenant | SIC-02 | aperto, G |
| **Policy globale di autorizzazione mancante**: nessun controller ha `Roles=`/`Policy=`, endpoint senza `[Authorize]` (chat AI, job dimostrativi, `WeatherForecast`, hub SignalR) | SIC-07, SIC-14, SIC-33 | aperto: fallback policy con `[AllowAnonymous]` esplicito; nel frattempo blocchi per percorso in Caddy |
| Nessun limite ai tentativi di accesso | SIC-06 | aperto |
| "Disabilitato" non blocca l'accesso | SIC-05 | aperto |
| Presenze senza controlli di ruolo e proprietà | SIC-04 | aperto |
| Segreti storici in git, token nel remote | SIC-18, SIC-19 | aperto: ruotare e revocare |
| Intestazioni di sicurezza, HSTS | SIC-21 | aperto (Caddy) |
| Pagamenti in debug, conferma PayPal senza controllo importo | SIC-17, SIC-30 | aperto |
| Postgres come superutente | SIC-28 | aperto, rischio medio |
| Container non induriti, `ForwardedHeaders` da chiunque | SIC-32 | aperto (limitare ai proxy della rete interna) |
| Dati personali verso LLM esterni, cifratura a riposo | SIC-25, SIC-24 | decisioni SIC-D5, D6 |

**Regola proposta**: **DEV e TEST** possono partire con SIC-03 e SIC-06 mitigati solo dalla protezione di accesso (§5), con dati di sola prova; **PROD** non parte finché non sono chiusi almeno SIC-01, 02, 03, 04, 05, 06, 07, 14, 18, 19, 21 (blocchi B0-B4 di SICUREZZA §7). L'app non è ancora rilasciata (memoria): i rilievi si chiudono prima del rilascio.

## 13. Dimensionamento e costi

### 13.1 Memoria indicativa (da misurare con `docker stats` a regime)

| Componente | DEV | TEST | PROD |
|---|---|---|---|
| App .NET (limite) | 768 MB | 768 MB | 1,5 GB |
| Postgres (limite) | 512 MB | 512 MB | 2 GB (`shared_buffers` 512 MB) |
| RabbitMQ (limite) | 384 MB | 384 MB | 512 MB |
| Mailpit | 64 MB | 64 MB | n/a |
| Subtotale | circa 1,7 GB | circa 1,7 GB | circa 4 GB |

Più: Caddy 128-256 MB, sistema operativo e Docker circa 1 GB, runner GitHub circa 0,5-1 GB a riposo, Claude Code circa 1 GB per sessione. **Totale a regime: circa 10-11 GB** (senza build). Con **build sul VPS** (Angular + .NET, DOCKER §9.2) servono altri 3-4 GB di picco: circa 14 GB. Disco: immagini (~285 MB l'una, più cache di build, più PostgreSQL e volumi, più snapshot): 100 GB bastano per iniziare, 200 GB per stare comodi.

### 13.2 Taglie e prezzi Contabo (sito ufficiale, letto il 02/12/2026; **da riverificare**)

Fonte: https://contabo.com/en/vps/ (prezzi mensili effettivi con contratto di 24 mesi, IVA inclusa; la denominazione è ora "Cloud VPS 4/6/8/…" mentre DOCKER cita "Core 4").

| Taglia | vCPU | RAM | Disco | Prezzo mensile (24 mesi) | Snapshot | Adatta a |
|---|---|---|---|---|---|---|
| Cloud VPS 4 | 4 | 8 GB | 100 GB SSD | €5,50 | 1 | **non basta** per 3 ambienti + runner + Claude (§13.1) |
| Cloud VPS 6 | 6 | 12 GB | 200 GB SSD / 100 GB NVMe | €7,50 | 2 | minimo, **senza build e senza Claude sul VPS** |
| Cloud VPS 8 | 8 | 24 GB | 300 GB SSD / 150 GB NVMe | €14,00 | 3 | **consigliata** con build o runner/Claude sullo stesso VPS |
| Cloud VPS 12 | 12 | 48 GB | 400 GB SSD / 200 GB NVMe | €25,00 | 3 | margine ampio, o più sessioni Claude |

Non risultano sul sito: prezzo a 12 mesi e prezzo del backup automatico (indicato come componente aggiuntivo, nel documento DOCKER €1,65/mese da riverificare). Object Storage in Europa: circa €9,96/TB al mese (500 GB circa €4,98), da riverificare su https://contabo.com/en/object-storage. Prezzi a contratto mensile e costo di attivazione possono essere diversi.

**Raccomandazione costi**: due opzioni.

- **Un solo VPS "Cloud VPS 8"** (circa €14/mese) con tutto: costo minimo, ma runner e Claude condividono la macchina con PROD (rischio di sicurezza, §10).
- **Due VPS**: PROD + TEST su un "Cloud VPS 6" (circa €7,50), DEV + runner + Claude su un "Cloud VPS 6/8" (€7,50-14) → circa €15-22/mese, con il confine di sicurezza reale tra Claude e PROD. **Preferibile** se si adotta il Claude remoto o il runner (D2, D3).
- A questi si aggiungono: Object Storage per i backup, backup automatico Contabo (facoltativo), dominio, GHCR (gratis per pacchetti privati con quote del piano), consumi API Anthropic o abbonamento (§8).

## 14. Fasi di realizzazione

| Fase | Contenuto | Dove |
|---|---|---|
| 0. Decisioni e prerequisiti | decisioni del §15, push su GitHub e CLAUDE.md, revoca del token, chiusura dei bloccanti DEV/TEST | utente, documento |
| 1. Preparazione VPS | taglia, Ubuntu, hardening (§10), Docker, dominio e DNS | VPS |
| 2. File per i tre ambienti | compose di proxy e di ambiente, `Caddyfile`, file di ambiente, rete `edge`, Mailpit | Infrastructure_Dev |
| 3. Primo DEV | DEV a mano con `docker save`/registry, HTTPS, protezione accesso | VPS |
| 4. Registry e profili Visual Studio | GHCR, `DockerDev/Test/Prod.pubxml`, script di rilascio con dump | Visual Studio, Infrastructure_Dev, VPS |
| 5. TEST e promozione | TEST, prova di promozione per tag, prova di rollback | VPS |
| 6. Pipeline GitHub | workflow DEV/TEST/PROD con environments e approvazione | GitHub |
| 7. Backup e monitoraggio | dump, copia esterna, prova di ripristino, controlli | VPS |
| 8. Claude remoto | modalità A (workflow) ed eventuale B, sul secondo VPS/isolato | GitHub, VPS |
| 9. PROD | solo dopo chiusura dei bloccanti del §12 | VPS |

Ordine a catena: i file di Infrastructure si modificano **solo su Infrastructure_Dev**, poi catena dei merge su conferma (CLAUDE.md); l'ultimo passo è AllFunction.

## 15. Decisioni aperte per l'utente

| # | Decisione | Opzioni e raccomandazione |
|---|---|---|
| D1 | **Dominio** e sottodomini | nome del dominio, registrar, record A (`dev.`, `test.`, `app.`); un jolly facoltativo. |
| D2 | **Taglia VPS** e quanti | un Cloud VPS 8, oppure due VPS da 6 (consigliato se Claude/runner) (§13). |
| D3 | **Dove si costruisce**: runner sul VPS o build su GitHub | raccomandato build su GitHub + pull sul VPS; runner solo su macchina separata da PROD (§7.2). |
| D4 | **Protezione di DEV e TEST** | lista IP o VPN (basic auth confligge con l'header `Authorization`); PROD pubblico (§5). |
| D5 | **Account Anthropic**: chiave API o abbonamento | A (Action): entrambi; B (Remote Control): **solo abbonamento**. Limite di spesa in ogni caso (§8). |
| D6 | **Chi esegue la catena dei merge** con il Claude remoto | proposta: Claude produce la PR sul ramo giusto, la catena e i merge verso AllFunction restano all'utente su conferma. |
| D7 | **RabbitMQ**: unico con vhost o uno per ambiente | raccomandato uno per ambiente (nessuna modifica al codice) (§3.1). |
| D8 | **Push su GitHub e modifica di CLAUDE.md** | quali rami e tag possono andare su origin, chi li spinge; aggiornare CLAUDE.md e memoria (§7.3). |
| D9 | **Revoca del token** nel remote e metodo nuovo (Credential Manager, deploy key) | da fare comunque (SIC-19). |
| D10 | **Email di DEV/TEST**: host vuoto o Mailpit | raccomandato Mailpit (link testabili). |
| D11 | **Backup**: provider dello storage esterno e retention | Contabo Object Storage o altro; cifratura con chiave fuori dal VPS. |
| D12 | **Rilascio PROD**: per tag `vX.Y.Z` con approvazione manuale | raccomandato. Chi approva. |

## 16. Stato e checklist

**Stato al 02/12/2026: 0 su 46.** Competenze: `Infra` = Infrastructure_Dev, `VPS`, `GitHub`, `VS` = Visual Studio, `Doc` = documento.

| Area | Punti | Svolti |
|---|---|---|
| Decisioni e prerequisiti | PUB1-PUB8 | 0 |
| Architettura e file di ambiente | PUB9-PUB16 | 0 |
| HTTPS e protezione accesso | PUB17-PUB20 | 0 |
| Pubblicazione da Visual Studio | PUB21-PUB25 | 0 |
| Pubblicazione da GitHub | PUB26-PUB31 | 0 |
| Claude remoto | PUB32-PUB37 | 0 |
| Database, backup, rollback | PUB38-PUB41 | 0 |
| VPS, email, monitoraggio | PUB42-PUB46 | 0 |

### CHECKLIST

Decisioni e prerequisiti
- [ ] **PUB1** (Doc) Decidere D1-D12 del §15 e riportarle in questo documento.
- [ ] **PUB2** (Doc/utente) Decidere il push su origin e modificare CLAUDE.md e memoria (D8, §7.3).
- [ ] **PUB3** (GitHub/utente) Revocare il token nel remote git locale, rimettere l'URL senza credenziali, usare Credential Manager o deploy key (D9, SIC-19).
- [ ] **PUB4** (Infra) Ruotare chiave JWT, password DB e RabbitMQ storici in ogni ambiente (SIC-18).
- [ ] **PUB5** (Infra) Chiudere SIC-03 (utenti iniziali) almeno per PROD.
- [ ] **PUB6** (Infra) Policy globale di autorizzazione e `[AllowAnonymous]` espliciti (SIC-07, SIC-14, SIC-33).
- [ ] **PUB7** (Infra) Chiudere SIC-01, SIC-02, SIC-05, SIC-06 prima di PROD (blocchi B0-B4 di SICUREZZA).
- [ ] **PUB8** (Doc) Allineare nei documenti la versione di .NET (10 nel testo, 11 nel `Dockerfile`).

Architettura e file di ambiente
- [ ] **PUB9** (Infra) Compose del proxy separato con rete `edge` e `Caddyfile` a più sottodomini.
- [ ] **PUB10** (Infra) Override per ambiente (`dev`, `test`, `prod`) con limiti di memoria, alias DNS e `-p`/`COMPOSE_PROJECT_NAME`.
- [ ] **PUB11** (Infra) File di ambiente `DockerDev.env`, `DockerTest.env`, `DockerProd.env` e aggiornamento di `.env.example`.
- [ ] **PUB12** (Infra) Fissare le versioni delle immagini (Postgres, RabbitMQ senza console, Caddy, base .NET/Node) (SIC-32).
- [ ] **PUB13** (Infra) Healthcheck dell'app e hardening dei container (`no-new-privileges`, `cap_drop`, `pids_limit`).
- [ ] **PUB14** (Infra) Se D7 = vhost: chiave `VirtualHost` in `RabbitMqConnection`; altrimenti un broker per ambiente.
- [ ] **PUB15** (Infra) Schema dei tag `X.Y.Z-data-sha` e script di promozione per digest.
- [ ] **PUB16** (Infra) `ReverseProxy:KnownNetworks` con la rete interna del compose (SIC-32).

HTTPS e protezione accesso
- [ ] **PUB17** (VPS) Record DNS e certificati Let's Encrypt per i tre sottodomini.
- [ ] **PUB18** (Infra) Protezione di DEV e TEST (lista IP o VPN) e **prova** dell'interferenza di una basic auth con l'header `Authorization`.
- [ ] **PUB19** (Infra) Intestazioni di sicurezza e HSTS (solo PROD) e blocco dei percorsi non necessari (SIC-21; SICUREZZA §3).
- [ ] **PUB20** (Infra) Limitazione di frequenza su login/registrazione/recupero in Caddy (modulo da verificare) (SIC-06).

Pubblicazione da Visual Studio
- [ ] **PUB21** (VS) Profili `DockerDev.pubxml`, `DockerTest.pubxml`, `DockerProd.pubxml` accanto a `DockerLocale`.
- [ ] **PUB22** (VS) Build e push su GHCR con token a soli permessi di pacchetto (D3).
- [ ] **PUB23** (VPS) Script di rilascio per ambiente con chiave SSH a comando ristretto e controllo dell'esito.
- [ ] **PUB24** (VS) Conferma esplicita per PROD, ammessa solo per un tag già in TEST.
- [ ] **PUB25** (Doc) Valutare `docker context` via SSH come solo strumento diagnostico e documentarlo.

Pubblicazione da GitHub
- [ ] **PUB26** (GitHub) Registry GHCR privato e retention dei tag.
- [ ] **PUB27** (GitHub) Workflow di build per `AllFunction_Dev` (DEV) e `AllFunction` (TEST).
- [ ] **PUB28** (GitHub) Workflow di promozione per tag `vX.Y.Z` (PROD) con *environment* e approvazione manuale.
- [ ] **PUB29** (GitHub) Protezione dei rami `AllFunction` e di PROD, regole di accesso a `AllFunction_Dev`.
- [ ] **PUB30** (GitHub/VPS) Se D3 = runner sul VPS: runner dedicato DEV, utente non privilegiato, nessun workflow da fork.
- [ ] **PUB31** (GitHub) Scansione vulnerabilità dell'immagine (Trivy) nella pipeline.

Claude remoto
- [ ] **PUB32** (Doc) Verificare nel repository `anthropics/claude-code-action` se l'azione gira su runner self-hosted (non confermato dalla pagina ufficiale).
- [ ] **PUB33** (GitHub) Workflow `@claude` (modalità A) con `--max-turns`, timeout, `allowedTools` ristretto, GitHub App con soli Contents/Issues/Pull requests.
- [ ] **PUB34** (VPS) Utente e container dedicati a Claude, senza `sudo` né gruppo `docker`, con accesso solo a DEV (meglio secondo VPS).
- [ ] **PUB35** (GitHub) Secrets dell'ambiente `dev`, chiave API dedicata e limite di spesa sull'account Anthropic.
- [ ] **PUB36** (Doc/Infra) Adattare CLAUDE.md al lavoro remoto (rami di lavoro, merge consentiti, divieto TEST/PROD).
- [ ] **PUB37** (VPS) Se D5 = abbonamento: servizio `claude remote-control` con `--spawn worktree` e registro delle azioni (modalità B).

Database, backup, rollback
- [ ] **PUB38** (VPS) Script di dump automatico prima di ogni rilascio PROD (dump + tar di `nvxapp_files`) con arresto se fallisce.
- [ ] **PUB39** (VPS) Backup notturno di PROD cifrato su storage esterno e rotazione (D11).
- [ ] **PUB40** (VPS) Prova di ripristino del dump e prova di rollback in TEST.
- [ ] **PUB41** (Infra) Regola di migration compatibili con la versione precedente (rollback del solo codice).

VPS, email, monitoraggio
- [ ] **PUB42** (VPS) Hardening: `ufw` 22/80/443, SSH a chiave, `fail2ban`, aggiornamenti automatici, snapshot, disco cifrato.
- [ ] **PUB43** (VPS) Ordine e preparazione del VPS (taglia D2, Docker da repository ufficiale).
- [ ] **PUB44** (Infra/VPS) Mailpit per DEV e TEST (o `Email__Host` vuoto), Brevo solo PROD.
- [ ] **PUB45** (VPS) Monitoraggio: healthcheck esterno, disco, memoria, scadenza certificati, esito dei backup.
- [ ] **PUB46** (VPS) Misurare la RAM a regime con `docker stats` e rivedere taglia e limiti (§13.1).

## Fonti verificate (02/12/2026)

- Claude Code GitHub Actions: https://code.claude.com/docs/en/github-actions
- Esecuzione non interattiva (`claude -p`): https://code.claude.com/docs/en/headless
- Remote Control: https://code.claude.com/docs/en/remote-control
- Contabo Cloud VPS: https://contabo.com/en/vps/
- Contabo Object Storage: https://contabo.com/en/object-storage
- Prezzi e funzioni vanno **riverificati** prima di ordinare o progettare.
