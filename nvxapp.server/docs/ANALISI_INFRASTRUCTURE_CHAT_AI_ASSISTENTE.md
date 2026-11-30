# Analisi: assistente vocale con personaggio animato

> Analisi del 30/11/2026, branch `Infrastructure_Dev` (worktree `wt_assistente`, ramo `Infrastructure_Dev_assistente`). Nessun lavoro iniziato: solo analisi.
>
> **Obiettivo**: conversazione naturale a voce con un personaggio animato (stile app per imparare le lingue), sopra la chat AI e i comandi vocali già esistenti. Il personaggio è **originale**: niente personaggi o mascotte di terzi.

**Percorso "passo passo" dal 30/11/2026 (sezione 12): passo 1 (preferenza "Chat e voce" e visibilità nel FAB) provato nell'app e mergiato il 30/11/2026; passo 2 (personaggio spostabile che accende i comandi vocali) svolto nel worktree `wt_assist_ui`, da provare nell'app e da mergiare. Il piano a 64 punti qui sotto resta come riferimento storico.**

Legenda: ✅ svolto · ⏳ da fare · 🔍 da valutare. Lo stato si aggiorna nella checklist (sezione 11); la tabella della sezione 10 riassume per area.

Questo documento **estende** `ANALISI_INFRASTRUCTURE_CHAT_AI.md` (motore di dialogo, comandi, voce V1–V4 del browser). Quel documento ha ancora aperta la prova della voce in Chrome/Edge (sezione 10): qui la voce del browser resta quella del MVP, ma passa dietro interfacce comuni (provider) così che un servizio cloud come Azure possa sostituirla per configurazione in una fase successiva, con un personaggio che parla.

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
| A1 | Voci del browser: qualità diversa per PC e browser, nessun evento di "visema" (solo `boundary` sulle parole, non sempre emesso) | Lip-sync approssimato nel MVP; visemi veri solo con Azure |
| A2 | Web Speech (riconoscimento): solo Chrome/Edge; Chrome invia l'audio a Google, Edge a Microsoft | Firefox escluso dal parlato (si scrive, il personaggio risponde a voce); informativa da dare |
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

**Raccomandazione (decisa il 30/11/2026)**: il MVP usa il provider **browser** (Web Speech, già implementato), a costo zero e senza contratti. Limiti dichiarati: funziona solo in Chrome/Edge (in Firefox si scrive e il personaggio risponde a voce); Chrome invia l'audio a Google e Edge a Microsoft (informativa all'utente, sezione 6.2). Le interfacce provider comuni (client) permettono di passare ad **Azure Speech** (fase successiva opzionale, solo se serve) cambiando la configurazione; Web Speech resta come ripiego. Whisper come altra implementazione eventuale.

### 3.3 Testo → parlato (TTS)

| Opzione | Pro | Contro |
|---|---|---|
| **Azure Speech (voci neurali)** | Evento `VisemeReceived` (ID viseme con tempo): lip-sync preciso senza analisi dell'audio; confini di parola per i sottotitoli; molte voci it-IT e en-GB/en-US (es. `it-IT-ElsaNeural`, `it-IT-DiegoNeural`, `en-US-JennyNeural`: nomi e disponibilità da verificare nel catalogo); regione UE | A pagamento a caratteri; dipendenza da fornitore |
| `speechSynthesis` del browser (già in uso) | Gratuito | Nessun visema e audio non accessibile (bocca animata solo tra inizio e fine e sugli eventi `boundary`), voci diverse per dispositivo |
| Altri cloud (Google Cloud TTS, Amazon Polly, ElevenLabs) | Voci buone; Polly ha speech marks con visemi; ElevenLabs voci molto naturali | Visemi assenti o diversi per fornitore; ElevenLabs costo alto e dati extra UE |

**Raccomandazione (decisa il 30/11/2026)**: il MVP usa `speechSynthesis` del browser (costo zero). Qualità e disponibilità delle voci variano per PC e browser (alcune voci italiane possono mancare). **Lip-sync del MVP**: con `speechSynthesis` l'audio non è accessibile al Web Audio, quindi la bocca **non** si può animare dall'ampiezza del suono; si anima la bocca tra `onstart` e `onend` dell'enunciato, con impulsi sugli eventi `boundary` (inizio parola) e, per le voci che non emettono `boundary` (alcune voci online di Chrome), con un ciclo regolare. Il risultato è un lip-sync approssimato ma credibile. **Visemi veri** (forme di bocca sincronizzate) solo con **Azure Speech** (evento `VisemeReceived`), fase successiva. L'interfaccia astratta restituisce eventi `{tipo, tempo, visema?}`: ogni implementazione riempie quello che sa fare.

### 3.4 Provider astratti: browser ora, Azure poi

**MVP**: interfacce comuni lato client (STT e TTS, con eventi di stato, parola e fine) con implementazione `browser`; nessun endpoint server per la voce, nessun token, nessun contatore. La scelta del provider si legge da configurazione, come l'LLM si sceglie da `AI:UseLLM`, così che Azure sia una sostituzione per configurazione.

**Fase Azure (successiva, opzionale, attivata solo se serve)**: quanto segue in questa sezione vale solo per quella fase (token dal server, `VoiceController`, licenza e limite di minuti, contatori, CSP).

- `AI:Voice:SttProvider` e `AI:Voice:TtsProvider` (`browser`, `azure`, `none`), più `AI:Voice:<provider>:Region`, voce per lingua, ecc.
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

