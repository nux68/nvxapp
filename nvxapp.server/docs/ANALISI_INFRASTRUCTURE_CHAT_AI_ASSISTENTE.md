# Analisi: assistente vocale con personaggio animato

> Analisi del 30/11/2026, branch `Infrastructure_Dev` (worktree `wt_assistente`, ramo `Infrastructure_Dev_assistente`). Nessun lavoro iniziato: solo analisi.
>
> **Obiettivo**: conversazione naturale a voce con un personaggio animato (stile app per imparare le lingue), sopra la chat AI e i comandi vocali già esistenti. Il personaggio è **originale**: niente personaggi o mascotte di terzi.

**Stato al 30/11/2026: 1 punto su 57 (AS1: autorizzazione della chat chiusa nel worktree, non ancora mergiata). Resta da provare nell'app avviata. Idea approvata dall'utente, scelte da confermare nella sezione 9.**

Legenda: ✅ svolto · ⏳ da fare · 🔍 da valutare. Lo stato si aggiorna nella checklist (sezione 11); la tabella della sezione 10 riassume per area.

Questo documento **estende** `ANALISI_INFRASTRUCTURE_CHAT_AI.md` (motore di dialogo, comandi, voce V1–V4 del browser). Quel documento ha ancora aperta la prova della voce in Chrome/Edge (sezione 10): qui la voce passa da "funzione del browser" a "servizio configurabile del server", con un personaggio che parla.

## 1. Stato attuale

### 1.1 Cosa c'è già

| Componente | File | Note |
|---|---|---|
| Servizio di dialogo | `nvxapp.server.service/ClientServer-Service/infrastructure/ChatAI/ChatAIService.cs` | Una chiamata, una risposta intera (`ChatAIOutModel`): **nessuno streaming** |
| Modelli, catalogo intent, prompt | `.../infrastructure/ChatAI/Models/ChatAIModel.cs` | Contiene `SpeechText` (testo breve da pronunciare, distinto da quello mostrato) e `AutoConfirm` |
| Client LLM e provider | `.../infrastructure/ChatAI/LlmClient.cs`, scelta provider dentro `ChatAIService.cs` | Provider `AI_local` (Ollama), `AI_openrouter`, `AI_groq`, `AI_deepseek`; oggi `AI:UseLLM` = `AI_deepseek` |
| Sessioni e utente corrente | `.../ChatAI/ChatSessionStore.cs`, `ChatUserContext.cs` | Sessioni in memoria legate all'utente |
| Registro comandi, pagine, entità apribili | `CommandRegistry.cs`, `RouteRegistry.cs`, `IOpenableEntity.cs` | I moduli aggiungono i propri comandi |
| Endpoint | `nvxapp.server/Controllers/Infrastructure/ChatAIController.cs` (`SendMessage`) | Un solo metodo, richiesta/risposta |
| Impostazioni | `nvxapp.server/appsettings.json`, sezione `AI` | `UseLLM`, `MaxHistoryTurns` = 6, `TimeoutSeconds`, `<provider>:model/ResponseFormat/StrictSchema`; chiavi in variabili d'ambiente `NVXAPP_AI__<provider>__ApiKey` |
| Riconoscimento vocale (client) | `nvxapp.client/src/nvx/Utility/infrastructure/speech.service.ts` | Web Speech API, ascolto continuo e "tieni premuto per parlare" (`startPushToTalk`) |
| Sintesi vocale (client) | `nvxapp.client/src/nvx/Utility/infrastructure/speech-output.service.ts` | `speechSynthesis` del browser, a frasi, scarto dell'eco (`isEcho`) |
| Finestra chat e FAB | `nvxapp.client/src/nvx/shared/components/infrastructure/fab-menu/` (`fab-menu.component.*`), `nvxapp.client/src/nvx/Utility/infrastructure/fab-menu.service.ts` | Chat, chip contestuali, voce |
| Licenze | `ILicenseGuard` (vedi `ANALISI_INFRASTRUCTURE_LICENZE.md` §8.1) | Livelli Free/Standard/Pro, metodi vero/falso |

### 1.2 Limiti rispetto all'obiettivo

| # | Limite | Effetto |
|---|---|---|
| A1 | Voci del browser: qualità diversa per sistema operativo, nessun evento di "visema" | Niente labbra sincronizzate, voce poco naturale |
| A2 | Web Speech (riconoscimento): solo Chrome/Edge; in Chrome l'audio va ai server Google | Firefox escluso; punto privacy da dichiarare |
| A3 | Risposta intera, non a pezzi | Il personaggio resta fermo per secondi prima di parlare |
| A4 | Le risposte del motore sono pensate per lo scritto (riepiloghi, elenchi) | Troppo lunghe per essere dette |
| A5 | Nessun personaggio né stati dell'interfaccia | Solo testo e un pulsante microfono |
| A6 | Nessuna impostazione per azienda/utente per la voce | Non disattivabile se non dal singolo browser |

## 2. Obiettivo ed esperienza utente

### 2.1 Il personaggio

Personaggio originale, disegnato per nvxapp (mascotte neutra, adatta a un contesto aziendale, senza somiglianze con personaggi esistenti: da verificare prima della pubblicazione). Vive in un pannello ancorato al FAB, riducibile a icona.

Stati (macchina a stati unica, pilotata dal client):

| Stato | Quando | Animazione |
|---|---|---|
| Fermo | Nessuna interazione | Respiro, ammiccamento ogni tanto |
| Ascolta | Microfono aperto | Occhi attenti, anello di livello audio |
| Pensa | Richiesta inviata, risposta non ancora arrivata | Sguardo in alto, indicatore |
| Parla | Audio in riproduzione | Labbra sincronizzate ai visemi, gesti leggeri |
| Contento | Comando eseguito, ringraziamento | Sorriso, piccolo salto |
| Confuso | "Non ho capito", errore, rifiuto per ruolo | Inclina la testa, sopracciglia |

### 2.2 Comportamenti

