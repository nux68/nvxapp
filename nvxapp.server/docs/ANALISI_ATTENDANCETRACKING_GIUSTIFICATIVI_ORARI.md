# ANALISI_ATTENDANCETRACKING_GIUSTIFICATIVI_ORARI

Giustificativi a ore con ora di inizio ("dalle") e timbrature mancanti che ne tengono conto.

## 1. Problema

Il cartellino genera le timbrature mancanti (`TimeSheet_EngineService.GeneraTimbratureMancanti`) solo dall'orario del giorno
(coppie `Par_OrarioIntervalloHH`, ancore di `GestionePresenzeSequenza.Ancore`) e ignorava i giustificativi a ore.
Esempio: orario 9-13 / 14-18, permesso di 1 ora: si generavano 9, 13, 14, 18 (8 ore lavorate piu' 1 ora di permesso, la giornata non tornava).

`Dip_GG_Giustificativi` aveva gia' `InputType`, `Hours` e `From` ("dalle"), ma nessuna pagina chiedeva `From`.

## 2. Regola

Un giustificativo **a ore** occupa l'intervallo `[From, From + Hours]` del giorno. Il lavoro atteso dell'orario perde quegli intervalli:
le timbrature generate stanno sui bordi dei pezzi di lavoro rimasti, cosi' ore lavorate piu' giustificativo fanno tornare la giornata.

Orario 9-13 / 14-18:

| Giustificativo | Timbrature generate |
|---|---|
| nessuno | 09:00, 13:00, 14:00, 18:00 |
| 09:00 per 1 h | 10:00, 13:00, 14:00, 18:00 |
| 17:00 per 1 h | 09:00, 13:00, 14:00, 17:00 |
| 11:00 per 1 h | 09:00, 11:00, 12:00, 13:00, 14:00, 18:00 |
| 12:30 per 2 h (copre la pausa) | 09:00, 12:30, 14:30, 18:00 |
| 09:00 per 4 h (tutta la mattina) | 14:00, 18:00 |

### 2.1 Quali giustificativi hanno un intervallo

Stesso criterio del calcolo delle ore (`GeneraCausali`): giustificativi `Diretta` o `Approvata`, non `ToBeDeleted`, e inoltre
`InputType = Manual` con `Hours > 0` e `From` valorizzato, `Par_Giustificativi.Tipo` diverso da `Importo`, non
`AutorizzaStraordinario`, non `AnnullaPausa`, `Segno = Down` (tolgono ore).

Restano fuori, senza intervallo: giornata intera (`AllDay`), a importo, `IntegrateDay` (generato dal motore per far quadrare la giornata),
un giustificativo a ore senza `From` (dato precedente: non viene collocato, nessun errore) e le richieste ancora in attesa.

### 2.2 Obbligatorieta' dell'ora di inizio

Per un giustificativo non a giornata intera, non a importo, non autorizzazione alle ore in piu' e non "pausa non fruita" l'ora di inizio e' obbligatoria dove si inserisce:

- richiesta del dipendente (corpo della richiesta: `From` "HH:mm"), validata anche dal server all'invio;
- inserimento e modifica diretti dell'HR (dialog del giustificativo; `Dip_GG_GiustificativiService.Put` valida le chiamate non interne);
- assistente AI: slot `startTime` ("dalle", HH:mm) in `RegisterJustification`, `RegisterJustificationPeriod` e `RequestLeave`; se manca l'handler lo chiede.

L'intervallo e' lo stesso in tutti i giorni del periodo richiesto. Giornata intera e importo azzerano `From`.
Messaggio server: `GiustificativoDalleObbligatorio`; chat: `ChatJustificationStartMissing`.

## 3. Calcolo

- `GestionePresenzeSequenza.SottraiIntervalli(ancore, intervalli)`: funzione pura. I pezzi di lavoro sono le coppie (entrata, uscita)
  consecutive delle ancore; ogni intervallo del giustificativo viene tolto (intervalli uniti se si sovrappongono). I bordi che coincidono con
  un'ancora originale la riusano (con i suoi limiti di riconoscimento e l'arrotondamento), i bordi nuovi sono ancore a tolleranza zero
  (solo l'ora esatta) con l'arrotondamento del bordo sostituito. Se le ancore non alternano entrata/uscita, o nessun intervallo tocca il
  lavoro atteso, restituisce le ancore originali.
- `TimeSheet_EngineService.AncoreDelGiorno` raccoglie gli intervalli dei giustificativi del giorno (§2.1) e restituisce le ancore al netto
  e le ancore facoltative. E' usata da `GeneraTimbratureMancanti` e da `AssegnaVersoTimbrature`, cosi' la sequenza generata (e quella
  timbrata dal dipendente al netto del permesso) si interpreta con le stesse ancore.
- Le timbrature gia' presenti si rispettano: `Interpreta` abbina quelle esistenti alle ancore ricalcolate e si completano solo le vuote.
- Pausa automatica (`ANALISI_ATTENDANCETRACKING_PAUSE.md` 6.3): le ancore facoltative restano solo tra due ancore originali.
  Lo stacco creato da un giustificativo non e' una pausa e le sue timbrature si generano.
- Il calcolo di ore lavorate e causali non cambia.

## 4. Limiti noti

- `GestionePresenzeAnomalie` (anomalie del cartellino) usa ancora le ancore dell'orario, senza sottrarre i giustificativi.
- Un giustificativo a ore con segno neutro o positivo, o ancora senza `From`, non viene collocato.
- Un intervallo che supera la mezzanotte non e' gestito dal client (la richiesta mostra l'ora fine modulo 24 ore).

## 5. Checklist

- [x] Campo "Dalle" nella richiesta del dipendente (`request-justification-user-page`), con intervallo risultante, obbligatorio
- [x] `From` nel corpo della richiesta (server e client) e nei giustificativi creati alla richiesta
- [x] Validazione server della richiesta a ore senza `From` (messaggio localizzato it/en)
- [x] Dialog HR del giustificativo: campo "Dalle" obbligatorio; validazione anche in `Dip_GG_GiustificativiService.Put`
- [x] Assistente AI: slot `startTime` in `RegisterJustification`, `RegisterJustificationPeriod`, `RequestLeave`; richiesta se manca
- [x] Funzione pura `GestionePresenzeSequenza.SottraiIntervalli`
- [x] `GeneraTimbratureMancanti` e `AssegnaVersoTimbrature` con le ancore al netto dei giustificativi
- [x] Prova dei casi del §2 con un programma console temporaneo (fuori dal repository)
- [x] Traduzioni it/en
- [x] Build server e client
- [ ] Prova nel browser (richiesta, dialog HR, chat) e con dati reali
- [ ] Anomalie del cartellino al netto dei giustificativi (`GestionePresenzeAnomalie`)