*Vale per la fase Azure: con la voce del browser (MVP) non c'è consumo a pagamento e non servono licenza né limite di minuti.*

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

*MVP: le prime due entità (preferenze utente, abilitazione per azienda). `CompanyVoiceUsage` serve solo alla fase Azure.*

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
- Nessun progetto di test server esiste: la prova 401 automatica non c'è, resta una prova a mano (chiamata senza token = 401) e, per il `VoiceController` (AS50), il test va scritto con quello.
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

**MVP (voce del browser): 0 euro di voce** (riconoscimento e sintesi sono del browser, nessun contratto). Resta il costo del LLM già in uso e quello una tantum del disegno del personaggio.

Fase Azure (successiva, opzionale): ordini di grandezza da fonti terze, **da verificare sul listino ufficiale (regione UE)** prima di decidere; i prezzi cambiano e variano per regione e valuta.

| Voce | Ordine di grandezza | Note |
|---|---|---|
| Azure Speech TTS neurale | circa 15 USD per milione di caratteri | Una risposta di 200 caratteri costa circa 0,003 USD |
| Azure Speech STT in tempo reale | circa 1 USD per ora di audio | Si paga l'audio inviato: con "premi per parlare" meno che con ascolto continuo |
| Pacchetti prepagati Azure (commitment) | per esempio 960 USD per 80 milioni di caratteri | Sconto a impegno; solo per volumi alti |
| Avatar realistico Azure | circa 0,50 USD al minuto di sessione aperta | **Scartato**: costo proporzionale al tempo di apertura |
| Avatar video di altri fornitori (HeyGen, D-ID, Tavus) | da decine a centinaia di euro al mese più costo a minuto | Non raccomandato |
| Whisper via API | circa 0,006 USD al minuto | Alternativa STT |
| LLM (DeepSeek) | già in uso; le risposte brevi costano poco | Il costo per turno non cambia con la voce |
| Rive | nessun costo di runtime per l'uso base | Costo una tantum del disegno e dell'animazione |

Esempio di stima per la fase Azure (da rifare con i dati reali): 20 interazioni al giorno, 5 secondi di parlato per interazione, risposte di 200 caratteri, 22 giorni al mese. STT: 20 x 5 s x 22 giorni, circa 36 minuti, cioè circa 0,6 USD; TTS: 20 x 200 x 22, circa 88.000 caratteri, cioè circa 1,3 USD. In totale **circa 2 USD per utente attivo al mese**. Il costo cresce con gli utenti attivi: da qui i limiti per azienda e il legame alla licenza della fase Azure.

