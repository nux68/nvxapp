# Dashboard: posizione e dimensione di widget e collegamenti — analisi

Ramo **Infrastructure**. Estende `ANALISI_INFRASTRUCTURE_WIDGET.md` (catalogo dei widget, configurazione nelle pagine
dei ruoli, disposizione in righe di `widget-layout.ts`).

---

## 1. Obiettivo

L'utente sceglie, per la propria dashboard:

- la **posizione** di widget e collegamenti alle voci di menu, **anche sulla stessa riga** (non si va piu' a capo al cambio di tipo);
- la **taglia** dei widget: **XS, S, M, L** (2, 4, 6, 12 colonne);
- i **collegamenti** riempiono tutta la riga, a larghezze uguali (anche piu' collegamenti su una riga sola).

Si sceglie **direttamente sulla dashboard**, in una **modalita' modifica** aperta da "Personalizza", oppure nella pagina
delle Preferenze (che resta per aggiungere widget e voci di menu).

## 2. Decisioni

| # | Decisione | Motivo |
|---|---|---|
| D1 | **Niente posizionamento libero** (colonna/riga scelte a mano): la disposizione resta automatica, nell'ordine scelto | sul telefono la griglia e' una colonna sola; i widget hanno altezze variabili (buchi e sovrapposizioni); niente librerie di griglia esterne |
| D2 | La dimensione dice **quanto spazio vuole il widget sul PC**; tablet e telefono la riducono da soli (regole di oggi) | una sola disposizione per tutti gli schermi |
| D3 | **Tutte le taglie per tutti i widget** (XS, S, M, L), tranne il widget "in cima" (fisso, L) | richiesta dell'utente; il campo `sizes` per limitarle e' stato tolto |
| D3b | Tablet e telefono: **al massimo 2 per riga**: XS e S a meta' riga, **M e L a tutta la riga** | sotto i 992 px 2 e 4 colonne non sono leggibili; M a tutta riga su richiesta dell'utente |
| D4 | "Chiedi all'assistente" (con il saluto) resta **Grande, in cima, non spostabile e non ridimensionabile** | gia' deciso (widget `inCima`) |
| D5 | Spostamento con **frecce** (prima / dopo); il trascinamento e' un passo successivo | funziona allo stesso modo con mouse, dito e tastiera; nessuna libreria nuova |
| D6 | Salvataggio **compatibile**: l'elenco resta di stringhe; la dimensione scelta si aggiunge alla chiave come `chiave@dimensione` (es. `infrastructure.requests@medium`) solo se diversa da quella predefinita | nessuna migration, i salvataggi vecchi restano validi |
| D7 | La modifica si conferma con **Salva**; **Annulla** torna alla dashboard salvata | come le altre pagine |

## 3. Disposizione (regole, invariate)

Dashboard larga al massimo 1180 px, 12 colonne: **XS** 2 (un sesto), **S** 4 (un terzo), **M** 6 (meta'), **L** 12 (tutta la riga).

1. I widget riempiono le righe nell'ordine; quello che non ci sta va a capo.
2. Riga incompleta con piu' widget: si allargano in proporzione (es. Piccolo + Medio = 40% e 60%).
3. Widget da solo nella riga: largo almeno meta', centrato.
4. Tablet e telefono (< 992 px): al massimo 2 per riga: XS e S a meta' riga, M e L a tutta la riga. Le righe del PC qui non contano:
   tutti gli elementi scorrono in un'unica griglia (es. il terzo S di una riga e il primo S della successiva si affiancano).

| Taglie scelte | PC | Tablet e telefono |
|---|---|---|
| XS x 6 | 6 da un sesto | 3 righe da 2 |
| S, S, S | 3 da un terzo | 2 da meta', poi 1 da meta' centrato |
| M, M | meta' e meta' | uguale |
| S, M | 40% e 60% (riga allargata) | meta' e meta' |
| XS, XS, M | 2 da un sesto e uno da meta' | 2 da meta', poi 1 da meta' centrato |
| L | tutta la riga | tutta la riga |

## 4. Collegamenti: taglie come i widget

**Aggiornamento**: anche i collegamenti hanno le taglie **XS, S, M, L** (predefinita **XS**) e si dispongono con le stesse
regole dei widget (righe da 12 colonne, incomplete allargate o centrate; tablet e telefono al massimo 2 per riga, L a tutta
la riga). Sostituisce il riempimento automatico e la scelta "Riga intera (telefono)" descritti sotto (un vecchio
`menu.<voce>@large` diventa L). Si salva come `menu.<voce>@<taglia>` solo se diversa da XS.

### Prima versione (sostituita)

I collegamenti di un gruppo (elementi consecutivi dello stesso tipo) si allargano a larghezze uguali fino a riempire la riga,
con una larghezza minima: quando non ci stanno vanno a capo e anche l'ultima riga si riempie.

| Collegamenti | PC (min 140 px) | Telefono (min 96 px, icona sopra il testo) |
|---|---|---|
| 2 | meta' e meta' | 2 su una riga |
| 3 | un terzo ciascuno | 3 su una riga |
| 5 | un quinto ciascuno | 3 + 2 |
| 9 | 6 + 3 (riempite) | 3 + 3 + 3 |

Titoli lunghi: vanno a capo nel collegamento, non si tagliano.

**Riga intera sul telefono**: ogni collegamento puo' essere impostato a "Riga intera (telefono)": sul telefono occupa
tutta la riga, con l'icona accanto al testo; sul PC resta affiancato agli altri. Si salva come `menu.<voce>@large`.

## 5. Modalita' modifica sulla dashboard

- "Personalizza" apre la modalita' modifica (prima apriva la pagina delle Preferenze).
- Su ogni widget e collegamento: **sposta prima**, **sposta dopo**, **togli**; sui widget anche la **dimensione**
  (solo le dimensioni ammesse; nascosta se ce n'e' una sola).
- Barra in alto: **Salva**, **Annulla**, **Aggiungi…** (apre la pagina delle Preferenze, dove si aggiungono widget e voci di menu).
- Le stesse scelte (ordine e dimensione) sono anche nella pagina delle Preferenze.

## 6. Componenti

| Dove | Cosa |
|---|---|
| Server `UserDashboardService` | accetta `chiave@xsmall|small|medium|large`; i doppioni si controllano sulla chiave |
| Client `widget.model.ts` | `WidgetSize`: xsmall, small, medium, large |
| Client `widget.service.ts` | lettura/scrittura di `chiave@dimensione`; `ElementoDashboard.size`; i blocchi usano la dimensione scelta |
| Client `widget-layout.ts` | disposizione con la dimensione scelta (non piu' quella fissa del widget) |
| Client `dashboard-page` | modalita' modifica, collegamenti che riempiono la riga |
| Client `widget-config` | scelta della dimensione nell'elenco "Nella dashboard" |

## 6b. Dashboard dei ruoli senza azienda (03/12/2026)

SuperUser, PowerAdmin, Admin, centri (DealerPowerAdmin, DealerAdmin) e studi (FinancialAdvisorPowerAdmin,
FinancialAdvisorAdmin) personalizzano la dashboard come aziende e utenti: "Personalizza" sulla dashboard e, con "Aggiungi…", la **pagina
dedicata** `/dashboardconfig` ("Personalizza la dashboard"). La personalizzazione della dashboard e le configurazioni dei
ruoli (es. la Configurazione di base del SuperUser) sono cose distinte e restano in pagine separate (richiesta dell'utente).
- La loro dashboard e' **personale** (migration `UserDashboardNoCompany`); dal §6c vale per tutti i ruoli.
- I ruoli d'azienda hanno la precedenza: chi e' anche utente di un'azienda configura la dashboard di quell'azienda.
- Widget disponibili: quelli senza limiti di ruolo (es. "Chiedi all'assistente"); i widget dei dati d'azienda restano
  ai ruoli d'azienda. Collegamenti: tutte le voci del proprio menu.

## 6c. Una dashboard per utente (03/12/2026)

Richiesta dell'utente: anche per le aziende la personalizzazione e' legata **solo all'utente**. Una sola dashboard per
utente, per tutti i ruoli: chi lavora in piu' aziende ritrova la stessa dashboard in ognuna; i widget mostrano i dati
dell'azienda in cui sta lavorando. Tolta la colonna `UserDashboard.IdCompany` (indice univoco su `IdAspNetUsers`);
la migration `UserDashboardPerUser` tiene, per chi ne aveva piu' d'una, la dashboard modificata piu' di recente.
Le pagine restano: ruoli d'azienda dalla pagina del ruolo (Preferenze), gli altri da `/dashboardconfig`.

## 7. Checklist

- [x] 1. Analisi (questo documento)
- [x] 2. Server: chiavi `chiave@dimensione` accettate, doppioni controllati sulla chiave
- [x] 3. Client: dimensioni ammesse nella definizione del widget (`sizes`), dichiarate per i widget delle funzioni base
- [x] 4. Client: lettura e salvataggio della dimensione scelta (compatibile con i salvataggi vecchi)
- [x] 5. Client: disposizione con la dimensione scelta
- [x] 6. Collegamenti che riempiono la riga (PC e telefono)
- [x] 7. Modalita' modifica sulla dashboard: sposta, togli, dimensione, Salva / Annulla / Aggiungi
- [x] 8. Pagina delle Preferenze: scelta della dimensione nell'elenco "Nella dashboard"
- [x] 9. Testi it/en
- [x] 13. Collegamenti: scelta "Riga intera (telefono)" in modalita' modifica e nelle Preferenze
- [x] 10. Taglie XS, S, M, L (2/4/6/12 colonne) per tutti i widget, al massimo 2 per riga su tablet e telefono
- [x] 14. Collegamenti: taglie XS/S/M/L e stesse regole di disposizione dei widget
- [x] 15. Widget e collegamenti sulla stessa riga: un unico blocco disposto con le taglie (il widget "in cima" resta da solo)
- [x] 16. Personalizzazione anche per SuperUser, Admin, centri e studi (dashboard personale senza azienda)
- [x] 17. Una sola dashboard per utente anche per le aziende (non dipende piu' dall'azienda)
- [x] 18. Tablet e telefono: griglia unica di 2 per riga, indipendente dalle righe del PC (due S di righe diverse si affiancano)
- [ ] 11. Trascinamento (drag and drop) in modalita' modifica, in aggiunta alle frecce
- [ ] 12. Prova sul telefono reale
