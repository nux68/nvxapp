# Farsi trovare in rete (SEO e visibilità) — analisi

Ramo **Infrastructure** (sito pubblico: vetrina, pagine legali, registrazione). Collegati: `ANALISI_INFRASTRUCTURE_SHOWCASE.md`
(vetrina), `ANALISI_INFRASTRUCTURE_NOME_APP.md` (nome HR++), `ANALISI_INFRASTRUCTURE_LANCIO_BETA.md` (lancio, pagine legali),
`ANALISI_INFRASTRUCTURE_CONFRONTO_BIZNEO.md` (concorrenza), `ANALISI_INFRASTRUCTURE_DOCKER.md` (Caddy, dominio, VPS).

---

## 1. Obiettivo

Chi cerca in rete un software per presenze, note spese, documenti o HR di una piccola azienda (o un consulente del lavoro
che cerca uno strumento per i suoi clienti) deve **trovare HR++**, capire subito cosa fa e arrivare alla registrazione.
Tre fronti: **tecnico** (i motori di ricerca devono poter leggere il sito), **contenuti** (pagine che rispondono a ciò che
la gente cerca), **fuori dal sito** (directory, recensioni, collegamenti, misurazione).

## 2. Situazione attuale (verificata il 04/12/2026 sul Docker locale)