| Rischio | Mitigazione |
|---|---|
| Riconoscimento errato di nomi propri e numeri | Scritture sempre confermate; ricerca tollerante dei nomi (già L4); riepilogo detto e scritto |
| Latenza (STT + LLM + TTS) percepita lunga | Streaming a frasi, stato "pensa" animato, frasi di cortesia, risultati parziali |
| Barge-in ed eco (l'assistente sente se stesso) | Cancellazione d'eco del browser, scarto `isEcho`, cuffie consigliate, prove su più dispositivi |
| Qualità delle voci del browser variabile (voci italiane assenti o robotiche, nessun `boundary`) | Scelta della voce migliore disponibile, ciclo regolare di ripiego per la bocca, avviso e voce alternativa; qualità superiore con Azure |
| Costi fuori controllo (solo fase Azure) | Limiti per utente/azienda, token a scadenza, ascolto continuo disattivo di default; nel MVP nessun costo di voce |
| Privacy (audio al cloud: Google con Chrome, Microsoft con Edge) | Informativa (sezione 6.2), blocco per azienda; con Azure regione UE e DPA |
| Browser senza riconoscimento vocale (Firefox, Safari parziale) | MVP: si scrive e il personaggio risponde a voce; con Azure il parlato funziona ovunque |
| Dipendenza da un fornitore | Interfacce astratte, seconda implementazione (browser/altro) |
| Personaggio troppo infantile o fastidioso in un contesto di lavoro | Stile sobrio, riducibile a icona, facilmente disattivabile; prova con utenti |
| Somiglianza involontaria con personaggi esistenti | Disegno originale, verifica prima della pubblicazione |
| Prestazioni su PC datati | Rive 2D leggero, caricamento a richiesta di personaggio e (con Azure) SDK |

## 8. Fasi di realizzazione

Tutto il lavoro comune sta in **Infrastructure_Dev**; i moduli non richiedono modifiche. Si parte dalla **voce del browser** (decisione del 30/11/2026); Azure è una fase successiva opzionale.

| Fase | Contenuto | Risultato |
|---|---|---|
| **1 — MVP con voce del browser** | Interfacce provider comuni (client) con implementazione browser; STT e TTS del browser (Web Speech, già presenti) dietro le interfacce; personaggio (SVG/Rive) con stati fermo, ascolta, pensa, parla; lip-sync approssimato (onstart/onend, impulsi `boundary`, ciclo regolare di ripiego); sottotitoli; "premi per parlare"; abilitazione azienda e preferenze utente; testi it/en; informativa (Google/Microsoft) | Conversazione a voce funzionante a costo zero (Chrome/Edge; Firefox: si scrive) |
| **2 — Interazione naturale** | Barge-in, ascolto continuo, risposte adattate al parlato, frasi di cortesia, stati contento/confuso, gestione errori | Dialogo fluido |
| **3 — Streaming** | Risposta a frasi, sintesi che parte dalla prima frase | Latenza ridotta |
| **4 — Rifinitura** | Cambio lingua a metà conversazione, accessibilità completa, prove su browser e dispositivi, documentazione | Pronto al rilascio |
| **5 — Azure (opzionale, solo se serve)** | Contratto e regione UE; `VoiceController` con token dal server; STT e TTS Azure sostituiscono il provider browser per configurazione; visemi veri; licenza e limite di minuti; contatori; CSP | Voce più naturale, lip-sync preciso, parlato anche in Firefox |
| 6 — Evoluzioni (non pianificate) | Parola di attivazione, 3D, voci per azienda, testi parlati migliori nei moduli | — |

Ogni fase si verifica con prove nell'app (server di prova); le prove vocali richiedono Chrome/Edge e un microfono vero.

## 9. Decisioni aperte per l'utente

D1 e D3 sono chiuse. D4, D5 e D6 riguardano solo la fase Azure e non servono per il MVP. Restano da prendere per il MVP: D2, D7, D8, D9, D10, D11, D12.

| # | Decisione | Proposta |
|---|---|---|
| D1 | ✅ **Decisa il 30/11/2026**: avatar Rive 2D, personaggio originale (SVG semplice per cominciare) | — |
| D2 | Chi disegna il personaggio (nome, aspetto, stile) e chi verifica l'originalità? | Nome e aspetto a cura dell'utente |
| D3 | ✅ **Decisa il 30/11/2026**: il MVP usa la voce del browser (Web Speech); Azure in un secondo tempo, sostituendo il provider | — |
| D4 *(solo fase Azure)* | TTS dal client con token o lato server? Con il parlato→testo diretto il server non misura i minuti: conteggio stimato (limite dichiarato come stima) o audio che passa dal server? | Client diretto con token e conteggio stimato nel MVP; lato server solo se servono conteggi rigorosi |
| D5 *(solo fase Azure)* | Web Speech del browser come ripiego: sì (con avviso) o no (solo servizio con contratto)? | Sì, disattivabile dall'azienda |
| D6 *(solo fase Azure)* | Ambito e livello di licenza: `Common` non ha livelli. (a) livello più alto tra gli applicativi attivi, (b) ambito dedicato con listino, (c) nessun legame nel MVP? Valori del limite di minuti mensili | (c) per il MVP, poi (a); limite parametrico |
| D7 | Registrazione di audio/trascrizioni: mai, o su scelta esplicita (di chi, per quanto tempo)? | Mai di default; opzione esplicita rimandata |
| D8 | Dati sensibili: letti ad alta voce o solo a schermo? Opzione per azienda? | Solo a schermo per i dati personali dei dipendenti, voce per esito e conferma |
| D9 | Ascolto continuo: offerto agli utenti o solo "premi per parlare"? | Premi per parlare di default; continuo opzionale |
| D10 | Lingue iniziali: solo italiano e inglese? | Sì |
| D11 | Dove salvare preferenze utente e scelte azienda | Lato server, schema Public (sezione 5.3) |
| D12 | Chiudere subito l'autorizzazione dell'endpoint della chat (sezione 6.1) come primo lavoro, prima di ogni altra cosa? | Sì (AS1) |

## 10. Tabella stato per area

**MVP con voce del browser (AS1–AS46)**

| Area | Punti | Stato |
|---|---|---|
| 0. Prerequisiti (sicurezza della chat, decisioni) | AS1–AS2 | ⏳ 1/2 |
| A. Fondamenta (interfacce provider, configurazione) | AS3–AS4 | ⏳ 0/2 |
| B. Dati e abilitazioni | AS5–AS9 | ⏳ 0/5 |
| C. Motore e testi per il parlato | AS10–AS14 | ⏳ 0/5 |
| D. Voce del browser | AS15–AS19 | ⏳ 0/5 |
| E. Personaggio e interfaccia | AS20–AS28 | ⏳ 0/9 |
| F. Interazione (barge-in, ascolto, streaming) | AS29–AS33 | ⏳ 0/5 |
| G. Privacy, sicurezza, accessibilità | AS34–AS37 | ⏳ 0/4 |
| H. Test e prove | AS38–AS42 | ⏳ 0/5 |
| I. Documentazione e merge del MVP | AS43–AS46 | ⏳ 0/4 |

**Fase Azure, successiva e opzionale (AS47–AS64)**

| Area | Punti | Stato |
|---|---|---|
| Z1. Contratto, server e token | AS47–AS51 | ⏳ 0/5 |
| Z2. Voce Azure e visemi | AS52–AS54 | ⏳ 0/3 |
| Z3. Licenze, dati e conteggio | AS55–AS59 | ⏳ 0/5 |
| Z4. Test, costi, documentazione e merge | AS60–AS64 | ⏳ 0/5 |

## 11. Checklist

Ordine: prerequisiti → fondamenta → dati → motore → voce del browser → personaggio → interazione → privacy → prove → documentazione e merge del MVP; poi, solo se serve, la fase Azure. Ramo di competenza: tutti `Infrastructure_Dev` (poi merge verso gli altri rami nell'ordine di progetto, solo su conferma); nessun punto tocca i rami dei moduli.

# MVP con voce del browser

### 0. Prerequisiti
- [x] AS1 **Chiudere l'autorizzazione di `ChatAIController.SendMessage`** (`[Authorize]` commentato, nessuna policy globale; sezione 6.1) e verificare gli altri metodi senza controllo, coordinandosi con il piano sicurezza; prova 401 senza autenticazione. Prerequisito di AS5 e AS43 — Infrastructure_Dev
- [ ] AS2 Decisioni D2, D7–D12 della sezione 9 prese dall'utente (D1 e D3 già decise il 30/11/2026; D4–D6 solo per la fase Azure) — Infrastructure_Dev (documento)

### A. Fondamenta
- [ ] AS3 Interfacce provider comuni lato client (riconoscimento e sintesi, con eventi di stato, parola `boundary`, fine) e implementazione `browser`; progettate perché Azure sia una sostituzione per configurazione — Infrastructure_Dev
- [ ] AS4 Scelta del provider da configurazione (`AI:Voice:SttProvider` e `TtsProvider`, predefinito `browser`) letta dal client — Infrastructure_Dev

### B. Dati e abilitazioni
- [ ] AS5 Entità `UserVoicePreference` e `CompanyVoiceSetting` (schema Public) con repository, AutoMapper, servizi e migration secondo `GENERAZIONE_TABELLE_GUIDA_COMPLETA.md`, verifica su PostgreSQL 14 — Infrastructure_Dev
- [ ] AS6 Servizi di abilitazione per azienda (CompanyPowerAdmin, blocco del cloud) e preferenze per utente, solo via repository; calcolo sull'insieme dei ruoli, mai `roles[0]` — Infrastructure_Dev
- [ ] AS7 Migrazione della scelta locale delle risposte vocali (oggi nel browser) alle preferenze sul server — Infrastructure_Dev
- [ ] AS8 Inclusione delle due tabelle nella cancellazione fisica di azienda e utente — Infrastructure_Dev
- [ ] AS9 Pagine di impostazioni: utente (voce, personaggio, velocità, animazioni ridotte, sottotitoli) e azienda (abilitazione, default), coerenti con le convenzioni del menu Personalizzazioni — Infrastructure_Dev

### C. Motore e testi per il parlato
- [ ] AS10 Campo "origine voce" nella richiesta di chat e istruzione di `SpeechText` breve nel prompt, in modo compatibile (valori predefiniti: i moduli non si toccano) — Infrastructure_Dev
- [ ] AS11 Funzione di adattamento del testo al parlato (markdown, date, importi, lunghezza) — Infrastructure_Dev
- [ ] AS12 Testi it/en (funzioni, informativa, messaggi del personaggio) — Infrastructure_Dev
- [ ] AS13 Miglioramento del motore (dal documento precedente, sezione 10): "non disponibile per il tuo ruolo" al posto di "non ho capito" — Infrastructure_Dev
- [ ] AS14 Verifica di compatibilità con personalizzazioni (`Filter4Customizations`), MCP e widget: esito "nessun impatto" annotato o correzioni — Infrastructure_Dev

### D. Voce del browser
- [ ] AS15 Riconoscimento: adattare `speech.service.ts` all'interfaccia (solo Chrome/Edge; in Firefox si scrive, il personaggio risponde a voce, con messaggio chiaro) — Infrastructure_Dev
- [ ] AS16 Sintesi: adattare `speech-output.service.ts` all'interfaccia, esponendo `onstart`, `onend` e `boundary` — Infrastructure_Dev
- [ ] AS17 Servizio client unico "assistente vocale" (coordina riconoscimento, chat, sintesi e stato) che sostituisce l'uso diretto dei due servizi nel FAB — Infrastructure_Dev
- [ ] AS18 Scelta della voce migliore per lingua (it/en), velocità e volume regolabili; gestione delle voci mancanti — Infrastructure_Dev
- [ ] AS19 Gestione errori (permesso microfono negato, browser senza riconoscimento, nessuna voce nella lingua, riconoscimento che si ferma) con ripiego sulla chat testuale — Infrastructure_Dev

### E. Personaggio e interfaccia
- [ ] AS20 Disegno del personaggio originale (scheda, stati, bocca a poche forme per il MVP, estendibile a 8–12 per i visemi Azure) — Infrastructure_Dev (asset)
- [ ] AS21 Componente personaggio (SVG semplice, poi Rive) con input stato e impulso di bocca — Infrastructure_Dev
- [ ] AS22 Macchina a stati (fermo, ascolta, pensa, parla, contento, confuso) — Infrastructure_Dev
- [ ] AS23 Lip-sync del MVP: bocca animata tra `onstart` e `onend`, impulsi sugli eventi `boundary`, ciclo regolare di ripiego se la voce non emette `boundary` (l'ampiezza dell'audio non è accessibile con `speechSynthesis`) — Infrastructure_Dev
- [ ] AS24 Pannello ancorato al FAB, riducibile a icona, caricamento a richiesta — Infrastructure_Dev
- [ ] AS25 Sottotitoli (parola evidenziata quando arrivano i `boundary`) — Infrastructure_Dev
- [ ] AS26 "Premi per parlare" con tasto da tastiera e pulsante — Infrastructure_Dev
- [ ] AS27 Interruttori utente per voce e personaggio nella finestra della chat (legati alle preferenze, AS6) — Infrastructure_Dev
- [ ] AS28 Con funzione disabilitata dall'azienda o dall'utente, la chat resta quella di oggi — Infrastructure_Dev

### F. Interazione
- [ ] AS29 Barge-in: interruzione dell'audio e scarto della risposta in coda — Infrastructure_Dev
- [ ] AS30 Cancellazione d'eco e prove con/senza cuffie — Infrastructure_Dev
- [ ] AS31 Ascolto continuo opzionale, con avviso (il riconoscimento resta aperto) — Infrastructure_Dev
- [ ] AS32 Frasi di cortesia durante l'attesa — Infrastructure_Dev
- [ ] AS33 Streaming a frasi della risposta (server + client) e sintesi dalla prima frase — Infrastructure_Dev

### G. Privacy, sicurezza, accessibilità
- [ ] AS34 Informativa e consenso al primo uso (l'audio va a Google con Chrome e a Microsoft con Edge; con data e versione memorizzate); testo pronto per il registro dei trattamenti del cliente; blocco per azienda — Infrastructure_Dev
- [ ] AS35 Controlli di sicurezza: nessuna scrittura senza conferma, nessun log di audio o trascrizioni complete (restano in SIC-07 i limiti per utente e azienda sulla chat) — Infrastructure_Dev
- [ ] AS36 Accessibilità: tastiera, `aria-live`, `prefers-reduced-motion`, contrasto — Infrastructure_Dev
- [ ] AS37 Opzione per i dati sensibili solo a schermo (D8) — Infrastructure_Dev

### H. Test e prove
- [ ] AS38 Test automatici lato client: macchina a stati, servizio unico (con provider finti), lip-sync di ripiego, gestione errori — Infrastructure_Dev
- [ ] AS39 Test automatici lato server: abilitazioni e preferenze (ruoli, aziende diverse) — Infrastructure_Dev
- [ ] AS40 Prova con un utente **User + Admin** a livello Company (`Usable4Role`, abilitazioni e comandi sull'insieme dei ruoli, mai `roles[0]`) — Infrastructure_Dev
- [ ] AS41 Prove nel browser (Chrome, Edge, Safari) e su dispositivi diversi, con più voci installate; include la prova di voce ancora aperta in `ANALISI_INFRASTRUCTURE_CHAT_AI.md` — Infrastructure_Dev
- [ ] AS42 Prova **Firefox senza voce** (nessun riconoscimento): si scrive, il personaggio risponde a voce, nessun errore — Infrastructure_Dev

### I. Documentazione e merge del MVP
- [ ] AS43 Aggiornare `ANALISI_INFRASTRUCTURE_CHAT_AI.md` (stato della voce V1–V4 e rimando) — Infrastructure_Dev (documento)
- [ ] AS44 Aggiornare la guida utente `nvxapp.server.service/Manuals/infrastructure.it.md` (e la versione inglese) con l'assistente vocale — Infrastructure_Dev
- [ ] AS45 Aggiornare `ANALISI_INFRASTRUCTURE_SICUREZZA.md` con i punti nati da questa analisi — Infrastructure_Dev (documento)
- [ ] AS46 Merge del MVP verso gli altri rami nell'ordine di progetto (solo su conferma dell'utente) — Infrastructure_Dev → moduli → AllFunction_Dev

# Fase Azure (successiva, opzionale, solo se serve)

### Z1. Contratto, server e token
- [ ] AS47 Decisioni D4, D5, D6 (e account Azure, regione UE) prese dall'utente — Infrastructure_Dev (documento)
- [ ] AS48 Verifica contratto/DPA e regione UE del fornitore, esclusione dell'uso dei dati per addestramento — Infrastructure_Dev (documento)
- [ ] AS49 Interfacce lato server (`ISpeechTokenProvider`, ed eventuale `ITextToSpeechProvider`), impostazioni `AI:Voice:azure` e chiave in variabile d'ambiente `NVXAPP_AI__Voice__azure__ApiKey` — Infrastructure_Dev
- [ ] AS50 `VoiceController` con `[Authorize]` esplicito: emissione token a breve scadenza, limite di richieste per utente **e per azienda**, rifiuto se funzione disabilitata o quota esaurita; test automatico del 401 — Infrastructure_Dev
- [ ] AS51 CSP e rete: apertura ai soli domini del fornitore, HTTPS, WebSocket; controllo della licenza dell'SDK; caricamento a richiesta — Infrastructure_Dev

### Z2. Voce Azure e visemi
- [ ] AS52 Riconoscimento Azure Speech nel client (SDK a richiesta, risultati parziali, token rinnovato) dietro l'interfaccia AS3 — Infrastructure_Dev
- [ ] AS53 Sintesi Azure con audio, confini di parola e visemi dietro l'interfaccia AS3 — Infrastructure_Dev
- [ ] AS54 Mappatura visemi Azure → forme di bocca (8–12) del personaggio — Infrastructure_Dev

### Z3. Licenze, dati e conteggio
- [ ] AS55 Decisione sull'ambito della licenza (`Common` non ha livelli: D6) e controllo con `HasAtLeastAsync`, con comportamento neutro (come `Pro`) a licenze non attive — Infrastructure_Dev
- [ ] AS56 **Lavoro di licenze**: nuovo metodo sui limiti per i minuti di conversazione al mese per azienda, campo sul piano di listino, valore bloccato sull'abbonamento, valori predefiniti in `AppSetting` (§8.1.2 della licenza) — Infrastructure_Dev
- [ ] AS57 Entità `CompanyVoiceUsage` (schema Public) con repository, AutoMapper, migration e inclusione nella cancellazione fisica — Infrastructure_Dev
- [ ] AS58 Conteggio dei minuti secondo D4 (stima dalle emissioni di token e dalle sessioni dichiarate, oppure audio dal server) e dei caratteri di sintesi — Infrastructure_Dev
- [ ] AS59 Statistiche d'uso (minuti, caratteri per azienda): solo aggregati e, se esportate, solo tramite job pianificato — Infrastructure_Dev

### Z4. Test, costi, documentazione e merge
- [ ] AS60 Test automatici lato server: emissione token (401, limiti per utente e azienda, funzione disabilitata), licenza con comportamento neutro — Infrastructure_Dev
- [ ] AS61 Prova con rete aziendale restrittiva (CSP, proxy, WebSocket bloccati) e prova del parlato in Firefox con Azure — Infrastructure_Dev
- [ ] AS62 Verifica dei costi sul listino ufficiale (regione UE) e prova di consumo reale — Infrastructure_Dev (documento)
- [ ] AS63 Aggiornare `ANALISI_INFRASTRUCTURE_LICENZE.md` e la guida utente con la voce Azure — Infrastructure_Dev (documento)
- [ ] AS64 Merge della fase Azure verso gli altri rami nell'ordine di progetto (solo su conferma dell'utente) — Infrastructure_Dev → moduli → AllFunction_Dev

---

## 12. Piano passo passo (dal 30/11/2026)

L'implementazione precedente dell'assistente è stata ritirata il 30/11/2026 (personaggio, pannello, tabelle `UserVoicePreference` e `CompanyVoiceSetting` rimosse con la migration `RemoveAssistantVoice`). Restano la protezione dall'eco (`echo-guard.ts`) e la correzione di sicurezza della chat. Il percorso riparte **a passi**, decisi uno alla volta con l'utente; il FAB non viene sostituito, si aggiunge solo ciò che serve.

### Passo 1: preferenza "Chat e voce" e visibilità nel FAB

Decisioni dell'utente (30/11/2026):

- Pagina di configurazione **"Chat e voce"** con le preferenze del **singolo utente**, salvate sul server (valgono su ogni dispositivo). Per ora una sola variabile, **Modalità**, con 4 valori:
  - **Nessuna**: nel FAB non compaiono né il pulsante chat né il microfono;
  - **Chat**: solo il pulsante chat (la chat a finestra di oggi, senza microfono);
  - **Chat + vocale**: chat e microfono come oggi. **Valore predefinito** (anche senza riga salvata), così chi non sceglie nulla vede l'app com'è ora;
  - **Assistente**: nel FAB non compaiono né chat né microfono; compare invece un pulsante per **accendere e spegnere l'assistente** (vedi sotto). L'assistente vero arriva nei passi successivi: per ora nessun altro effetto.
- Pulsanti chat e microfono del FAB reagiscono subito alla scelta, anche senza ricaricare dopo il salvataggio.
- **Dove si apre la pagina**: non dal FAB, ma dal menu a destra della barra in alto (`page-toolbar`, quello di tema e lingua), voce **Chat e voce**, visibile agli utenti con login in qualunque modalità (così si può sempre tornare indietro). Decisione dell'utente: il FAB resta solo con chat, microfono e tasto dell'assistente.
- **Tasto on/off dell'assistente** (solo in modalità Assistente): pulsante in più nel FAB con icona e colore che mostrano lo stato (verde e icona piena se acceso, come il microfono con i comandi vocali attivi; il pulsante principale del FAB diventa verde se è acceso). Lo stato **non è una preferenza salvata**: vale per la sessione e parte sempre **spento** (login, ricarica della pagina, cambio di utente o azienda); torna spento anche al cambio di modalità e al logout. Sta in un servizio del client (`ChatPreferenceStateService.assistantActive$`), niente server né `localStorage`. Per ora accenderlo non fa altro: i passi successivi si agganciano a quello stato.
- Pagina standard di modifica (`BasePageConfirmCancelComponent<T>`, Conferma salva e torna indietro, Annulla esce), testi it/en.

Scelte tecniche:

- **Riuso**: l'unico meccanismo di preferenze utente esistente è `NotificaPreferenza` (una riga per categoria di avviso, con chiave la categoria): non è adatto a una variabile generale, quindi **tabella nuova** nello schema `public`, `ChatVocePreferenza` (una riga per utente, indice univoco su `IdAspNetUsers`, chiave esterna in cascata verso `AspNetUsers`), migration `AddChatVocePreferenza`.
- Repository `ChatVocePreferenzaRepository`, AutoMapper `ChatPreferenceMapper`, servizio `ChatPreferenceService`, controller `ChatPreferenceController` (`[Authorize]`, utente solo dal token). Nessun riferimento ai moduli.
- **"Lavora come"**: le preferenze delle notifiche non hanno alcun controllo (scrivono per l'utente del token, cioè l'impersonato); la scrittura delle preferenze Chat e voce, invece, viene **rifiutata** quando l'utente del login (`UserIdFirstConnection`) è diverso da quello del token, come fa il lavoro senza rete. La lettura restituisce la preferenza dell'utente del token.
- Client: `ChatPreferenceStateService` rilegge la preferenza quando cambiano utente o azienda del token (il primo token dopo il login non ha ancora l'azienda), vale solo l'ultima risposta; senza risposta valida resta il valore predefinito.

Passo successivo: vedi il passo 2.

Checklist del passo 1:

- [x] P1.1 Ricerca di un meccanismo di preferenze utente da riusare: esiste solo `NotificaPreferenza` (per categoria), non adatto; decisione: tabella nuova in `public`
- [x] P1.2 Entità `ChatVocePreferenza` e enum `ModalitaChatVoce`, `DbSet` e mappatura (indice univoco, FK in cascata), repository
- [x] P1.3 Migration `AddChatVocePreferenza`; `has-pending-model-changes` pulito
- [x] P1.4 Modelli, AutoMapper, servizio e controller `[Authorize]` (utente dal token), predefinito Chat + vocale, rifiuto della scrittura in "lavora come", messaggi it/en
- [x] P1.5 Client: modelli, servizio HTTP, `ChatPreferenceStateService` (modalità, ricarica a cambio utente/azienda, ultima risposta, stato on/off dell'assistente di sessione)
- [x] P1.6 Pagina "Chat e voce" (`BasePageConfirmCancelComponent`, Conferma/Annulla predefiniti), rotta `/chatpreference`, testi it/en
- [x] P1.7 FAB: chat e microfono visibili secondo la modalità, reazione immediata, microfono acceso spento se sparisce
- [x] P1.8 FAB: tasto on/off dell'assistente solo in modalità Assistente (icona e colore per lo stato, testi it/en)
- [x] P1.9 Voce "Chat e voce" nel menu a destra della barra in alto (tema e lingua), solo con login
- [x] P1.10 Test unitari del servizio di stato (visibilità per modalità, assistente spento all'inizio, reset a cambio modalità/utente/azienda/logout, ultima risposta)
- [x] P1.11 Build server, `ng build` di sviluppo, manuali it/en (`/chatpreference`)
- [x] P1.12 Prova nell'app avviata (le 4 modalità, salvataggio e reazione immediata del FAB, tasto assistente, "lavora come"): provato il 30/11/2026
- [x] P1.13 Merge verso gli altri rami nell'ordine di progetto: mergiato e pubblicato il 30/11/2026

### Passo 2: personaggio dell'assistente, spostabile, che usa i comandi vocali

Richiesta dell'utente (30/11/2026): "implementa la UI dell'assistente: deve essere spostabile e, quando attivo, deve funzionare come i comandi vocali: attiva il microfono e apre il pop-up con il testo ricevuto e il bottone per inviarlo. Usa gli stessi oggetti che usano già i comandi vocali."

Decisioni e scelte:

- **Nessun motore nuovo**: accendere l'assistente = accendere i comandi vocali del FAB (`SpeechService.VoiceCommandActive`). Si riusano gli stessi oggetti: riconoscimento vocale, bozza con il pulsante **Invia**, invio al motore della chat, risposte vocali, protezione dall'eco (`echo-guard.ts`, non toccata) e modalità di spegnimento già esistenti (inattività, errore, avviso con **Riattiva**).
- **Sincronia nei due sensi** (`assistant-voice-sync.ts`, agganciata da `FabMenuComponent`): assistente acceso/spento (tasto del FAB o clic sul personaggio) → microfono acceso/spento; microfono spento dai comandi vocali (o riacceso con Riattiva) → `assistantActive$` segue, solo in modalità Assistente; fuori da Assistente, senza microfono nel FAB, i comandi vocali si spengono. Lo stato on/off resta quello del passo 1: parte spento a inizio sessione, mai salvato.
- **Personaggio** (`AssistantWidgetComponent` + `AssistantAvatarComponent`, solo disegno): tondo di 68 px visibile solo in modalità Assistente, recuperato dal disegno SVG ritirato e semplificato a quattro stati: a riposo (grigio, occhi chiusi, "zz"), in ascolto (acceso), pensa (chat in corso) e parla (risposta vocale in corso). Nessun pannello, pagina o servizio dell'implementazione ritirata.
- **Clic o trascinamento**: sotto 5 px è un clic (accende/spegne), oltre è un trascinamento (mouse e touch); il personaggio resta sempre dentro la finestra; posizione ricordata per utente del login nel browser (`localStorage`, con try/catch, come proporzione della finestra); posizione iniziale sopra il FAB senza coprirlo; da tastiera **Alt + frecce** (con Maiusc il triplo); Invio o Spazio accendono/spengono.
- **Pop-up del testo dettato**: è lo stesso riquadro dei comandi vocali (bozza con testo e pulsante Invia), con la sola posizione cambiata: in modalità Assistente si apre vicino al personaggio, sopra se questo sta nella metà bassa dello schermo e sotto se sta in quella alta, centrato su di lui e dentro la finestra. Fuori dalla modalità Assistente resta dov'era (in alto al centro).
- **Accessibilità**: il personaggio è un pulsante con `aria-pressed`, `aria-label` e suggerimento di spostamento in it/en, `aria-keyshortcuts` per Alt + frecce, anello di fuoco visibile; `prefers-reduced-motion` ferma tutte le animazioni.
- **Invio sempre manuale con l'assistente attivo** (richiesta esplicita dell'utente): in modalità Assistente il testo dettato resta in bozza nel riquadro con il pulsante **Invia**, indipendentemente dall'impostazione di invio dei comandi vocali salvata nel browser; quella impostazione **non viene modificata** (fuori dalla modalità Assistente i comandi vocali restano come l'utente li ha configurati). In modalità Assistente il pulsante di cambio modalità di invio non compare nella finestra vocale.
- **Invio automatico a tempo con l'assistente acceso** (richiesta dell'utente, 30/11/2026): solo in modalità Assistente, quando arriva un comando vocale si apre il riquadro con il testo e due pulsanti, **Annulla** e **Invia**. Se l'utente non fa nulla il comando parte da solo dopo un'attesa (predefinita 4 secondi, costante unica `ASSISTANT_AUTO_SEND_MS` in `assistant-voice-sync.ts`), come se premesse Invia; nel pulsante Invia scorre il conto alla rovescia (es. "Invia (3)") con una barra sul bordo del riquadro, senza animazioni con `prefers-reduced-motion` e con un solo avviso statico per le tecnologie assistive (il numero che scorre è nascosto). Annulla scarta il testo e ferma l'invio. Nuovo parlato mentre scorre l'attesa: il testo si aggiunge alla bozza e l'attesa riparte da capo (anche mentre l'utente sta ancora parlando l'attesa è ferma). Se il testo viene modificato a mano (composer della finestra vocale) l'invio automatico si ferma e resta manuale finché la bozza non si svuota; con la finestra della chat aperta resta manuale. Nessun conto alla rovescia mentre l'assistente parla o si attende la risposta del motore (coerente con EchoGuard). In modalità vocale standard (Chat + vocale) non cambia nulla: invio manuale o automatico secondo l'impostazione dell'utente. Stessi oggetti dei comandi vocali: riquadro, bozza e `sendVoiceDraft()` esistenti; la logica è in `AutoSendController` (`assistant-voice-sync.ts`).
- **Progressione dell'attesa sempre visibile** (richiesta dell'utente, 30/11/2026): con "effetti di animazione" disattivati la barra solo CSS spariva, quindi la progressione è ora guidata dal codice. `AutoSendCountdown` emette la quota rimasta (da 1 a 0) ogni ~100 ms, a scatti di 1 s con `prefers-reduced-motion`, senza transizioni. La usano: una barra di 6 px sul bordo basso del riquadro (binario più chiaro, colore primario, leggibile in tema chiaro e scuro); il numero nel pulsante Invia (invariato); un **anello attorno al personaggio** che si svuota mentre il conto alla rovescia è attivo. La progressione ripartisce da 1 a ogni nuovo parlato e si azzera con Annulla, Invia, testo toccato o parlato in corso, come il conto alla rovescia.
- **Protezione dall'eco, una sola** (ripristinata il 30/11/2026: era andata persa con un reset del ramo): `EchoGuard` (`echo-guard.ts`) è l'unico meccanismo, per i comandi vocali del FAB e per l'assistente (che li usa). Mentre la sintesi del browser parla il microfono è fermo (`SpeechService.suspend()`, con abort) e i risultati che arrivassero comunque si scartano; riprende dopo ~500 ms dalla fine, solo se l'ascolto continuo era acceso; si scarta anche per somiglianza con il testo detto negli ultimi 8 s; le risposte di 1-2 parole ("sì", "no") non sono mai eco. Il vecchio `isEcho()` di `SpeechOutputService` è stato tolto (era un secondo meccanismo parziale). Con la voce del browser **l'interruzione mentre parla si fa col pulsante o col tasto, non a voce**: "premi per parlare" nella finestra vocale, oppure un clic sul personaggio mentre parla (ferma la voce senza spegnere l'assistente; un secondo clic lo spegne).