- **Sottotitoli** sempre disponibili (testo mostrato e testo pronunciato a video, parola evidenziata se il servizio vocale dà i confini di parola). Sono anche il sostituto per chi non sente.
- **Interruzione (barge-in)**: se l'utente parla mentre l'assistente parla, l'audio si ferma subito (obiettivo: entro circa 300 ms), il personaggio passa a "ascolta" e la risposta in coda si scarta. Serve il rilevamento di voce con cancellazione d'eco del browser (`echoCancellation`), più lo scarto dell'eco già presente (`isEcho`).
- **Modalità di ascolto**: "premi per parlare" (default, più sicura e meno costosa) e "ascolto continuo" (mani libere, da attivare). Opzionale in seguito: parola di attivazione (non nel MVP).
- **Risposte brevi per il parlato**: il motore produce già `SpeechText`; si aggiunge un limite di lunghezza (indicativo: 1–2 frasi, 25–40 parole), niente elenchi, numeri e date in forma dicibile; il dettaglio resta nel testo mostrato. Risposte di lettura molto lunghe: l'assistente riassume e rimanda alla pagina.
- **Conferme**: le scritture si confermano sempre a voce o a tocco (regola V2/Q5 già in vigore): il personaggio non esegue mai da solo.
- **Accessibilità**: tutte le funzioni raggiungibili da tastiera (tasto per parlare, Esc per interrompere); sottotitoli e area `aria-live` per le risposte; rispetto di `prefers-reduced-motion` (animazione ridotta a pochi stati fissi); contrasto e dimensioni; nessuna informazione solo a voce.
- **Disattivabile**: dall'utente (voce spenta, personaggio spento, solo chat testuale) e dall'azienda (sezione 5). Con tutto spento resta la chat di oggi, invariata.
- **Lingue**: italiano e inglese (lingua dell'interfaccia), voce e riconoscimento nella stessa lingua; cambio lingua a metà conversazione rimandato (fase 5).

## 3. Scelte tecniche

### 3.1 Avatar

| Opzione | Pro | Contro | Peso sul client | Costo | GDPR |
|---|---|---|---|---|---|
| **Rive 2D** (runtime web, file `.riv` con state machine) | Leggero, personaggio originale disegnato una volta, stati e visemi come input numerici della state machine, gira anche su PC modesti, nessun servizio esterno | Serve un illustratore/animatore (una tantum); lip-sync a 8–12 forme di bocca, non fotorealistico | Libreria dell'ordine di 150–200 KB (WASM) + file `.riv` di decine di KB | Nessuna licenza di runtime per l'uso base (da verificare); costo di creazione dell'asset | Nessun dato esce |
| 3D con three.js e visemi (modello glTF con blend shape) | Resa più ricca, rotazioni, espressioni fini | Modello e rig da produrre, ottimizzare e testare; consumo GPU, problemi su PC aziendali datati | Alto (three.js centinaia di KB, modello 1–5 MB) | Costo di produzione del modello alto | Nessun dato esce |
| Avatar video realistici in streaming (HeyGen, D-ID, Tavus e simili) | Resa quasi umana, lip-sync già fatto | Costo per minuto, latenza (1–3 s), dipendenza da fornitore, personaggio non "nostro", flusso video WebRTC; testo e voce passano dal fornitore | Medio (video) | Ordine di grandezza: da decine a centinaia di euro al mese più costo a minuto; da verificare | Dati e voce a terzi (spesso extra UE): DPA, localizzazione, più oneroso da dichiarare |

**Raccomandazione: Rive 2D.** Costo e peso minimi, controllo totale dell'immagine, nessun dato verso terzi. Il 3D resta un'evoluzione possibile (stessa interfaccia di input: stato + visema); gli avatar video non sono coerenti con un'app gestionale (costo a minuto, privacy). Per il MVP si può partire da un personaggio SVG con animazione CSS, sostituibile poi con Rive senza cambiare il resto.

### 3.2 Parlato → testo (STT)

| Opzione | Pro | Contro |
|---|---|---|
| **Web Speech API** (già in uso) | Gratuita, nessun server, già implementata | Solo Chrome/Edge (Safari parziale); **Firefox no**; in Chrome l'audio va ai server Google senza contratto con noi; qualità e comportamento non controllabili (si ferma da solo, punteggiatura assente) |
| **Azure Speech (STT)** | Italiano/inglese buoni, streaming con risultati parziali, regione UE (es. West Europe), contratto e DPA, SDK JavaScript, stesso fornitore del TTS (una sola chiave/token) | A pagamento, SDK nel client (caricato solo se attivo), serve rete |
| Whisper (OpenAI/altri) o servizi simili | Ottima qualità, molte lingue | Per natura a blocchi (registra e invia): latenza maggiore e niente risultati parziali; con barge-in serve comunque un rilevatore di voce lato client; costo per minuto |

**Raccomandazione**: provider astratto con due implementazioni: **Azure Speech** (default quando l'azienda ha il servizio abilitato) e **Web Speech** come ripiego gratuito dove disponibile (con avviso privacy). Whisper come terza implementazione eventuale, non nel MVP.

### 3.3 Testo → parlato (TTS)

| Opzione | Pro | Contro |
|---|---|---|
| **Azure Speech (voci neurali)** | Evento `VisemeReceived` (ID viseme con tempo): lip-sync preciso senza analisi dell'audio; confini di parola per i sottotitoli; molte voci it-IT e en-GB/en-US (es. `it-IT-ElsaNeural`, `it-IT-DiegoNeural`, `en-US-JennyNeural`: nomi e disponibilità da verificare nel catalogo); regione UE | A pagamento a caratteri; dipendenza da fornitore |
| `speechSynthesis` del browser (già in uso) | Gratuito | Nessun visema (si può solo animare la bocca "a ritmo" con l'ampiezza), voci diverse per dispositivo |
| Altri cloud (Google Cloud TTS, Amazon Polly, ElevenLabs) | Voci buone; Polly ha speech marks con visemi; ElevenLabs voci molto naturali | Visemi assenti o diversi per fornitore; ElevenLabs costo alto e dati extra UE |

**Raccomandazione**: **Azure Speech** per il lip-sync (visemi nativi). Ripiego senza visemi: bocca animata dall'ampiezza dell'audio (`AnalyserNode`). L'interfaccia astratta restituisce audio + eventi `{tempo, visema}` + confini di parola: ogni implementazione riempie quello che sa fare.

### 3.4 Provider astratti, token dal server

Come l'LLM è scelto da `AI:UseLLM`, anche la voce si sceglie da configurazione:

- `AI:Voice:SttProvider` e `AI:Voice:TtsProvider` (`azure`, `browser`, `none`), più `AI:Voice:<provider>:Region`, voce per lingua, ecc.
- Interfacce in Infrastructure (`ISpeechTokenProvider`, e se si sceglie la sintesi lato server `ITextToSpeechProvider`): il client chiede al server **un token a breve scadenza** (Azure: token di autorizzazione valido circa 10 minuti, rinnovato dal client) per parlare **direttamente** con Azure; **la chiave non è mai nel client**, resta in variabile d'ambiente (`NVXAPP_AI__Voice__azure__ApiKey`, stesso schema delle chiavi LLM, nessun file `.key`).
- Il token si emette solo a utente autenticato, con licenza e abilitazioni valide (sezione 5), con limite di richieste per utente al minuto.
- Alternativa: TTS lato server (il client riceve audio e visemi dal server): più controllo e conteggio dei consumi, più banda e carico sul server. Va deciso (D4); raccomandazione: **client diretto con token** per STT (audio in streaming senza passare dal server) e TTS lato server solo se serve misurare/limitare i caratteri in modo rigoroso.
- **Requisiti di rete e sicurezza del client**: con la connessione diretta ad Azure la **CSP** dell'app (`connect-src`, `media-src`, eventuale `worker-src` per l'audio) va aperta ai soli domini della regione scelta (endpoint vocali e dei token); la connessione richiede **HTTPS** (anche per il microfono, che non funziona su HTTP) e WebSocket in uscita consentiti da proxy e firewall aziendali (rischio per i clienti con rete chiusa: ripiego sul browser o solo testo). Prima dell'adozione si controlla la **licenza dell'SDK** vocale (uso commerciale, ridistribuzione nel bundle, attribuzioni) e lo si carica a richiesta, non nel bundle principale.
- **Limite di emissione dei token**: oltre che per utente, anche **per azienda** (richieste al minuto e al giorno), e rifiuto dell'emissione se l'azienda ha esaurito la quota o ha disabilitato la funzione.
- **Contatori e connessione diretta**: con il parlato→testo diretto dal client il **server non vede l'audio**, quindi non può misurare i minuti: il limite mensile sarebbe aggirabile (il client potrebbe chiedere token a oltranza o contare male). Le strade sono due (D4): (a) **conteggio stimato dal server**: ogni token vale una finestra massima di tempo (es. 10 minuti) e i minuti si stimano dalle emissioni di token e dalle sessioni dichiarate dal client, con tolleranza; (b) **audio che passa dal server**: il server misura con esattezza e può interrompere, ma regge più banda e latenza. Il TTS lato server è invece misurabile ai caratteri. Raccomandazione: (a) per il MVP, dichiarando che il limite è stimato; (b) solo se le quote diventano un vincolo commerciale.

## 4. Architettura

### 4.1 Flusso

```
microfono -> [STT: Azure / Web Speech, risultati parziali] -> testo finale
   -> ChatAI SendMessage (motore esistente: intent, slot, conferma)
   -> risposta (testo mostrato + SpeechText, anche a pezzi)
   -> [TTS: Azure, audio + visemi + confini di parola]
   -> riproduzione audio + animazione del personaggio (stato "parla", visemi) + sottotitoli
```

Macchina a stati del client: `fermo -> ascolta -> pensa -> parla -> (contento | confuso) -> fermo`; il barge-in porta da `parla` a `ascolta`.

### 4.2 Streaming della risposta

Oggi la risposta arriva intera dopo la chiamata al LLM. Per ridurre l'attesa percepita:

1. **Fase base (MVP)**: risposta intera, il personaggio mostra "pensa" e una frase di cortesia ("un attimo…") se supera 2 s; si pronuncia `SpeechText` appena arriva.
2. **Streaming a frasi**: il server emette `SpeechText` a frasi (SignalR, già presente nell'app per i job, oppure risposta HTTP in streaming); il TTS inizia dalla prima frase mentre le altre arrivano. Richiede lo streaming dal provider LLM, oggi non usato (il motore chiede JSON strutturato completo): vale per i testi liberi (risposte e domande), non per il piano JSON dei comandi. Da valutare con DeepSeek in modalità JSON.
3. Frasi di cortesia pre-registrate o generate localmente per coprire la latenza dei comandi lunghi.

### 4.3 Confine Infrastructure / moduli

- **In Infrastructure (tutto il comune)**: interfacce e implementazioni dei provider vocali, emissione token, impostazioni, controllo di licenza/abilitazione, endpoint (`VoiceController`), componente personaggio, servizio client di macchina a stati, testi it/en, limite di lunghezza e adattamento al parlato dei testi.
- **Nessun riferimento ai moduli in Infrastructure**: l'assistente non conosce Presenze, CRM, ecc. I comandi dei moduli restano dove sono (`ChatAiHandler/<modulo>/`, rami dei moduli) e producono già `SpeechText`; l'assistente li usa tramite il motore, senza cambiare nulla nei moduli. Il personaggio non ha logica per applicativo.
- **Facoltativo, dopo il MVP, nei rami dei moduli**: testi parlati più naturali per i propri comandi.

### 4.4 Adattamento del testo al parlato

Funzione unica in Infrastructure: da testo mostrato a testo detto (rimuove markdown, link, tabelle; scrive date, ore, importi e sigle in forma pronunciabile nella lingua; tronca; propone "te lo mostro a schermo" se troppo lungo). Il prompt del motore riceve l'istruzione di scrivere `SpeechText` breve e colloquiale quando la richiesta arriva dalla voce (campo "origine voce" nella richiesta).

Impatto sui merge: i comandi vengono dai moduli, quindi i file seguenti **non cambiano** per l'assistente (nessuna dipendenza dei moduli da nuovo codice, nessuna dipendenza di Infrastructure dai moduli). Elenco ricavato in sola lettura da `AllFunction_Dev` (`git grep ChatAiHandler` e `SpeechText`), cartelle in `nvxapp.server.service/ClientServer-Service/ChatAiHandler/`:

| Cartella | Ramo | Uso di ChatAiHandler / SpeechText | Impatto dell'assistente |
|---|---|---|---|
| `infrastructure/` (Help, Navigate, OpenEntity, ChangeLanguage, ChangeTheme, Servizi*) | Infrastructure | Comandi comuni | Nessuna modifica obbligatoria; eventuale revisione dei testi parlati |
| `GestionePresenze/` | AttendanceTracking | Comandi presenze, `ChatPresenzeHelper`, `DipendenteLookupHelper` | Nessuno nel MVP; testi parlati migliorabili dopo |
| `Crm/` | CRM | Query, scritture, entità apribili, `CrmRouteProvider` | Nessuno nel MVP |
| `DocumentManagement/` | DocumentManagement | `DocHandlers`, `ChatDocHelper`, route provider | Nessuno nel MVP |
| `HumanResources/` | HumanResources | Query, scritture, entità apribili, route provider | Nessuno nel MVP |
| `Compliance/` | Compliance | Query, scritture, `CmpOpenHandler`, route provider | Nessuno nel MVP |
| `Assets/` | Assets | Query, scritture, entità apribili, route provider | Nessuno nel MVP |

Fuori da `ChatAiHandler`, `SpeechText` compare solo nel motore (`infrastructure/ChatAI/ChatAIService.cs` e `Models/ChatAIModel.cs`, ramo Infrastructure): ogni modifica a quel contratto (nuovo campo "origine voce", eventuale testo a frasi) va fatta **in modo compatibile**, con valori predefiniti, così che i moduli non vadano modificati; poi merge Infrastructure → moduli → AllFunction come da regole di progetto.

### 4.5 Rapporti con altre funzioni di Infrastructure

| Funzione | Impatto | Note |
|---|---|---|
| Personalizzazioni (`ANALISI_INFRASTRUCTURE_PERSONALIZZAZIONI.md` §8: comandi di un cliente `P<Codice>_<Nome>` e filtro `Filter4Customizations`) | Da rispettare | L'assistente passa dal motore: i comandi personalizzati valgono anche a voce. Le preferenze della voce sono una voce di impostazioni utente propria, con le stesse convenzioni di nomi e visibilità del menu Personalizzazioni. Da verificare i punti in cui altri componenti costruiscono elenchi propri (`McpToolService`, `VoiceCommandsUserManualProvider`) |
| Widget | Nessuno | Il personaggio è un pannello del FAB, non un widget; da riverificare se si volesse un widget "assistente" nella home |
| MCP | Nessuno | L'MCP usa lo stesso catalogo comandi ma non la voce; nessun nuovo tool |
| Statistiche d'uso | Solo tramite job | Contatori e report d'uso (minuti, caratteri per azienda) si esportano solo con un job pianificato su dati aggregati, mai con query in linea; niente audio né testi |

## 5. Licenze, abilitazioni, dati, impostazioni

### 5.1 Licenza: ambito e livelli

- `ILicenseGuard` ragiona per `ApplicationType`: `Common=0` più i moduli (`ANALISI_INFRASTRUCTURE_LICENZE.md`). L'assistente è una funzione **comune**, quindi il suo ambito naturale sarebbe `Common`. Ma `Common` è un ambito di dati condivisi, **non attivabile** e **senza abbonamento né livelli propri**: `LevelAsync(idCompany, Common)` oggi non ha significato. Va deciso (D6) come legare l'assistente alla licenza:
  - (a) usare il **livello più alto** tra gli applicativi attivi dell'azienda (es. "almeno Standard in un qualunque applicativo");
  - (b) introdurre un **ambito dedicato** (es. "Assistente") con listino proprio (lavoro di licenze, più oneroso);
  - (c) per il MVP, **nessun legame**: solo abilitazione per azienda e limiti di sistema; legame alla licenza in una fase successiva.
  Raccomandazione: (c) per il MVP e (a) in seguito.
- **Comportamento neutro**: finché il sistema licenze non è attivo (o con abbonamenti non migrati) i metodi rispondono come `Pro` (`ANALISI_INFRASTRUCTURE_LICENZE.md` §8.1.1): l'assistente non deve essere bloccato da controlli di licenza prima del tempo, e il controllo si scrive con `HasAtLeastAsync`, non con confronti sul livello esatto.
- **Limite di minuti al mese**: in §8.1.2 della licenza esistono solo limiti per utenti, clienti e spazio. I **minuti di conversazione al mese per azienda richiedono un nuovo metodo sui limiti e nuovi dati di listino** (campo sul piano, valore "bloccato" sull'abbonamento, valori predefiniti in `AppSetting`): è lavoro del sistema licenze, con punto di checklist separato. Superato il limite si torna alla chat testuale con un avviso, mai blocco della chat. Come si misura il consumo: sezione 3.4.

### 5.2 Abilitazioni e preferenze

- **Per azienda**: il CompanyPowerAdmin abilita/disabilita la funzione (voce, personaggio) e può fissare lingue e voce di default; blocco totale possibile per le aziende che non accettano l'invio di audio al cloud.
- **Per utente**: preferenze personali (personaggio sì/no, voce sì/no, modalità di ascolto, volume, velocità, sottotitoli, animazioni ridotte), salvate lato server (non solo nel browser) e valide su più dispositivi. La scelta attuale delle risposte vocali, oggi nel browser, passa alla preferenza sul server.

### 5.3 Dati e accesso

| Dato | Schema | Entità proposta | Note |
|---|---|---|---|
| Preferenze utente (voce, personaggio, ascolto, volume, velocità, sottotitoli, consenso all'informativa con data e versione) | Public, per utente | `UserVoicePreference` (`BaseEntity`, `IdUser`) | Una riga per utente; il consenso serve come prova |
| Abilitazione e default per azienda (funzione attiva, personaggio attivo, lingua e voce di default, cloud consentito) | Public | `CompanyVoiceSetting` (`IdCompany`) | Come `CompanyStorage` (`nvxapp.server.data/Entities/Public/`): una riga per azienda, vuoto = predefiniti |
| Contatori mensili (minuti di parlato stimati o misurati, caratteri di sintesi; per azienda e mese, per utente se serve il limite per utente) | Public | `CompanyVoiceUsage` (`IdCompany`, anno, mese, contatori) | Solo aggregati: nessun audio, nessun testo; aggiornamento atomico come `UsedBytes` |

- Scelta **Public**: sono dati di Infrastructure legati a utente e azienda, non a un applicativo (non vanno nei tenant `tenant_<azienda>_<app>`, che sono dei moduli, né in `Common`, che contiene i dati condivisi dell'azienda). Da riconfermare alla progettazione.
- **Accesso solo con i repository** (mai `DbContext` nei servizi; sottoquery in variabili locali), **AutoMapper** per i modelli (standard del progetto), **migration** ed elenco dei file di entità, repository, servizi, controller e client secondo `GENERAZIONE_TABELLE_GUIDA_COMPLETA.md` (la guida è scritta per i rami dei moduli: per Infrastructure si adattano cartelle e ramo e, per il contesto Public, si prende a modello `CompanyStorage`). Le migration si fanno su Infrastructure_Dev e si propagano con i merge; da verificare su PostgreSQL 14 (versione del database di sviluppo).
- **Cancellazione**: alla cancellazione fisica di azienda e utente (`ANALISI_INFRASTRUCTURE_CANCELLAZIONE.md`) le tre tabelle vanno incluse nel deleter, altrimenti restano dati orfani.

### 5.4 Impostazioni, testi, ruoli

- **Impostazioni di sistema** (`appsettings.json`, sezione `AI:Voice`): provider, regione, voci, durata token, limiti per utente e per azienda. **Testi** it/en nelle risorse comuni (nomi funzioni, informativa breve, messaggi del personaggio): sempre in entrambe le lingue.
- **Ruoli multipli**: a livello Company un utente può essere User + Admin: abilitazioni, limiti e comandi ammessi si calcolano sull'**insieme** dei ruoli, **mai su `roles[0]`**. Il motore già filtra i comandi per `Usable4Role`; l'assistente non aggiunge nuove deduzioni di ruolo. Prova dedicata con un utente User + Admin (checklist). A voce conta anche la risposta "non disponibile per il tuo ruolo" (miglioria dal documento precedente, sezione 10).

## 6. Privacy, GDPR, sicurezza

### 6.1 Prerequisito: autorizzazione dell'endpoint della chat (CHIUSO il 30/11/2026, AS1)

**Correzione fatta nel worktree `wt_chatauth` (ramo `Infrastructure_Dev_chatauth`), non ancora mergiata e non provata nell'app avviata:**

- `[Authorize]` sulla classe `ChatAIController` (schema JWT predefinito, come `TicketController`); utente e azienda sono quelli del token (`ServiceBase.CurrentUserId`/`CurrentCompany`), il client non li passa. L'attributo era commentato dal 19/04/2025 (commit "Spostati files", spostamento dei file): nessun motivo funzionale, il client manda sempre il token con l'interceptor e la chat si usa solo dopo il login.
- Hub `/chathub`: `[Authorize]` su `SignalRHub` e `RequireAuthorization()` sulla mappatura (il client si collega solo con token, `access_token` in query string gestito da `InstallAuthentication`). Il resto del rilievo sull'hub (broadcast, metodo di prova) resta in `ANALISI_INFRASTRUCTURE_SICUREZZA.md` (SIC-14).
- Nessun progetto di test server esiste: la prova 401 automatica non c'è, resta una prova a mano (chiamata senza token = 401) e, per il `VoiceController` (AS5), il test va scritto con quello.
- Restano aperti, in SIC-07: rifiuto esplicito di `CurrentUserId` vuoto, tetto di caratteri, limiti per utente e azienda, pulizia sessioni.

**Rilievo originario verificato il 30/11/2026 (prima della correzione):**

- In `nvxapp.server/Controllers/Infrastructure/ChatAIController.cs` l'attributo `[Authorize]` su `SendMessage` è **commentato** (`//[Authorize]`).
- Non risulta un'autorizzazione globale: in `nvxapp.server/Program.cs` ci sono `UseAuthentication()` e `UseAuthorization()`, ma nessuna `FallbackPolicy` né `AuthorizeFilter` sui controller (ricerca nel progetto server senza esito); la classe base `NvxControllerBase` non ha `[Authorize]`. Altri controller (es. `TicketController`) mettono `[Authorize]` metodo per metodo e ci sono endpoint con `[AllowAnonymous]`: la protezione dipende dal singolo metodo.
- Conseguenza: oggi l'endpoint della chat risulta **non protetto da un controllo dichiarato** (da riprovare nell'app avviata: il servizio potrebbe comunque rifiutare richieste senza utente) e consuma chiamate al LLM a pagamento.
- **Decisione di analisi**: la chiusura di questo punto è il **primo lavoro** della checklist (AS1), prerequisito dell'emissione dei token vocali e dei controlli di sicurezza. **Il token vocale non deve dipendere da un endpoint forse aperto**: il nuovo `VoiceController` nasce con `[Authorize]` esplicito e un test automatico che verifica il 401 senza autenticazione, qualunque cosa si faccia sulla chat. La verifica va estesa agli altri metodi senza `[Authorize]` e coordinata con il piano sicurezza (`ANALISI_INFRASTRUCTURE_SICUREZZA.md`).

### 6.2 Privacy e GDPR

- **Dati trattati**: audio del microfono (verso il fornitore STT), testo trascritto, testo della risposta (verso il fornitore TTS), metadati d'uso (minuti, caratteri, azienda, data). La voce può essere dato personale e il contenuto può contenere dati di dipendenti.
- **Nessuna registrazione salvata**: né audio né trascrizioni complete; si conservano solo i contatori d'uso (azienda, mese, minuti, caratteri) per limiti e fatturazione. Registrazione/cronologia **solo su scelta esplicita** dell'azienda o dell'utente, con finalità e durata dichiarate (D7). I log delle frasi non capite (già esistenti) non devono contenere audio e vanno trattati con la stessa cautela.
- **Fornitori**: contratto/DPA, regione UE, esclusione dell'uso dei dati per addestrare modelli (verificare le opzioni del fornitore), elenco dei sub-responsabili nell'informativa. Web Speech di Chrome: avviso esplicito che l'audio va a Google; non offrirlo se l'azienda ha vietato il cloud.
- **Informativa e consenso**: avviso al primo uso ("il tuo audio viene inviato al fornitore per trasformarlo in testo; non viene salvato") con accettazione per utente (memorizzata, §5.3); il registro dei trattamenti del cliente va aggiornato (adempimento dell'azienda cliente: fornire un testo pronto). Permesso del microfono richiesto solo all'attivazione, con spiegazione.
- **Luoghi aperti**: la voce in ufficio aperto espone i dati letti ad alta voce; opzione "dati sensibili solo a schermo" (D8).

### 6.3 Sicurezza

Nessuna chiave nel client; token a breve scadenza e legato all'utente; limiti di richieste e di minuti per utente e per azienda (anti abuso e controllo costi); HTTPS obbligatorio; **endpoint con `[Authorize]` esplicito** (vedi 6.1: oggi la chat non lo ha); nessun comando che scrive parte senza conferma (anche contro frasi di altre persone presenti o audio in sottofondo); verifica che l'eco dell'assistente non sia letta come comando; sessione della chat legata all'utente (già fatto, Q8); CSP aperta solo ai domini necessari (3.4). In linea con `ANALISI_INFRASTRUCTURE_SICUREZZA.md`.

## 7. Costi indicativi e rischi

Ordini di grandezza, **da verificare sui listini aggiornati** dei fornitori prima di decidere (i prezzi cambiano e variano per regione e valuta).

| Voce | Ordine di grandezza | Note |
|---|---|---|
| Azure Speech STT in tempo reale | circa 1 USD per ora di audio elaborato | Si paga l'audio inviato: con "premi per parlare" meno che con ascolto continuo |
| Azure Speech TTS neurale | circa 15–16 USD ogni milione di caratteri | Una risposta breve di ~150 caratteri: frazioni di centesimo |
| Whisper via API | circa 0,006 USD al minuto | Alternativa STT |
| LLM (DeepSeek) | già in uso; le risposte brevi costano poco | Il costo per turno non cambia con la voce |
| Avatar video (HeyGen, D-ID, Tavus) | da decine a centinaia di euro al mese più costo a minuto | Non raccomandato |
| Rive | nessun costo di runtime per l'uso base | Costo una tantum del disegno e dell'animazione |

Esempio di stima (da rifare con i dati reali): un utente che parla 10 minuti al giorno per 20 giorni usa circa 3,3 ore di STT e alcune decine di migliaia di caratteri di TTS al mese, cioè pochi dollari al mese. Il costo cresce con gli utenti attivi: da qui i limiti per azienda e il legame alla licenza.

| Rischio | Mitigazione |
|---|---|
| Riconoscimento errato di nomi propri e numeri | Scritture sempre confermate; ricerca tollerante dei nomi (già L4); riepilogo detto e scritto |
| Latenza (STT + LLM + TTS) percepita lunga | Streaming a frasi, stato "pensa" animato, frasi di cortesia, risultati parziali |
| Barge-in ed eco (l'assistente sente se stesso) | Cancellazione d'eco del browser, scarto `isEcho`, cuffie consigliate, prove su più dispositivi |
| Costi fuori controllo | Limiti per utente/azienda, token a scadenza, ascolto continuo disattivo di default |
| Privacy (audio al cloud) | Sezione 6, regione UE, DPA, blocco per azienda |
| Browser non supportati (Firefox, Safari) | Azure Speech via SDK funziona ovunque; ripiego solo testo |
| Dipendenza da un fornitore | Interfacce astratte, seconda implementazione (browser/altro) |
| Personaggio troppo infantile o fastidioso in un contesto di lavoro | Stile sobrio, riducibile a icona, facilmente disattivabile; prova con utenti |
| Somiglianza involontaria con personaggi esistenti | Disegno originale, verifica prima della pubblicazione |
| Prestazioni su PC datati | Rive 2D leggero, caricamento a richiesta di personaggio e SDK |

## 8. Fasi di realizzazione

Tutto il lavoro comune sta in **Infrastructure_Dev**; i moduli non richiedono modifiche per il MVP.

| Fase | Contenuto | Risultato |
|---|---|---|
| **1 — MVP: voce + personaggio semplice** | Provider astratti e impostazioni; endpoint token Azure; STT e TTS Azure con ripiego browser; personaggio SVG/Rive con 4 stati (fermo, ascolta, pensa, parla) senza visemi (bocca a ritmo); sottotitoli; "premi per parlare"; abilitazioni azienda/utente; testi it/en; informativa; limiti d'uso | Conversazione a voce funzionante e misurabile |
| **2 — Lip-sync** | Visemi Azure, mappatura sul personaggio, confini di parola nei sottotitoli, stati contento/confuso | Il personaggio "parla" davvero |
| **3 — Interazione naturale** | Barge-in, ascolto continuo, risposte adattate al parlato, frasi di cortesia, gestione errori di rete | Dialogo fluido |
| **4 — Streaming** | Risposta a frasi, TTS che parte dalla prima frase | Latenza ridotta |
| **5 — Rifinitura** | Cambio lingua a metà conversazione, accessibilità completa, prove su browser/dispositivi, contatori e report d'uso | Pronto al rilascio |
| 6 — Evoluzioni (non pianificate) | Parola di attivazione, 3D, voci per azienda, testi parlati migliori nei moduli | — |

Ogni fase si verifica con prove nell'app (server di prova); le prove vocali richiedono Chrome/Edge e un microfono vero.

## 9. Decisioni aperte per l'utente

| # | Decisione | Proposta |
|---|---|---|
| D1 | Tecnologia dell'avatar: Rive 2D, 3D o video? | Rive 2D (SVG semplice per il MVP) |
| D2 | Chi disegna il personaggio (nome, aspetto, stile) e chi verifica l'originalità? | Nome e aspetto a cura dell'utente |
| D3 | Fornitore voce: Azure Speech come default, regione UE? Esiste già un account/contratto Azure? | Azure, regione UE |
| D4 | TTS dal client con token o lato server? Con il parlato→testo diretto il server non misura i minuti: conteggio stimato (limite dichiarato come stima) o audio che passa dal server? | Client diretto con token e conteggio stimato nel MVP; lato server solo se servono conteggi rigorosi |
| D5 | Web Speech del browser come ripiego: sì (con avviso) o no (solo servizio con contratto)? | Sì, disattivabile dall'azienda |
| D6 | Ambito e livello di licenza: `Common` non ha livelli. (a) livello più alto tra gli applicativi attivi, (b) ambito dedicato con listino, (c) nessun legame nel MVP? Valori del limite di minuti mensili | (c) per il MVP, poi (a); limite parametrico |
| D7 | Registrazione di audio/trascrizioni: mai, o su scelta esplicita (di chi, per quanto tempo)? | Mai di default; opzione esplicita rimandata |
| D8 | Dati sensibili: letti ad alta voce o solo a schermo? Opzione per azienda? | Solo a schermo per i dati personali dei dipendenti, voce per esito e conferma |
| D9 | Ascolto continuo: offerto agli utenti o solo "premi per parlare"? | Premi per parlare di default; continuo opzionale |
| D10 | Lingue iniziali: solo italiano e inglese? | Sì |
| D11 | Dove salvare preferenze utente e scelte azienda | Lato server, schema Public (sezione 5.3) |
| D12 | Chiudere subito l'autorizzazione dell'endpoint della chat (sezione 6.1) come primo lavoro, prima di ogni altra cosa? | Sì (AS1) |

## 10. Tabella stato per area

| Area | Punti | Stato |
|---|---|---|
| 0. Prerequisiti (sicurezza della chat, decisioni) | AS1–AS2 | ⏳ 1/2 |
| A. Fondamenta (provider, token, impostazioni, CSP, conteggio) | AS3–AS7 | ⏳ 0/5 |
| B. Licenze, dati, abilitazioni | AS8–AS14 | ⏳ 0/7 |
| C. Motore e testi per il parlato | AS15–AS19 | ⏳ 0/5 |
| D. Voce (STT, TTS, servizio unico, errori) | AS20–AS26 | ⏳ 0/7 |
| E. Personaggio e interfaccia | AS27–AS35 | ⏳ 0/9 |
| F. Interazione (barge-in, ascolto, streaming) | AS36–AS40 | ⏳ 0/5 |
| G. Privacy, sicurezza, accessibilità | AS41–AS45 | ⏳ 0/5 |
| H. Test e prove | AS46–AS52 | ⏳ 0/7 |
| I. Documentazione, costi e merge | AS53–AS57 | ⏳ 0/5 |

## 11. Checklist

Ordine: prerequisiti → fondamenta → licenze e dati → motore → voce → personaggio → interazione → privacy → prove → documentazione. Ramo di competenza: tutti `Infrastructure_Dev` (poi merge verso gli altri rami nell'ordine di progetto, solo su conferma); nessun punto tocca i rami dei moduli.

### 0. Prerequisiti
- [x] AS1 **Chiudere l'autorizzazione di `ChatAIController.SendMessage`** (`[Authorize]` commentato, nessuna policy globale; sezione 6.1) e verificare gli altri metodi senza controllo, coordinandosi con il piano sicurezza; prova 401 senza autenticazione. Prerequisito di AS5 e AS43 — Infrastructure_Dev
- [ ] AS2 Decisioni D1–D12 della sezione 9 prese dall'utente — Infrastructure_Dev (documento)

### A. Fondamenta
- [ ] AS3 Interfacce dei provider vocali (`ISpeechTokenProvider`, STT, TTS) e scelta da `AI:Voice:*`, sul modello della scelta del LLM — Infrastructure_Dev
- [ ] AS4 Impostazioni `AI:Voice` in `appsettings.json` (provider, regione, voci per lingua, durata token, limiti per utente e azienda) e chiave in variabile d'ambiente — Infrastructure_Dev
- [ ] AS5 `VoiceController` con `[Authorize]` esplicito: emissione token a breve scadenza, limite di richieste per utente **e per azienda**, rifiuto se funzione disabilitata o quota esaurita (dipende da AS1) — Infrastructure_Dev
- [ ] AS6 CSP e rete: apertura ai soli domini del fornitore, HTTPS, WebSocket; controllo della licenza dell'SDK; caricamento a richiesta — Infrastructure_Dev
- [ ] AS7 Conteggio dei minuti secondo D4 (stima dalle emissioni di token e dalle sessioni dichiarate, oppure audio dal server) e dei caratteri di sintesi — Infrastructure_Dev

### B. Licenze, dati, abilitazioni
- [ ] AS8 Decisione sull'ambito della licenza (`Common` non ha livelli: D6) e controllo con `HasAtLeastAsync`, con comportamento neutro (come `Pro`) a licenze non attive — Infrastructure_Dev
- [ ] AS9 **Lavoro di licenze**: nuovo metodo sui limiti per i minuti di conversazione al mese per azienda, campo sul piano di listino, valore bloccato sull'abbonamento, valori predefiniti in `AppSetting` (§8.1.2 della licenza) — Infrastructure_Dev
- [ ] AS10 Entità `UserVoicePreference`, `CompanyVoiceSetting`, `CompanyVoiceUsage` (schema Public) con repository, AutoMapper, servizi e migration secondo `GENERAZIONE_TABELLE_GUIDA_COMPLETA.md`, verifica su PostgreSQL 14 — Infrastructure_Dev
- [ ] AS11 Servizi di abilitazione per azienda e preferenze per utente (solo via repository), calcolo sull'insieme dei ruoli, mai `roles[0]` — Infrastructure_Dev
- [ ] AS12 Migrazione della scelta locale delle risposte vocali (oggi nel browser) alle preferenze sul server — Infrastructure_Dev
- [ ] AS13 Inclusione delle tre tabelle nella cancellazione fisica di azienda e utente — Infrastructure_Dev
- [ ] AS14 Pagine di impostazioni: utente (voce, personaggio, velocità, animazioni ridotte, sottotitoli) e azienda (abilitazione, default), coerenti con le convenzioni del menu Personalizzazioni — Infrastructure_Dev

### C. Motore e testi per il parlato
- [ ] AS15 Campo "origine voce" nella richiesta di chat e istruzione di `SpeechText` breve nel prompt, in modo compatibile (valori predefiniti: i moduli non si toccano) — Infrastructure_Dev
- [ ] AS16 Funzione di adattamento del testo al parlato (markdown, date, importi, lunghezza) — Infrastructure_Dev
- [ ] AS17 Testi it/en (funzioni, informativa, messaggi del personaggio) — Infrastructure_Dev
- [ ] AS18 Miglioramento del motore (dal documento precedente, sezione 10): "non disponibile per il tuo ruolo" al posto di "non ho capito" — Infrastructure_Dev
- [ ] AS19 Verifica di compatibilità con personalizzazioni (`Filter4Customizations`), MCP e widget: esito "nessun impatto" annotato o correzioni — Infrastructure_Dev

### D. Voce
- [ ] AS20 STT Azure Speech nel client (SDK a richiesta, risultati parziali, token rinnovato) — Infrastructure_Dev
- [ ] AS21 STT di ripiego con Web Speech (esistente `speech.service.ts`) dietro la stessa interfaccia, con avviso privacy — Infrastructure_Dev
- [ ] AS22 TTS Azure con audio, confini di parola e visemi — Infrastructure_Dev
- [ ] AS23 TTS di ripiego `speechSynthesis` (esistente `speech-output.service.ts`) dietro la stessa interfaccia — Infrastructure_Dev
- [ ] AS24 Servizio client unico "assistente vocale" (coordina STT, chat, TTS e stato) che sostituisce l'uso diretto dei due servizi nel FAB — Infrastructure_Dev
- [ ] AS25 Voci per lingua (it/en, due voci) e velocità/volume regolabili — Infrastructure_Dev
- [ ] AS26 Gestione errori (rete, permesso microfono negato, token scaduto, quota esaurita, rete chiusa) con ripiego sulla chat testuale — Infrastructure_Dev

### E. Personaggio e interfaccia
- [ ] AS27 Disegno del personaggio originale (scheda, stati, bocca a 8–12 visemi) — Infrastructure_Dev (asset)
- [ ] AS28 Componente personaggio (SVG semplice per il MVP, poi Rive) con input stato e visema — Infrastructure_Dev
- [ ] AS29 Macchina a stati (fermo, ascolta, pensa, parla, contento, confuso) — Infrastructure_Dev
- [ ] AS30 Mappatura visemi Azure → forme di bocca — Infrastructure_Dev
- [ ] AS31 Pannello ancorato al FAB, riducibile a icona, caricamento a richiesta — Infrastructure_Dev
- [ ] AS32 Sottotitoli con parola evidenziata — Infrastructure_Dev
- [ ] AS33 "Premi per parlare" con tasto da tastiera e pulsante — Infrastructure_Dev
- [ ] AS34 Interruttori utente per voce e personaggio nella finestra della chat (legati alle preferenze, AS11) — Infrastructure_Dev
- [ ] AS35 Con funzione disabilitata dall'azienda o dall'utente, la chat resta quella di oggi — Infrastructure_Dev

### F. Interazione
- [ ] AS36 Barge-in: interruzione dell'audio e scarto della risposta in coda — Infrastructure_Dev
- [ ] AS37 Cancellazione d'eco e prove con/senza cuffie — Infrastructure_Dev
- [ ] AS38 Ascolto continuo opzionale, con costo e avviso — Infrastructure_Dev
- [ ] AS39 Frasi di cortesia durante l'attesa — Infrastructure_Dev
- [ ] AS40 Streaming a frasi della risposta (server + client) e TTS dalla prima frase — Infrastructure_Dev

### G. Privacy, sicurezza, accessibilità
- [ ] AS41 Informativa e consenso al primo uso (con data e versione memorizzate); testo pronto per il registro dei trattamenti del cliente — Infrastructure_Dev
- [ ] AS42 Verifica contratto/DPA e regione UE del fornitore, esclusione dell'uso dei dati per addestramento — Infrastructure_Dev (documento)
- [ ] AS43 Controlli di sicurezza: nessuna scrittura senza conferma, nessun log di audio o trascrizioni complete, limiti per utente e azienda (dopo AS1) — Infrastructure_Dev
- [ ] AS44 Accessibilità: tastiera, `aria-live`, `prefers-reduced-motion`, contrasto — Infrastructure_Dev
- [ ] AS45 Opzione per i dati sensibili solo a schermo (D8) — Infrastructure_Dev

### H. Test e prove
- [ ] AS46 Test automatici lato server: emissione token (401 senza autenticazione, limiti per utente e azienda, funzione disabilitata), adattamento del testo al parlato, abilitazioni e licenza con comportamento neutro — Infrastructure_Dev
- [ ] AS47 Test automatici lato client: macchina a stati, servizio unico (con provider finti), ripiego e gestione errori — Infrastructure_Dev
- [ ] AS48 Prova con un utente **User + Admin** a livello Company (`Usable4Role`, abilitazioni e comandi sull'insieme dei ruoli, mai `roles[0]`) — Infrastructure_Dev
- [ ] AS49 Prove nel browser (Chrome, Edge, Safari) e su dispositivi diversi; include la prova di voce ancora aperta in `ANALISI_INFRASTRUCTURE_CHAT_AI.md` — Infrastructure_Dev
- [ ] AS50 Prova **Firefox senza voce** (nessun riconoscimento): ripiego sul testo senza errori e con messaggio chiaro — Infrastructure_Dev
- [ ] AS51 Prova con rete aziendale restrittiva (CSP, proxy, WebSocket bloccati) — Infrastructure_Dev
- [ ] AS52 Statistiche d'uso (minuti, caratteri per azienda): solo aggregati e, se esportate, solo tramite job pianificato — Infrastructure_Dev

### I. Documentazione, costi e merge
- [ ] AS53 Verifica dei costi sui listini aggiornati e prova di consumo reale — Infrastructure_Dev (documento)
- [ ] AS54 Aggiornare `ANALISI_INFRASTRUCTURE_CHAT_AI.md` (stato della voce V1–V4 e rimando) — Infrastructure_Dev (documento)
- [ ] AS55 Aggiornare la guida utente `nvxapp.server.service/Manuals/infrastructure.it.md` (e la versione inglese) con l'assistente vocale — Infrastructure_Dev
- [ ] AS56 Aggiornare `ANALISI_INFRASTRUCTURE_LICENZE.md` e `ANALISI_INFRASTRUCTURE_SICUREZZA.md` con i punti nati da questa analisi — Infrastructure_Dev (documento)
- [ ] AS57 Merge verso gli altri rami nell'ordine di progetto (solo su conferma dell'utente) — Infrastructure_Dev → moduli → AllFunction_Dev
