# Dashboard: posizione e dimensione di widget e collegamenti — analisi

Ramo **Infrastructure**. Estende `ANALISI_INFRASTRUCTURE_WIDGET.md` (catalogo dei widget, configurazione nelle pagine
dei ruoli, disposizione in righe di `widget-layout.ts`).

---

## 1. Obiettivo

L'utente sceglie, per la propria dashboard:

- la **posizione** di widget e collegamenti alle voci di menu (gia' mescolabili: ogni cambio di tipo va a capo);
- la **dimensione** dei widget (Piccolo, Medio, Grande);
- i **collegamenti** riempiono tutta la riga, a larghezze uguali (anche piu' collegamenti su una riga sola).

Si sceglie **direttamente sulla dashboard**, in una **modalita' modifica** aperta da "Personalizza", oppure nella pagina
delle Preferenze (che resta per aggiungere widget e voci di menu).

## 2. Decisioni

| # | Decisione | Motivo |
|---|---|---|
| D1 | **Niente posizionamento libero** (colonna/riga scelte a mano): la disposizione resta automatica, nell'ordine scelto | sul telefono la griglia e' una colonna sola; i widget hanno altezze variabili (buchi e sovrapposizioni); niente librerie di griglia esterne |
| D2 | La dimensione dice **quanto spazio vuole il widget sul PC**; tablet e telefono la riducono da soli (regole di oggi) | una sola disposizione per tutti gli schermi |
| D3 | Ogni widget dichiara le **dimensioni ammesse** (`sizes`); senza dichiarazione: tutte | evita widget illeggibili (es. un grafico Piccolo) |
| D3b | **Grande** e' sempre tra le dimensioni ammesse (tranne il widget "in cima", fisso) | richiesta dell'utente: ogni widget si puo' portare a tutta la riga |
| D4 | "Chiedi all'assistente" (con il saluto) resta **Grande, in cima, non spostabile e non ridimensionabile** | gia' deciso (widget `inCima`) |
| D5 | Spostamento con **frecce** (prima / dopo); il trascinamento e' un passo successivo | funziona allo stesso modo con mouse, dito e tastiera; nessuna libreria nuova |
| D6 | Salvataggio **compatibile**: l'elenco resta di stringhe; la dimensione scelta si aggiunge alla chiave come `chiave@dimensione` (es. `infrastructure.requests@medium`) solo se diversa da quella predefinita | nessuna migration, i salvataggi vecchi restano validi |
| D7 | La modifica si conferma con **Salva**; **Annulla** torna alla dashboard salvata | come le altre pagine |

## 3. Disposizione (regole, invariate)

Dashboard larga al massimo 1180 px, 12 colonne: **Piccolo** 4 (un terzo), **Medio** 6 (meta'), **Grande** 12 (tutta la riga).

1. I widget riempiono le righe nell'ordine; quello che non ci sta va a capo.
2. Riga incompleta con piu' widget: si allargano in proporzione (es. Piccolo + Medio = 40% e 60%).
3. Widget da solo nella riga: largo almeno meta', centrato.
4. Tablet (768–991 px): nessun widget sotto meta' riga. Telefono (< 768 px): un widget per riga.

| Dimensioni scelte | PC | Tablet | Telefono |
|---|---|---|---|
| Piccolo, Piccolo, Piccolo | 3 da un terzo | 2 da meta', poi 1 da meta' centrato | 3 righe |
| Medio, Medio | meta' e meta' | uguale | 2 righe |
| Piccolo, Medio | 40% e 60% | 2 righe | 2 righe |
| Medio, Medio, Piccolo | meta' e meta'; il Piccolo da solo, meta' e centrato | uguale | 3 righe |

## 4. Collegamenti che riempiono la riga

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
| Server `UserDashboardService` | accetta `chiave@small|medium|large`; i doppioni si controllano sulla chiave |
| Client `widget.model.ts` | `sizes?: WidgetSize[]` (dimensioni ammesse) |
| Client `widget.service.ts` | lettura/scrittura di `chiave@dimensione`; `ElementoDashboard.size`; i blocchi usano la dimensione scelta |
| Client `widget-layout.ts` | disposizione con la dimensione scelta (non piu' quella fissa del widget) |
| Client `dashboard-page` | modalita' modifica, collegamenti che riempiono la riga |
| Client `widget-config` | scelta della dimensione nell'elenco "Nella dashboard" |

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
- [ ] 10. Dimensioni ammesse per i widget degli applicativi (rami Presenze, Documentale, CRM, Risorse Umane, Compliance, Assets): oggi valgono tutte
- [ ] 11. Trascinamento (drag and drop) in modalita' modifica, in aggiunta alle frecce
- [ ] 12. Prova sul telefono reale