Checklist del passo 2:

- [x] P2.1 Studio dei comandi vocali di oggi (`SpeechService`, bozza e riquadro con Invia, invio al motore, spegnimento, protezione dall'eco) e scelta di riusarli senza duplicare servizi
- [x] P2.2 Personaggio SVG semplificato (riposo, ascolto, pensa, parla) con `prefers-reduced-motion`
- [x] P2.3 Trascinamento: soglia clic/trascinamento, limiti nella finestra, posizione ricordata per utente, posizione iniziale sopra il FAB, Alt + frecce
- [x] P2.4 Visibile solo in modalità Assistente; un clic = tasto del FAB; aria-label e testi it/en
- [x] P2.5 Sincronia assistente acceso/spento e comandi vocali nei due sensi (stato di sessione, parte spento)
- [x] P2.6 Riquadro del testo dettato vicino al personaggio, verso l'interno dello schermo
- [x] P2.7 Test unitari: trascinamento (clic o trascinamento, limiti, posizione ricordata, tastiera, posizione del riquadro), sincronia con i comandi vocali, visibilità solo in modalità Assistente
- [x] P2.8 `ng build` di sviluppo
- [x] P2.11 Invio sempre manuale in modalità Assistente (`isManualSend`), senza toccare l'impostazione salvata; test dedicato
- [x] P2.12 Protezione dall'eco ripristinata e unificata (`EchoGuard` + `suspend/resume` di `SpeechService` + eventi di `SpeechOutputService`, `isEcho()` tolto); clic sul personaggio che parla = interrompe la voce; test: niente testo dell'assistente in bozza mentre parla, ripresa dopo il margine, scarto per somiglianza
- [x] P2.13 Menu in alto: "Configura" (Chat e voce) chiude il pannello e poi apre la pagina; test
- [x] P2.14 Invio automatico a tempo con l'assistente acceso: riquadro con Annulla e Invia (conto alla rovescia, 4 s predefiniti), ripartenza con nuovo parlato, fermo se il testo è modificato, parlato dell'assistente o attesa della risposta; modalità standard invariata; test
- [x] P2.15 Progressione dell'attesa sempre visibile: barra di 6 px guidata dal codice (100 ms, a scatti di 1 s con movimento ridotto) e anello attorno al personaggio; test su controller (quota, scatti, azzeramento) e anello
- [ ] P2.9 Prova nell'app avviata (microfono, riquadro con Invia, trascinamento con mouse e touch, riposo/ascolto, riquadro in alto e in basso)
- [ ] P2.10 Merge verso gli altri rami nell'ordine di progetto (solo su conferma dell'utente)
- [ ] P3 Passi successivi dell'assistente: da decidere con l'utente