| Area | Oggi | Effetto |
|---|---|---|
| Tipo di sito | applicazione Angular/Ionic a pagina unica: il server manda sempre lo stesso `index.html` vuoto (`<app-root>`), il contenuto lo disegna JavaScript | Google lo legge con ritardo (seconda passata di rendering), Bing e gli altri motori, i social e i modelli AI spesso **non lo leggono affatto** |
| Titolo | `<title>HR++</title>` uguale per tutte le pagine (`app.component.ts` → `setTitle(SITE_NAME)`) | nei risultati tutte le pagine si chiamano "HR++" |
| Descrizione | nessun `meta description` | Google inventa l'estratto |
| Anteprime social | nessun Open Graph / Twitter card | link condivisi su LinkedIn/WhatsApp senza titolo, testo né immagine |
| Lingua | `<html lang="en">` fisso nell'`index.html`, poi cambiato da JavaScript; italiano e inglese sullo **stesso indirizzo** (scelta nel browser) | il motore vede una lingua sola e incerta; nessun `hreflang` |
| `robots.txt`, `sitemap.xml` | **assenti** (404) | nessuna indicazione su cosa indicizzare |
| Pagine inesistenti | rispondono **200** con l'app (fallback `MapFallbackToFile`) | "soft 404": il motore indicizza pagine vuote o doppie |
| Indirizzi canonici | nessun `canonical` | `/` e `/home` sono la stessa pagina con due indirizzi |
| Dati strutturati | nessuno (JSON-LD) | niente schede ricche (prezzo, FAQ, valutazioni) |
| Pagine pubbliche | `/home`, `/features`, `/pricing`, `/about` e `/contact` (→ `/legal/...`), `/legal/<id>` (15 pagine), `/register` | poche pagine, nessuna dedicata a un argomento cercato ("rilevazione presenze", "note spese") |
| Nome | **HR++**: i motori ignorano i simboli (`++` = "HR", parola generica e affollatissima) | cercando il nome non si trova il sito; serve sempre un complemento |
| Dominio | non ancora scelto (`App:PublicUrl` vuoto; Caddy pronto per Let's Encrypt) | prerequisito di tutto |
| Prestazioni | Caddy con HTTP/2 e compressione; client con caricamento a pezzi (lazy) | buona base; da misurare (Core Web Vitals) |
| Misurazione | nessuno strumento (Search Console, statistiche) | non si sa cosa funziona |

## 3. Decisioni da prendere (prima dello sviluppo)

| # | Decisione | Proposta | Motivo |
|---|---|---|---|
| D1 | **Dominio** | un dominio `.com` breve e pronunciabile, coerente col nome (es. `hrplusplus.com`) — scelto il 04/12/2026 al posto del `.it`; consigliato comprare anche il `.it` con lo stesso nome e reindirizzarlo (301) al `.com`, come `www`; email `info@` sul dominio | il dominio è il primo segnale di fiducia e serve per Search Console e certificato |
| D2 | **Nome nei testi** | usare sempre "HR++" **con un complemento descrittivo** nei titoli: "HR++ – presenze, note spese e HR per piccole aziende" | "HR++" da solo non è ricercabile |
| D3 | **Lingua negli indirizzi** | italiano su `/` (lingua principale), inglese su `/en/...`; `hreflang` tra le due versioni | un indirizzo per lingua è l'unico modo perché le due versioni si trovino |
| D4 | **Come rendere leggibili le pagine pubbliche** | **rendering ibrido** di `@angular/ssr` (§4.1.1): `RenderMode.Prerender` per le pagine pubbliche, `RenderMode.Client` per tutto il resto; niente SSR a ogni richiesta | massima resa con il minimo rischio: HTML completo per i motori e i social, area riservata invariata e non indicizzata, nessun server Node in produzione |
| D5 | **Statistiche** | strumento senza cookie e ospitato da noi (Plausible o Umami nel docker compose) | niente banner dei cookie, dati in UE, coerente con l'informativa |
| D6 | **Chi è il pubblico** | due pubblici: **PMI** (titolari, uffici personale) e **consulenti del lavoro / studi** (che portano molte aziende: la gerarchia centro → studio → azienda lo permette) | servono pagine diverse per i due |

## 4. Interventi

### 4.1 Tecnici (il sito deve essere leggibile) — priorità alta

1. **Titolo e descrizione per pagina**: servizio Angular (`SeoService`) che, a ogni cambio di rotta pubblica, imposta
   `title`, `meta description`, `canonical`, Open Graph e Twitter card dai testi it/en (`seo.<pagina>.*`).
2. **Rendering ibrido delle pagine pubbliche** (D4, dettaglio al §4.1.1): build Angular con `@angular/ssr` e modalità per rotta;
   il server consegna HTML già completo per le pagine pubbliche. **Ripiego** se Ionic non collabora: il server .NET riscrive
   titolo, descrizione, canonical e un testo `<noscript>` dell'`index.html` per ogni rotta pubblica.
3. **`robots.txt`**: permette le pagine pubbliche, esclude le aree riservate (`/dashboard`, pagine dell'app, `/api`), indica la sitemap.
4. **`sitemap.xml`** generata dal server: pagine pubbliche nelle due lingue, con `hreflang` e data di aggiornamento
   (per le pagine legali dalla data del documento in `legal-documents.ts`).
5. **404 veri**: le rotte non pubbliche e non dell'app rispondono 404 (con la pagina "non trovata"); `noindex` sulle pagine
   dell'app e sulla registrazione completata.
6. **Lingua** (D3): prefisso `/en`, `lang` corretto nell'HTML fin dal server, `hreflang` reciproci, selettore di lingua che porta
   all'indirizzo dell'altra lingua.
7. **Dati strutturati JSON-LD**: `Organization` (nome, logo, contatti), `SoftwareApplication` (categoria "BusinessApplication",
   sistema "Web, Android, iOS", prezzo del piano Free = 0 e dei piani), `FAQPage` sulla pagina delle domande frequenti,
   `BreadcrumbList` sulle pagine interne.
8. **Immagine di anteprima** (1200×630) per i social, icone e `manifest` già presenti.
9. **Prestazioni**: misura con Lighthouse/PageSpeed delle pagine pubbliche (obiettivo: LCP < 2,5 s, CLS < 0,1); immagini
   in WebP con dimensioni dichiarate; cache lunga dei file con hash (`Cache-Control` in Caddy).

### 4.1.1 Rendering ibrido (`@angular/ssr`)

Un'app Angular "normale" è una SPA: al browser arriva un HTML quasi vuoto e il contenuto lo genera JavaScript. Google lo esegue
in differita e non sempre in modo affidabile; altri crawler, le anteprime dei social (WhatsApp, LinkedIn, Facebook) e molti
assistenti AI spesso non lo eseguono e vedono una pagina vuota. Le possibilità di Angular sono tre:

| Modalità | Come funziona | Quando |
|---|---|---|
| SSR (`RenderMode.Server`) | un server Node genera l'HTML a ogni richiesta, poi l'app si "idrata" nel browser | contenuti che cambiano spesso (schede prodotto, articoli) |
| Prerender / SSG (`RenderMode.Prerender`) | l'HTML delle pagine si genera **alla build** ed è un file statico | pagine che cambiano poco (home, funzionalità, prezzi, pagine legali) |
| Client (`RenderMode.Client`) | come oggi: HTML vuoto, tutto in JavaScript | aree riservate, che non vanno indicizzate |

**Scelta per HR++ (rendering ibrido, modalità per rotta)**

| Rotte | Modalità | Motivo |
|---|---|---|
| `/`, `/features`, `/pricing`, `/legal/*`, `/faq`, pagine per argomento (§4.2), guide; e le stesse sotto `/en` | `RenderMode.Prerender` | cambiano poco: HTML completo alla build, servito da .NET e Caddy come file statici |
| `/login`, `/register`, recupero e cambio password, conferma email | `RenderMode.Client` | non servono nei motori di ricerca (`noindex`) |
| Tutta l'app dopo il login (dashboard, presenze, note spese, …) | `RenderMode.Client` | area riservata: resta esattamente com'è oggi |

**Niente SSR a ogni richiesta**: oggi le pagine le serve il server .NET nel container, senza Node. Il prerender produce file
HTML che .NET e Caddy servono già; l'SSR richiederebbe un server Node in più nel docker compose (da gestire, aggiornare e
proteggere) senza vantaggi, perché le pagine pubbliche non cambiano a ogni richiesta. Si rigenerano a ogni pubblicazione.

**Da verificare prima di estendere a tutte le pagine** (prova su `/features`):

| # | Verifica | Perché |
|---|---|---|
| V1 | Componenti **Ionic** nel rendering lato server e nell'idratazione | non tutti si comportano bene fuori dal browser; se non vanno: ripiego (§4.1 punto 2) |
| V2 | Aggancio di `@angular/ssr` all'app che parte da un **`AppModule`** con le rotte costruite dai servizi dei rami (`route-infrastructure.service.ts` e simili) | le modalità per rotta presuppongono un elenco di rotte noto alla build: può servire un piccolo adattamento (elenco delle rotte pubbliche in un file) |
| V3 | Codice che usa il **browser** durante l'avvio: `localStorage`, `window`, `document` (tema, lingua, token, offline, tracker del monitoraggio, service worker) | durante il prerender non esistono: vanno protetti (`isPlatformBrowser`, `afterNextRender`) |
| V4 | **Lingua**: un indirizzo per lingua (`/` e `/en/...`, D3) | altrimenti si prerenderizza una lingua sola |
| V5 | Testi dei **segnaposto** (nome del promotore, limiti del piano Free) letti dal server al volo | nel prerender vanno letti alla build o lasciati al browser senza rompere la pagina |
| V6 | Build nel **Dockerfile** (stadio `web`): tempo e dimensione con il prerender | la build gia' oggi è la parte più lunga della pubblicazione |

**Esito della prova su `/features` (04/12/2026)** — riuscita, si può estendere:

| # | Esito |
|---|---|
| V1 | ok: l'HTML generato contiene menu, testi e piè di pagina; nel browser l'app riparte e sostituisce la pagina (senza idratazione: più semplice e sicuro con Ionic), un solo albero, navigazione e titoli corretti. Unico segno: in console l'avviso innocuo di `ion-menu` ("Must have a content element"), dovuto all'elemento generato che Ionic attiva un attimo prima della sostituzione |
| V2 | ok: le rotte dei servizi dei rami sono note alla build (`app-routing.module.ts`); modalità per rotta in `src/app/app.routes.server.ts` |
| V3 | sistemato: `IS_BROWSER` e `matchMediaSafe` (`platform.ts`) nei servizi avviati da AppComponent (lingua, tema, menu, SignalR, righe a scorrimento, aggiornamenti, monitoraggio, voce, interfaccia) e nel widget dell'assistente; nel browser nulla cambia |
| V4 | da fare con F2: oggi si genera solo l'italiano (lingua di riferimento) |
| V5 | ok per `/features`: i testi vengono dalle traduzioni, lette dal disco alla build (`src/app/i18n.server-loader.ts`); i segnaposto letti dal server restano al browser |
| V6 | ok: build di produzione con prerender ~55 s contro ~75 s senza (nessun costo apprezzabile); l'uscita resta statica (`outputMode: static`), nessun server Node |

Lato server: `/features` → `features/index.html` (file generato), tutto il resto → `index.csr.html` (pagina vuota del client,
che sostituisce `index.html`); service worker con `index: /index.csr.html`. Canonical, Open Graph e JSON-LD nelle pagine generate:
alla build il dominio non si conosce, quindi c'è un segnaposto (`SEO_ORIGINE_PRERENDER`) che il server sostituisce quando consegna
la pagina con `App:PublicUrl` (o l'indirizzo della richiesta): il dominio si imposta solo nel `.env` del server, senza ricompilare.
**Estensione a tutta la vetrina (04/12/2026)**: `/home`, `/features`, `/pricing`, `/about`, `/contact`, `/legal` e i 15 documenti
`/legal/<id>` (21 pagine). `/` resta Client (reindirizza a login o home in base al browser): la pagina ufficiale della home è `/home`
(canonical e sitemap). Nel prerender le chiamate HTTP passano da `src/app/prerender-http-backend.ts`: `assets/` dal disco
(traduzioni e testi legali), API in errore immediato (nessun dialog, nessuna attesa). Limiti noti: il listino della pagina prezzi lo carica
il browser; nei documenti legali i dati letti dal server (promotore, email, limiti del Free) nella pagina generata sono "in corso di
definizione" e li completa il browser (possibile miglioria: sostituirli lato server come l'indirizzo pubblico). Ogni ramo si pubblica anche
da solo: la build con il prerender va provata su ogni ramo (Infrastructure, moduli, AllFunction).
Dopo il merge serve `npm install` nella checkout (nuovi pacchetti `@angular/ssr` e `@angular/platform-server`).

### 4.2 Contenuti (rispondere a ciò che si cerca) — priorità alta

| Pagina nuova | Ricerche a cui risponde (esempi) |
|---|---|
| `/rilevazione-presenze` | software rilevazione presenze, app timbrature smartphone, timbratura con QR code / geolocalizzazione |
| `/note-spese` | app note spese, gestione rimborsi spese dipendenti, foto scontrino nota spese (lettura automatica) |
| `/documenti-dipendenti` | archivio documenti dipendenti, consegna cedolini online, firma presa visione |
| `/gestione-hr` | software gestione personale PMI, scheda dipendente, formazione e scadenze |
| `/per-consulenti-del-lavoro` | software per consulenti del lavoro, export presenze per paghe, gestione clienti dello studio |
| `/assistente-ai` | gestionale con assistente AI, comandi vocali presenze, integrazione Claude / ChatGPT (MCP) |
| `/prezzi` (oggi `/pricing`) | prezzo software presenze, piano gratuito |
| `/faq` (oggi `/legal/faq`) | domande pratiche (offline, GDPR, export paghe, app installabile) |
| `/alternativa-a-...` | confronti onesti con i concorrenti più cercati (base: `ANALISI_INFRASTRUCTURE_CONFRONTO_BIZNEO.md`) |
| `/guide/...` | guide brevi tratte dai manuali già scritti (`Manuals/*.md`): "come impostare i turni", "come esportare per le paghe" |

Regole: un argomento per pagina, titolo e primo paragrafo con le parole che la gente usa, schermate reali, domande
frequenti in fondo, invito alla registrazione gratuita; testi it ed en. Aggiornare le pagine quando arrivano funzioni nuove
(es. lettura degli scontrini).

### 4.3 Fuori dal sito — priorità media

1. **Google Search Console** e **Bing Webmaster Tools**: verifica del dominio, invio della sitemap, controllo errori.
2. **Profilo dell'azienda** (Google Business Profile) del promotore, se ha una sede.
3. **Directory di software** con recensioni: Capterra / GetApp / Software Advice (stesso gruppo), G2, Trustpilot; schede
   complete con schermate e il piano gratuito; chiedere recensioni ai primi utenti della beta.
4. **Rete dei centri e degli studi** (D6): materiale pronto (testo, logo, link) per i siti dei rivenditori e degli studi
   che usano HR++: ogni collegamento da un sito di settore vale molto.
5. **LinkedIn** (pagina aziendale e post con brevi video delle funzioni), gruppi di consulenti del lavoro, comunicato di lancio.
6. **Modelli AI** (ChatGPT, Claude, Gemini, Perplexity) che rispondono a "che software uso per le presenze?": pagine
   leggibili senza JavaScript (§4.1), testi chiari e dati strutturati aiutano anche qui; `llms.txt` facoltativo.

### 4.4 Misurazione — priorità media

- Statistiche senza cookie (D5) sulle pagine pubbliche: visite per pagina, provenienza, conversione verso `/register`.
- Search Console: ricerche che portano al sito, posizione media, pagine con errori.
- Obiettivi trimestrali: pagine indicizzate, visite organiche, registrazioni da ricerca.

### 4.5 App installabile e negozi (facoltativo, più avanti)

Se l'app sarà pubblicata su Google Play / App Store (Capacitor è già nel progetto): scheda con nome e descrizione
ottimizzati, schermate, video; il sito collega i negozi e viceversa.

## 5. Ordine dei lavori

| Fase | Contenuto | Stima |
|---|---|---|
| F0 | Decisioni D1–D6; acquisto del dominio; Search Console e Bing | — |
| F1 | Titolo/descrizione/OG per pagina, `robots.txt`, `sitemap.xml`, 404 veri, canonical, JSON-LD, immagine di anteprima | M |
| F2 | Lingua negli indirizzi (`/en`) e `hreflang` | M |
| F3 | Rendering ibrido: prova su `/features` (V1–V6), poi Prerender di tutte le pagine pubbliche e Client per il resto (o ripiego lato server) | M-G |
| F4 | Pagine per argomento e per i consulenti, FAQ, guide | G (testi) |
| F5 | Statistiche senza cookie, directory e recensioni, materiale per i centri, LinkedIn | M |

## 6. Rischi

- **Rendering ibrido e Ionic / struttura dell'app**: i componenti Ionic e l'avvio con `AppModule` e rotte dei rami possono non adattarsi subito → prova su una pagina (V1–V6), poi estensione; c'e' il ripiego lato server.
- **Codice che usa il browser all'avvio** (V3): senza protezioni il prerender si ferma con un errore alla build.
- **Indicizzazione di aree riservate**: evitarla con `robots.txt`, `noindex` e 404 veri.
- **Contenuti scarsi o copiati**: penalizzano; meglio poche pagine utili e originali.
- **Promesse nei testi** (prezzi, AI, GDPR): devono restare allineate alle pagine legali e ai piani reali.
- **Nome poco ricercabile** (D2): senza complemento descrittivo il sito non emerge.

## 7. Checklist

- [x] 1. Decisioni D1–D6 confermate (dominio, nome nei testi, lingua negli indirizzi, prerender, statistiche, pubblici) — 04/12/2026
- [ ] 2. Dominio acquistato, `App:PublicUrl`, certificato HTTPS, reindirizzamenti delle varianti — pronto lato server: `APP_REDIRECT_DOMAINS` (Caddy, 301 di `www` e `.it` su `APP_DOMAIN`, provato con `caddy adapt`); restano acquisto del `.com` (e del `.it`), record DNS A di `@` e `www`, `APP_DOMAIN`/`APP_PUBLIC_URL` nel `.env` del server
- [ ] 3. Google Search Console e Bing Webmaster Tools verificati
- [x] 4. `SeoService`: titolo, descrizione, canonical, Open Graph e Twitter card per ogni pagina pubblica (it/en) — F1: `seo.service.ts`, testi in `seo.*`; pagine in `SEO_PAGINE_PUBBLICHE` e `/legal/<id>`
- [ ] 5. `robots.txt` e `sitemap.xml` (generata dal server, con `hreflang`) — F1 fatto senza `hreflang` (`Utility/SeoEndpoint.cs`, `Seo:Indexable` = false negli ambienti di prova); `hreflang` con il punto 9
- [ ] 6. 404 veri per le pagine inesistenti; `noindex` sulle pagine dell'app — F1: `noindex, nofollow` su tutte le rotte non pubbliche (anche le sconosciute); il 404 vero arriva con il prerender (punto 10b)
- [ ] 7. Dati strutturati JSON-LD (Organization, SoftwareApplication, FAQPage, BreadcrumbList) — F1: Organization e SoftwareApplication; FAQPage con il punto 12
- [ ] 8. Immagine di anteprima per i social — F1: provvisoria `assets/icon/icon-512.png`; manca l'immagine 1200×630
- [ ] 9. Lingua negli indirizzi (`/en/...`), `lang` dal server, `hreflang`
- [x] 10. Rendering ibrido (`@angular/ssr`): prova su `/features` con le verifiche V1–V6 — 04/12/2026, esito in §4.1.1 (V4 con F2)
- [ ] 10b. Prerender di tutte le pagine pubbliche (it/en), `RenderMode.Client` per login e area riservata; oppure ripiego lato server — italiano fatto il 04/12/2026 (21 pagine della vetrina e legali, §4.1.1); inglese con F2
- [ ] 11. Pagine per argomento (§4.2) e pagina per i consulenti del lavoro, it/en
- [ ] 12. FAQ pubblica con dati strutturati; guide dai manuali
- [ ] 13. Misura Core Web Vitals e correzioni (immagini, cache in Caddy)
- [ ] 14. Statistiche senza cookie nel docker compose e informativa aggiornata
- [ ] 15. Schede su Capterra/GetApp, G2, Trustpilot; recensioni dei primi utenti
- [ ] 16. Materiale per i siti di centri e studi; pagina LinkedIn e comunicato di lancio
- [ ] 17. Revisione trimestrale dei risultati (Search Console, statistiche, registrazioni)
