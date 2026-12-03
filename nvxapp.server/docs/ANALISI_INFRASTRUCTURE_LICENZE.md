# Analisi – Gestione attivazione e pagamento delle licenze

Branch: **Infrastructure_Dev** (funzione base: entità, risoluzione listino, abbonamenti, gateway di pagamento e l'aggancio all'attivazione applicativi stanno nell'infrastruttura, poi si mergiano verso gli altri rami).
Le tabelle, il contesto `public` e il legame con `CompanyApplication`/`FinancialAdvisorApplication` sono lavoro di Infrastructure_Dev e vanno fatti *prima* che i singoli rami aggancino l'inibizione delle proprie funzioni (§8).

Stato: **Fasi 0, 1 e 2 implementate il 09/11/2026 (modello dati, listini, sottoscrizione e rinnovo con il gateway di debug), insieme a `ILicenseGuard` e al limite utenti: vedi §15. Mancano i pagamenti reali (Fase 3), l'inibizione delle singole funzioni (Fase 4) e la registrazione per tipo di soggetto (Fase 5). Decise (09/11/2026) la propagazione delle licenze dello studio alle aziende (§4.3) e i tre livelli fissi di licenza Free/Standard/Pro con limite utenti parametrico 10/50/illimitati e i metodi vero/falso sul livello e sul limite (§5, §5.1, §8.1); gli altri punti di §13 sono aperti.** Documento da rivedere con l'utente ai punti aperti (§13) prima di cominciare. Le scelte segnate "proposta" sono indicazioni di partenza, non decisioni.

> Data: 06/11/2026. Le funzioni da inibire a licenza scaduta (punto 9 della richiesta) **non sono ancora pianificate**: qui si predispone solo il "gancio", non il comportamento di ogni funzione.

---

## 1. Situazione di partenza (cosa c'è già)

Il sistema di licenze non parte da zero: si innesta su strutture esistenti. Capire queste è metà del lavoro.

### 1.1 Gerarchia dei soggetti

Quattro livelli annidati (`AccountService.UserLoad`, risale la catena e popola il token JWT):

```
Dealer (centro / rivenditore)
  └─ FinancialAdvisor (studio / consulente)
       └─ Company (azienda)
            └─ User (dipendente)
```

Entità in `nvxapp.server.data/Entities/Public/`: `Company.IdFinancialAdvisor`, `FinancialAdvisor.IdDealer`, `Dealer` radice. Ruoli in `ApplicationRole.RoleCode`:
`User=0`, `CompanyAdmin=10`, `CompanyPowerAdmin=11`, `FinancialAdvisorAdmin=100`, `FinancialAdvisorPowerAdmin=101`, `DealerAdmin=1000`, `DealerPowerAdmin=1001`, `Admin=10000`, `PowerAdmin=10001`, `SuperUser=100000`.

### 1.2 Attivazione degli applicativi (il cardine)

- Enum `ApplicationType`: `Common=0` (dati condivisi, **non** attivabile, schema sempre presente), `Moke=1`, `AttendanceTracking=2` (Presenze), `Crm=3`, `DocumentManagement=4` (Documentale).
- `CompanyApplication` (una riga per azienda/applicativo): `Active`, `ActivationDate`, `DeactivationDate`. In multi-tenant l'attivazione crea/migra lo schema `tenant_<IdCompany>_<IdApp>`; la disattivazione **blocca solo l'accesso**, schema e dati restano.
- `FinancialAdvisorApplication`: gemella per gli applicativi "lato studio" (non crea schemi, abilita le funzioni dello studio). Un'azienda può avere un applicativo attivo anche se il suo studio non lo ha.
- **Chi attiva/disattiva**: solo **SuperUser** (anche mentre impersona) o **DealerPowerAdmin del centro** del soggetto (`ApplicationActivationAuthorizer`). Né lo studio né l'azienda attivano i propri applicativi.
- **Verifica "funzione attiva"**:
  - backend: `ICompanyApplicationRepository.ActiveApplications(idCompany)`, caricata in `UserLoad` nel token;
  - frontend: `AuthService.hasApplication(app)` / `hasFinancialAdvisorApplication(app)` (`auth.service.ts`), alimentate da `UserLoad`; il menu mostra le voci di un ramo solo se l'app è attiva (`main-menu.service.ts`, `forApplication`).

> Oggi l'attivazione è un **interruttore manuale** di SuperUser/Dealer, senza alcun legame con un pagamento o una scadenza. La licenza è esattamente il pezzo mancante: **cosa** rende lecito accendere quell'interruttore e **per quanto tempo**.

### 1.3 Precedente utile: i piani dello storage

Esiste già un concetto di "piano a quota" per lo spazio documentale: `StoragePlan` + `CompanyStorage`/`CompanyStorageHistory`, pagine `/storageplanlist` (SuperUser) e `/companystoragelist`, servizio `StorageQuotaService` (riga `CompanyStorage` creata con il "pacchetto predefinito" se manca, `IdStoragePlan`, `QuotaBytes`, soglie di avviso). È il modello concettuale più vicino ai listini: **conviene ispezionarlo e riusarne lo stile** (definizione del piano a livello SuperUser, assegnazione per azienda, stato calcolato).
> **11/11/2026:** i pacchetti di spazio (`StoragePlan`, pagine `/storageplanlist` e `/storageplanedit`) sono stati **eliminati**: lo spazio è solo quello della licenza Documentale (§15.7).

### 1.4 Registrazione attuale

`register-page.component.ts` → `RegistrationService.CompanyRegister`/`CompanyRegisterConfirm`:
- registrazione pubblica dallo showcase in due fasi (richiesta + conferma via email, token 24h in `CompanyRegistrationRequest`);
- crea **solo aziende (Company)**, dentro il ramo DEMO (studio DEMO del centro DEMO), riusando `AccountService.CompanyPut`;
- **nessuna scelta di tipologia soggetto**: oggi chi si registra è sempre un'azienda. Il punto 1 della richiesta introduce la scelta Company vs FinancialAdvisor.

### 1.5 Inibizione per ruolo già esistente

`CompanyMenuRestriction` (voce di menu nascosta a un ruolo dell'azienda, gestita dal CompanyPowerAdmin) mostra che esiste già un meccanismo di nascondimento voci. Non è legato alle licenze, ma è il precedente di "nascondere/limitare" lato menu (§8 lo tiene distinto: scaduto ≠ nascosto per scelta).

---

## 2. Obiettivo e mappa dei requisiti

Gestire **sottoscrizione, rinnovo e pagamento** delle licenze d'uso degli applicativi, con listini configurabili e un aggancio all'attivazione/inibizione delle funzioni. I 12 punti della richiesta, raggruppati:

**Chi e cosa si compra**
1. In registrazione chiedere se il soggetto è **Company** o **FinancialAdvisor**. (Oggi solo Company — §9)
2. **Listini differenziati per livello** di soggetto. Per ora solo Company e FinancialAdvisor. (§4–5)
5. Listini per **singola funzione** (Presenze, CRM, Documentale) **+ un cumulativo**. (§5)
3. Un listino ha **N livelli** di abbonamento modificabili (es. Free/Standard/Pro); per ora 3. (§5)
4. Ogni abbonamento è **mensile o annuale**. (§5–6)

**Sottoscrizione e pagamento**
6. L'utente può **sottoscrivere e rinnovare** i piani. (§6)
7. **Carta di credito** e **PayPal**. (§7)
8. **Modalità debug**: il giro di acquisto/rinnovo si completa **senza eseguire la transazione**. (§7)

**Effetti e gestione**
9. Metodi che **inibiscono funzioni** a licenza scaduta (quali, non ancora pianificato). (§8)
10. Nuova **voce di menu sotto Assistenza** per gestire le licenze. (§10)
11. Listini definiti a livello **SuperUser**, con possibilità (abilitabile) che un **Dealer** definisca un **proprio listino** che non tocca quello del SuperUser. (§4)
12. Parametro di listino: se le licenze sottoscritte dal **FinancialAdvisor** sono disponibili anche sulle **Company** del suo studio. (§4.3)

---

## 3. Modello dati proposto

Tutte le tabelle stanno nello schema `public` (`PublicDbContext`, come `Company`/`CompanyApplication`/`StoragePlan`): sono dati trasversali, non per-tenant. Prefisso proposto **`Lic_`**. Repository in `Repositories/Public`.

### 3.1 Listino e piani (la definizione, lato SuperUser/Dealer)

**`Lic_Listino`** – un listino = una combinazione (proprietario, tipo soggetto, ambito):
- `IdDealer` *(nullable)*: `null` = listino **globale del SuperUser**; valorizzato = **override del Dealer** (punto 11);
- `TipoSoggetto` (enum `Company` / `FinancialAdvisor`) (punto 2);
- `Ambito`: la funzione coperta. Proposta: riusare `ApplicationType` (Presenze=2, CRM=3, Documentale=4) + un valore **`Cumulativo`** (tutte le funzioni) (punto 5);
- `Valuta`, `Attivo`, `Descrizione`;
- `DisponibileSuCompany` *(bool, solo se `TipoSoggetto=FinancialAdvisor`)*: le licenze del listino valgono anche per le aziende dello studio (punto 12 – §4.3);
- unicità logica: una sola riga attiva per (`IdDealer`, `TipoSoggetto`, `Ambito`).

**`Lic_Piano`** – i livelli dentro un listino (punto 3). **Deciso il 09/11/2026: tre livelli fissi per listino** (§5):
- `IdListino`, `Livello` (enum `LivelloLicenza`: `Free=1`, `Standard=2`, `Pro=3`), `Codice` e `Descrizione` (etichette modificabili da chi gestisce il listino), `Ordine` (solo ordine di visualizzazione);
- unicità: un solo piano attivo per (`IdListino`, `Livello`);
- `PrezzoMensile`, `PrezzoAnnuale` (punto 4): `Free` ha sempre prezzo 0, `Standard` e `Pro` hanno i prezzi decisi da chi gestisce il listino;
- `MaxUtenti` *(int nullable, `null` = illimitati)*: numero massimo di utenti attivi coperti dal piano (§5.1). Parametrico, modificabile per ogni piano da chi gestisce il listino;
- `Attivo`;
- *(predisposizione, non da compilare ora)* collegamento alle **capability/limiti** del piano (quali funzioni/limiti dà) → tabella figlia `Lic_PianoFunzione` o un `IdStoragePlan`/quote, da definire quando si pianifica il punto 9. Fino ad allora le funzioni distinguono i livelli solo con i metodi vero/falso del §8.1.

> **Perché `Livello` e non `Ordine` per il confronto:** `Ordine` vale solo dentro un listino, mentre lo studio usa un listino FinancialAdvisor e l'azienda un listino Company (e il Cumulativo un listino a parte). `Livello` è la stessa scala per tutti i listini, quindi due coperture si confrontano sempre.

> **Perché prezzo come due colonne e non righe mensile/annuale:** l'abbonamento sceglie la periodicità (§3.2); tenere i due prezzi sul piano evita di duplicare il piano. Se in futuro servono più periodicità (trimestrale…) si passa a una figlia `Lic_PianoPrezzo (Periodicita, Prezzo)`. Da decidere (§13).

### 3.2 Abbonamento e pagamento (la sottoscrizione, lato cliente)

**`Lic_Abbonamento`** – una licenza sottoscritta da un soggetto:
- soggetto: **`IdCompany` *oppure* `IdFinancialAdvisor`** (uno dei due, coerente con `Lic_Piano→Lic_Listino.TipoSoggetto`);
- `IdPiano`, `Periodicita` (`Mensile`/`Annuale`), `PrezzoBloccato` (il prezzo al momento della sottoscrizione, per non cambiarlo se il listino cambia);
- `MaxUtentiBloccato` (il `MaxUtenti` del piano al momento della sottoscrizione o dell'ultimo rinnovo, §5.1);
- `DataInizio`, `DataScadenza`, `Stato` (`Attivo`/`InScadenza`/`Scaduto`/`Sospeso`/`Annullato`);
- `RinnovoAutomatico` (bool);
- tracce: `IdListino` e snapshot di origine (per sapere da quale listino/Dealer è nato).

**`Lic_Pagamento`** – la transazione (storico, uno per tentativo/rinnovo):
- `IdAbbonamento`, `Importo`, `Valuta`, `Periodicita` coperta, `DataInizioCoperta`/`DataFineCoperta`;
- `Metodo` (`CartaCredito`/`PayPal`);
- `Stato` (`Creato`/`InAttesa`/`Completato`/`Fallito`/`Rimborsato`/`Debug`);
- `RiferimentoGateway` (id transazione del provider), `Debug` (bool, §7);
- date di creazione/aggiornamento.

### 3.3 Abilitazione del Dealer a gestire i listini (punto 11)

Flag **`PuoGestireListini`** sull'entità `Dealer` (predefinito `false`): se `true`, il DealerPowerAdmin può creare i propri `Lic_Listino` (con `IdDealer` valorizzato). Senza il flag vede solo quelli del SuperUser (sola lettura). L'abilitazione la dà il SuperUser.

### 3.4 Legame con l'attivazione applicativi

Il legame licenza ↔ attivazione **non duplica** `CompanyApplication`: un abbonamento attivo per un `Ambito` è ciò che **autorizza e mantiene** `Active=true` dell'applicativo corrispondente; la scadenza porta all'inibizione (§8). Da decidere (§13) se la sottoscrizione **attiva automaticamente** l'applicativo o se resta la doppia azione (SuperUser/Dealer attiva + licenza copre).

---

## 4. Risoluzione del listino (punti 11 e 12)

### 4.1 Quale listino vede un soggetto

Quando una Company (o uno Studio) apre la pagina "sottoscrivi", il sistema sceglie il listino così, per ogni `Ambito`:

1. risale al **Dealer** del soggetto (Company→FinancialAdvisor→Dealer);
2. se quel Dealer ha `PuoGestireListini=true` **ed** esiste un `Lic_Listino` attivo (`IdDealer`=quel dealer, `TipoSoggetto` del soggetto, `Ambito`) → **usa quello**;
3. altrimenti → usa il **listino globale del SuperUser** (`IdDealer=null`, stesso `TipoSoggetto`/`Ambito`).

Il listino del Dealer **ridefinisce** (non modifica) quello del SuperUser: sono righe distinte, la risoluzione sceglie la più specifica. Un servizio `ILicenseCatalogResolver.ResolveListino(soggetto, ambito)` incapsula questa regola (riuso obbligatorio, mai duplicata nei vari punti).

### 4.2 Chi definisce cosa

| Ruolo | Può |
|---|---|
| **SuperUser** | creare/modificare i listini globali (`IdDealer=null`); abilitare i Dealer (`PuoGestireListini`) |
| **DealerPowerAdmin** (se abilitato) | creare/modificare **solo** i propri listini (`IdDealer`=suo); non vede/tocca quelli di altri Dealer né quelli del SuperUser |
| altri | sola lettura del listino risolto, in fase di sottoscrizione |

Autorizzazione: riusare/estendere `IApplicationActivationAuthorizer` (SuperUser + DealerPowerAdmin del centro), che già modella esattamente questa coppia.

### 4.3 Licenze dello studio disponibili sulle aziende (punto 12)

Requisito: uno studio può acquistare una licenza che si **propaga alle sue aziende**. Un'azienda figlia di uno studio che **non** ha attivato la licenza può comunque attivarla **in autonomia**.

Parametro `Lic_Listino.DisponibileSuCompany` (valido per i listini con `TipoSoggetto=FinancialAdvisor`):
- se **attivo**, quando lo studio sottoscrive un piano, **tutte le Company dello studio** risultano coperte per la/e funzione/i del piano, senza dover sottoscrivere a loro volta;
- se **spento**, l'abbonamento dello studio vale solo per le funzioni "lato studio" (`FinancialAdvisorApplication`) e ogni azienda si sottoscrive da sé.

**Decisioni (09/11/2026):**
1. **Posti illimitati, copertura piena e automatica**: il piano dello studio copre **tutte** le sue aziende, comprese quelle create dopo la sottoscrizione. Non si assegnano posti alle singole aziende e non serve una tabella di assegnazione: la copertura si ricava da `Company.IdFinancialAdvisor`.
2. **Prezzo fisso**: il piano dello studio ha un prezzo unico (`PrezzoMensile`/`PrezzoAnnuale` del `Lic_Piano`), indipendente dal numero di aziende.
3. **Upgrade autonomo**: un'azienda coperta dallo studio può comprarsi da sola un piano **superiore** (listino Company). Vale il piano più alto tra i due (confronto per `Lic_Piano.Livello`, §3.1).

**Copertura di un'azienda** (regola del `ILicenseGuard`, §8.1), per ogni `Ambito`:
1. abbonamento **proprio** della Company attivo (anche `Cumulativo`);
2. abbonamento dello **studio** attivo, su un listino con `DisponibileSuCompany` (anche `Cumulativo`);
3. se valgono entrambi → si applica il **piano più alto** (`Livello` massimo; un Cumulativo copre ogni funzione al proprio `Livello`);
4. nessuno dei due → non coperta: l'azienda vede il listino **Company** e può sottoscrivere in autonomia.

**Casi limite:**

| Caso | Comportamento |
|---|---|
| Lo studio non ha la licenza (o ha `DisponibileSuCompany` spento) | Ogni azienda sottoscrive da sé dal listino Company, come un'azienda senza studio |
| L'azienda ha già una licenza propria e poi lo studio sottoscrive | L'azienda è coperta dallo studio da subito. Se il suo piano proprio è **uguale o inferiore**, le si propone di togliere il rinnovo automatico (per non pagare due volte) e la licenza propria resta valida fino alla scadenza. Se è **superiore**, la tiene (punto 3) |
| Lo studio non rinnova o la licenza scade | Le aziende ricevono un avviso. Dopo l'eventuale periodo di grace (§13) perdono la copertura dello studio e possono sottoscrivere in autonomia. Chi ha una licenza propria attiva resta coperto da quella |
| Un'azienda lascia lo studio (cambio di `IdFinancialAdvisor`, es. `CompanyMove`) | Perde la copertura del vecchio studio ed eredita quella del nuovo, se c'è |

**Cosa vede chi entra in "Gestione licenze":**
- **studio**: per ogni funzione piano, scadenza e stato. Con `DisponibileSuCompany` vede la nota "copre tutte le aziende dello studio" e l'elenco (in sola lettura) delle aziende coperte, con evidenza di quelle che hanno un piano proprio superiore;
- **azienda coperta dallo studio**: "Coperta dallo studio *nome dello studio* – piano *piano*, fino al *scadenza*" in sola lettura, con l'azione **Passa a un piano superiore** (a proprie spese, listino Company, mostrati solo i piani con `Livello` più alto);
- **azienda non coperta**: stato "Non attiva" e **Sottoscrivi** dal listino Company.

---

## 5. Piani, prezzi, ambiti (punti 2, 3, 4, 5)

- **Livelli di soggetto** (punto 2): per ora `Company` e `FinancialAdvisor`. L'enum `TipoSoggetto` è aperto: aggiungere `Dealer` in futuro non rompe il modello.
- **Ambiti** (punto 5): un listino per **Presenze**, uno per **CRM**, uno per **Documentale**, uno **Cumulativo**. Da decidere (§13) se il Cumulativo è un `Ambito` a sé con prezzo proprio, oppure uno "sconto bundle" calcolato sui singoli: la proposta è **`Ambito` a sé** (più semplice, prezzo esplicito, nessuna regola di sconto da mantenere).
- **Livelli/piani** (punto 3). **Deciso il 09/11/2026: tre livelli fissi per ogni listino**, uno gratuito e due a pagamento:
  - **Free** – 0 €;
  - **Standard** – prezzo *x*;
  - **Pro** – prezzo *y*.

  Chi gestisce il listino modifica prezzi, limite utenti ed etichette (`Codice`/`Descrizione`), non il numero dei livelli. Il primo elemento che distingue i livelli è il **limite utenti** (§5.1). **Le altre differenze tra i livelli non sono ancora definite** e si decideranno strada facendo: per questo il sistema espone metodi che rispondono vero/falso sul livello di licenza (§8.1.1), e ogni funzione deciderà con quelli cosa concedere a Free, Standard o Pro.

### 5.1 Limiti dei piani per funzione (09/11/2026, rivisto il 10/11/2026)

Il solo numero di utenti non basta: ogni funzione ha il **suo** limite, che dipende da cosa consuma.

| Funzione | Limite del piano | Free | Standard | Pro | Si controlla |
|---|---|---|---|---|---|
| Presenze | utenti attivi (`MaxUtenti`) | 25 (03/12/2026, era 10) | 50 | illimitati | creazione e riabilitazione degli utenti |
| CRM | clienti attivi (`MaxClienti`) | 100 | 1.000 | illimitati | creazione e riattivazione dei clienti |
| Documentale | spazio dei file in MB (`MaxSpazioMB`) | 250 MB (03/12/2026, era 1 GB) | 5 GB | 20 GB | caricamento dei file (quota dello spazio) |
| Cumulativo | tutti e tre | come sopra | | | come sopra |

I valori in tabella sono i **predefiniti**; un listino di una sola funzione usa solo il suo limite (gli altri restano vuoti), il Cumulativo li usa tutti.

**I valori sono parametrici:**
- **Valori predefiniti** in `AppSetting`: `Licenze_MaxUtenti_*`, `Licenze_MaxClienti_*`, `Licenze_MaxSpazioMB_*` (Free, Standard, Pro; vuoto = illimitati), modificabili dal SuperUser in Impostazioni licenze. Si usano quando si crea un nuovo listino; cambiarli non tocca i listini già esistenti.
- **Valore effettivo** su ogni piano (`Lic_Piano.MaxUtenti`, `MaxClienti`, `MaxSpazioMB`), modificabile da chi gestisce il listino come i prezzi; vuoto o 0 = illimitati.
- **Valore garantito al cliente**: fotografato sull'abbonamento (`MaxUtentiBloccato`, `MaxClientiBloccato`, `MaxSpazioMBBloccato`) alla sottoscrizione e a ogni rinnovo. Se il limite del piano viene alzato vale subito per gli abbonamenti attivi; se viene abbassato, dal rinnovo.

**Quando vale un limite:** solo se l'azienda è **coperta da una licenza per quella funzione** (propria, dello studio con `DisponibileSuCompany`, o cumulativa: §4.3). Senza licenza per la funzione il limite non si applica (la funzione è comunque nascosta dal menu, §15.6). Con più coperture vince il livello più alto, a parità il limite più alto della funzione.

**Cosa si conta:**
- **Utenti (Presenze)**: gli utenti dell'azienda non disabilitati (`UserCompany.Disabled = false`); per lo studio quelli non disabilitati dello studio. Il limite utenti dell'azienda è quello della licenza Presenze: un'azienda senza licenza Presenze non ha limite utenti.
- **Clienti (CRM)**: i clienti dell'anagrafica comune (`Az_Cliente`, schema Common dell'azienda) **attivi** e di tipo **Cliente o Entrambi**; i soli fornitori non contano. Conta come "cliente in più" un cliente nuovo, uno riattivato o uno che da solo fornitore diventa cliente.
- **Spazio (Documentale)**: lo spazio occupato dai file (`CompanyStorage`, già esistente). La quota è quella della licenza Documentale; con il sistema licenze spento lo spazio è illimitato, con il sistema acceso e senza licenza la quota è zero (caricamenti bloccati). I pacchetti di spazio sono stati eliminati e non c'è più un limite sulla dimensione del singolo file (§15.7).
- **Copertura dello studio sulle aziende**: i limiti del piano dello studio valgono **per ogni azienda** coperta, non come totale.

**Superamento del limite** (downgrade, scadenza della copertura dello studio, limite abbassato al rinnovo): non si elimina né si disattiva mai niente; si bloccano solo i nuovi utenti, i nuovi clienti e i nuovi caricamenti, con un messaggio dedicato. In "Gestione licenze" ogni funzione mostra uso e limite (es. "Clienti attivi: 120 su 100") e l'avviso di superamento.

**Dove si applica il controllo:**
- utenti: `AccountService.UserCompanyPut` / `UserFinancialAdvisorPut` (nuovo utente, riabilitazione); gli amministratori creati con l'azienda non vengono bloccati;
- clienti: `Az_ClienteService.Az_ClientePut` (Anagrafiche → Clienti) e, nel ramo CRM, `Crm_ClienteService` e la conversione dei lead (`Crm_LeadService`), tutti con `ILicenseGuard.EnsureCanAddClientAsync`; i clienti creati in automatico dagli altri applicativi non vengono bloccati;
- spazio: `StorageQuotaService` (quota e prenotazione atomica del caricamento con la quota della licenza);
- frontend: contatore utenti nell'elenco utenti, limiti e uso in "Gestione licenze"; il server ricontrolla sempre.
- **Periodicità** (punto 4): `Mensile`/`Annuale`, scelta alla sottoscrizione; prezzo annuale indipendente (consente lo sconto annuale senza calcoli).

Esempio (listino globale SuperUser, TipoSoggetto=Company, Ambito=Presenze):

| Piano | Mensile | Annuale |
|---|---|---|
| Free | 0 | 0 |
| Standard | 9,00 | 90,00 |
| Pro | 19,00 | 190,00 |

---

### 5.2 Limiti del piano Free e altri limiti parametrici (03/12/2026)

Il prodotto parte con il solo piano Free (ANALISI_INFRASTRUCTURE_LANCIO_BETA.md §10-ter). **Tutti i limiti sono parametri modificabili dal SuperUser** (Impostazioni licenze per i valori predefiniti, Listini per ogni piano) e l'app li rispetta. Valori predefiniti (vuoto = illimitato):

| Limite | Dove si applica | Free | Standard | Pro |
|---|---|---|---|---|
| Utenti con accesso (`MaxUtenti`) | Presenze (§5.1) | **25** (era 10) | 50 | illimitati |
| Clienti CRM (`MaxClienti`) | CRM (§5.1) | 100 | 1.000 | illimitati |
| Spazio (`MaxSpazioMB`) | Documentale (§5.1) | **250 MB** (era 1 GB) | 5 GB | 20 GB |
| Domande AI al mese (`MaxDomandeAIMese`) | azienda, tutti i listini | **100** | 500 | 2.000 |
| Email di notifica (`EmailNotifiche`) | azienda, tutti i listini | **no** | sì | sì |
| Lunghezza massima delle risposte AI (`MaxTokenRisposta`, token) | azienda, tutti i listini | **800** | 2.000 | illimitata (predefinito del fornitore) |
| Dimensione massima di un file (`MaxFileMB`) | Documentale | **5 MB** | 25 MB | 100 MB |
| Versioni per documento (`MaxVersioni`) | Documentale | **3** | 10 | illimitate |

Standard e Pro sono proposte iniziali: sono parametri.

**Parametri**: `AppSetting` `Licenze_MaxDomandeAI_*`, `Licenze_EmailNotifiche_*` (`true`/`false`), `Licenze_MaxTokenRisposta_*`, `Licenze_MaxFileMB_*`, `Licenze_MaxVersioni_*` (Free, Standard, Pro), oltre a quelli del §5.1; colonne `Lic_Piano.MaxDomandeAIMese`, `EmailNotifiche`, `MaxTokenRisposta`, `MaxFileMB`, `MaxVersioni` (null = illimitato); fotografia sull'abbonamento (`...Bloccato`) con la stessa regola del §5.1 (alzato: vale subito; abbassato: dal rinnovo; email accese: subito, spente: dal rinnovo). `LicenseDefaults` assegna i predefiniti ai listini iniziali: domande AI ed email su ogni listino, file e versioni solo sui listini del Documentale e Cumulativo.

**Regola di applicazione**
- *Domande AI ed email* non dipendono da una funzione: vale il **piano di livello più alto tra tutte le coperture valide dell'azienda** (propria, studio con `DisponibileSuCompany`, cumulativa), a parità la domanda AI più alta (`ILicenseGuard.CompanyLimitsAsync`). Senza nessuna copertura valida (con le licenze accese) valgono i valori del piano Free delle impostazioni. Con `Licenze_Attive` spento: domande illimitate ed email sì.
- *File e versioni* seguono la regola del Documentale come lo spazio: valgono solo se l'azienda è coperta per il Documentale; licenze spente = illimitati.

**Domande AI**: tabella `AiConsumoMensile` (azienda, anno, mese, domande; sparisce con l'azienda), accesso solo tramite `IAiConsumoMensileRepository` con un incremento atomico condizionato dal limite. `IAiQuotaService.TryConsumeAsync` conta una domanda per ogni turno della chat che arriva davvero al fornitore AI (reset, help, conferme e scelta di un comando non contano; una domanda il cui invio al fornitore fallisce viene restituita). Al raggiungimento il turno si ferma con un messaggio chiaro (it/en) e il contatore riparte il mese dopo; non c'è limite giornaliero. Con 10 domande o meno rimaste la risposta porta l'avviso "Domande rimaste questo mese: N" (campo `AiNotice` di `ChatAIOutModel`, mostrato dal client come messaggio dell'assistente). Gli utenti senza azienda (centro, studio, SuperUser) non sono soggetti al limite. **Altri usi dell'AI** (decisione dell'utente, 03/12/2026): contano nello stesso limite mensile perché passano da `ILlmClient.CompleteJsonAsync`, che ora conta la domanda (`IAiQuotaService`) prima di chiamare il fornitore e la restituisce se fallisce. L'azienda è quella passata da chi chiama (`idCompany`, per i job senza utente), altrimenti quella dell'utente della richiesta o del token del job in background; senza azienda non c'è limite. In Infrastructure gli usi sono due: il **riepilogo AI settimanale** (`DigestWriter`: un job senza utente, passa l'azienda del riepilogo; a limite raggiunto il riepilogo viene generato lo stesso con il testo senza AI, così nessuna notifica salta e nessuno vede un errore; il riepilogo dello studio non ha azienda e non conta) e la **risoluzione AI dei ticket** (`TicketAiResolverService`: conta l'azienda di chi ha aperto il ticket; a limite raggiunto la risposta AI non parte e il ticket resta al suo livello per gli operatori, come per un errore del fornitore). La documentazione AI dei ticket è solo contesto della risoluzione. **Importazione dipendenti con AI ed export paghe con AI** usano lo stesso `ILlmClient` ma stanno solo nei rami dei moduli (Presenze): non toccati, contano se chiamano il client nel contesto di un'azienda (utente o token del job); se il job non porta il token dell'azienda non contano, da verificare nel ramo.

**Lunghezza delle risposte** (`MaxTokenRisposta`): applicata come `max_tokens` (`num_predict` per Ollama) in ogni chiamata al fornitore della chat e di `ILlmClient` (vale il più basso tra il valore di chi chiama e quello del piano). Free 800: i modelli che contano i token di ragionamento nel limite (es. gpt-oss) potrebbero troncare il JSON del piano della chat; da provare con il fornitore in uso.

**Email**: `ILicenseGuard.EmailNotificationsAllowedAsync(idCompany)`. Nelle preferenze di notifica l'opzione email è disabilitata, con una nota, quando il piano dell'azienda non prevede email (`EmailPlanAllowed` nella risposta di `NotificationPreferenceGet`/`Put`). Non partono le email delle **notifiche** (`NotificationSender`, per le notifiche con azienda; quelle senza azienda, per centro o studio, non dipendono da un piano e partono come prima) e gli avvisi di soglia dello spazio (`StorageQuotaService`: resta il log). Le notifiche nell'app restano sempre. **Partono sempre**: conferma della registrazione e riepilogo di attivazione (`RegistrationService`), recupero e reset della password (`PasswordRecoveryService`), avvisi di scadenza della licenza ai PowerAdmin (`LicenseSubscriptionManager.SendWarningsAsync`, riguardano l'account e il pagamento), riepiloghi e rendiconti dei pagamenti ai centri (`PaymentSettlementManager`, `PaymentReportService`, riguardano i centri e non un'azienda con un piano). L'invito di un utente non esiste come email (l'utente si crea con la password): se verrà aggiunto va nell'elenco delle email dell'account.

**File e versioni** (`ILicenseGuard`): `MaxFileMBAsync`, `MaxVersionsAsync`, `EnsureFileSizeAsync(idCompany, bytes)`, `EnsureCanAddVersionAsync(idCompany, versioniAttuali)` (messaggi `LicenseFileTooLarge`, `LicenseVersionLimitReached`). In Infrastructure non esiste codice che carichi documenti o ne crei versioni (`StorageQuotaService.ReserveAsync` lo chiamano solo i moduli): **il collegamento resta da fare nel ramo DocumentManagement** (chiamare `EnsureFileSizeAsync` prima di `ReserveAsync` e `EnsureCanAddVersionAsync` alla creazione di una versione). Questo supera la nota del §15.7 sull'assenza di un limite per singolo file.

**Dati già presenti** (migration `AddFreeLimits`): le `AppSetting` `Licenze_MaxUtenti_Free` e `Licenze_MaxSpazioMB_Free` passano a 25 e 250 solo se valgono ancora i vecchi predefiniti (10 e 1024); nei `Lic_Piano` Free `MaxUtenti` 10 diventa 25 e `MaxSpazioMB` 1024 diventa 250 solo dove è ancora il vecchio predefinito (un valore scelto a mano non si tocca); i nuovi limiti dei piani esistenti prendono i predefiniti del livello; negli abbonamenti il limite utenti Free 10 diventa 25 subito, lo spazio scende dal rinnovo (regola del §5.1) e i nuovi limiti sono copiati dal piano.

**Pagine**: Impostazioni licenze (SuperUser) con i predefiniti per livello; modifica del piano di listino con i nuovi limiti (file e versioni solo per Documentale e Cumulativo); Gestione licenze mostra domande AI del mese ed email di notifica dell'azienda.

### 5.3 Configurazione di base e modalità piani (03/12/2026)

L'app parte con il solo piano Free (ANALISI_INFRASTRUCTURE_LANCIO_BETA.md §10-ter, BETA50 e BETA51), ma Standard e Pro restano nel codice. Un campo del SuperUser decide come si mostrano i piani; la scelta non cancella nulla e si può invertire in qualsiasi momento.

**Dati**: tabella `public."BaseConfiguration"` (entità `BaseConfiguration`, `Entities/Public/BaseConfiguration.cs`), **una sola riga** (`Id = 1`: la crea la migration `AddBaseConfiguration` e un vincolo di tabella impedisce altre righe). Ogni nuova configurazione del SuperUser sarà una nuova **colonna tipizzata** con un valore predefinito che lascia il comportamento com'è. Non si usa `AppSetting` (chiave/valore testuale dei parametri tecnici). Prima colonna: `PlansMode` (enum `PlansMode`: `AllPlans = 0` predefinito, `FreeOnly = 1`). Accesso solo con `IBaseConfigurationRepository` (`GetAsync`, `GetPlansModeAsync`, `SetAsync(values)`); senza riga vale `AllPlans`.

**Dati del promotore** (migration `BaseConfigurationPromoter`, 03/12/2026; usati dalle pagine legali pubbliche, ANALISI_INFRASTRUCTURE_LANCIO_BETA.md §10-quater): colonne facoltative `PromoterName` (nome del promotore/titolare), `ContactEmail`, `PecEmail`, `PromoterAddress` (città/indirizzo), `ProjectStartDate` (data di inizio del progetto) e `ServiceName` (nome del servizio; vuoto = nome del sito nel client). Predefinito: tutte vuote, e le pagine mostrano "in corso di definizione", mai dati inventati. Il servizio le taglia dagli spazi, tratta il vuoto come non impostato e rifiuta (messaggio `BaseConfigurationInvalid`) i testi oltre il massimo (200/200/200/300/100 caratteri) e le email non valide; si modificano nel form di `/superuser` insieme alla modalità piani (stesso Conferma/Annulla).

**API** (`BaseConfigurationController`, servizio `BaseConfigurationService`, modelli in `Infrastructure/BaseConfiguration/Models`, mapper AutoMapper `BaseConfigurationMapper`):
- `BaseConfigurationGet` e `BaseConfigurationPut`: solo SuperUser (controllo nel servizio dal ruolo del token, mai dal client; messaggio `BaseConfigurationNotAllowed`); il valore deve essere un `PlansMode` definito.
- `PlansModeGet`: **anonimo**, sola lettura, restituisce solo il numero della modalità (nessun altro campo della configurazione). Lo usano la vetrina, la registrazione e, dopo il login, le pagine delle licenze.
- `PublicInfoGet`: **anonimo**, sola lettura, restituisce solo i sei dati pubblici del promotore (mai la modalità piani né altro). Lo usa `LegalService` del client per riempire i segnaposto delle pagine legali.
- `License/FreePlanLimitsGet` (in `LicenseController`/`LicenseService`): **anonimo**, sola lettura, restituisce solo i limiti del piano Free letti da `LicenseSettingsProvider` a ogni richiesta (`Licenze_*_Free` in `AppSetting`: utenti, clienti, spazio, dimensione file, versioni, domande AI al mese, lunghezza risposte, email di notifica; `null` = senza limite). Così la pagina "Cosa include il piano Free" non va mai fuori allineamento quando il SuperUser cambia i valori. Non dipende da `Licenze_Attive`.

**Controlli sul server** (non basta nascondere nel client): con `FreeOnly`
- `LicenseSubscriptionManager.SubscribeAsync` (unico punto di sottoscrizione, vale anche per la manutenzione e per chi chiama il servizio) rifiuta un piano non Free con `PlansFreeOnly` e ignora il rinnovo automatico richiesto;
- `LicenseService.LicenseAutoRenewPut` rifiuta l'attivazione del rinnovo automatico (spegnerlo si può sempre);
- le licenze già sottoscritte, il loro rinnovo e la disdetta non cambiano; l'elenco pubblico dei listini (`LicensePublicPriceList`) resta com'è: i piani li nasconde il client.

**Client**: `BaseConfigurationService` (root) legge la modalità senza login alla prima iniezione e la espone come signal (`freeOnly()`, `loaded()`, `whenLoaded()`); finché la lettura non arriva, o se fallisce, vale "Tutti i piani". `ShowcaseService.FreeOnly` e `TitoloVoce` la rendono disponibile alle pagine pubbliche e alle voci di menu.

| Pagina | Con "Solo Free" |
|---|---|
| Configurazione di base (`/superuser`, SuperUser) | campo "Come mostrare i piani"; un solo Conferma e un solo Annulla (`BasePageConfirmCancelComponent`): la pagina era un segnaposto con un solo oggetto da modificare, quindi segue lo standard delle pagine di modifica; nuovi campi della configurazione = nuovi controlli nello stesso form, salvati insieme |
| Sottoscrivi licenza | solo i piani Free, senza "risparmi fino al…" e senza rinnovo automatico |
| Gestione licenze | senza il rinnovo automatico; la sezione dei pagamenti diventa "Storico licenze" con solo data e nome della licenza |
| Home e Funzionalità (vetrina) | "Prova gratis" diventa "Registrati"; "Vedi i prezzi" diventa "Vedi i piani"; nella sezione dell'integrazione AI scompare la frase sui piani Pro |
| Prezzi (vetrina) | titolo e voce di menu (e piè di pagina) "Piani"; solo il piano Free, a tutta riga; senza "risparmi fino al…" e senza "Compreso in tutti i piani" |
| Registrazione | senza "30 giorni gratis" e "nessuna carta di credito"; vantaggi veri per il Free (`showcase.soloFree.vantaggi`, ridefinibili dal ramo con `register.vantaggiSoloFree`) |

I testi di "Solo Free" stanno in `assets/i18n/infrastructure` (`showcase.soloFree`, `showcase.menu.plans`, `pages.superUser`, `pages.licenseSubscribe.subheadingFreeOnly`, `pages.licenseManagement.paymentsFreeOnly`); le pagine sono le stesse in tutti i rami, quindi non servono modifiche ai testi dei rami (nota AllFunction_Dev: opzionale `register.vantaggiSoloFree` con "Tutti e sei gli applicativi").

### 5.4 Forzatura piano (03/12/2026)

Il SuperUser può **forzare a Pro** una singola licenza: con la forzatura attiva la licenza si comporta come Pro in tutta l'applicazione. La forzatura **bypassa "Come mostrare i piani"** (§5.3): non dipende dalla modalità, "Solo Free" non la nasconde né la blocca (la modalità limita solo le nuove sottoscrizioni).

**Dato**: quattro colonne su `Lic_Abbonamento` (migration `LicenseForcingPro`): `ForzaturaPro` (bool, predefinito `false`), `ForzaturaNota` (300), `ForzaturaDal`, `ForzaturaUtente` (UserName del SuperUser). Scelta rispetto a una tabella dedicata: la forzatura è 1:1 con l'abbonamento (una licenza ha al più una forzatura), le query di copertura già leggono la riga (nessun join), sparisce con l'abbonamento e con l'azienda/studio (cascata già esistente), e il rinnovo non la tocca perché rifotografa solo piano, prezzo e limiti. Si perde lo storico delle forzature passate: resta la riga di log (`Serilog`, "Forzatura Pro della licenza ... impostata/tolta da ...").

**Regola unica**: `LicenseGuard.Effettivo(abbonamento, settings)` restituisce livello e limiti effettivi. Senza forzatura (o con un piano già Pro) valgono la fotografia del piano (`Max*Bloccato`); con la forzatura su un piano inferiore al Pro valgono **livello Pro e limiti del Pro delle impostazioni** (`Licenze_*_Pro`), mai i `Max*Bloccato` della licenza. È usata da `Risolvi` (coperture di funzione, azienda e studio) e da `CompanyLimitsAsync` (limiti dell'azienda), quindi dal punto centrale passano senza altre modifiche:

| Cosa | Effetto della forzatura |
|---|---|
| livello (`CoverageAsync`, `LevelAsync`, `HasAtLeastAsync`, `IsProAsync`, versioni `Studio*`) | Pro; le funzioni riservate a Pro (es. formule personalizzate delle Presenze) si sbloccano senza toccare i moduli |
| utenti (Presenze), clienti (CRM), spazio, dimensione file, versioni (Documentale) | limiti Pro delle impostazioni (`MaxUtentiPro`, `MaxClientiPro`, `MaxSpazioMBPro`, `MaxFileMBPro`, `MaxVersioniPro`) |
| domande alla chat AI, email di notifica, lunghezza delle risposte AI | limiti Pro delle impostazioni (`MaxDomandeAIPro`, `EmailNotifichePro`, `MaxTokenRispostaPro`) via `CompanyLimitsAsync` |
| sedi, reparti, dipendenti senza accesso, giorni di conservazione degli export (§5.5) | limiti Pro delle impostazioni (`MaxSediPro`, `MaxRepartiPro`, `MaxDipendentiSenzaAccessoPro`, `GiorniExportPro`) via `CompanyLimitsAsync` |
| più coperture valide | vince il livello effettivo più alto (come prima, ma con il livello effettivo) |
| azienda coperta da una licenza dello studio forzata | il livello effettivo dello studio vale per le sue aziende (`DisponibileSuCompany`); l'azienda vede solo i piani superiori a quello effettivo (`StudioCoverageLevelAsync`, `AmbitoSuperiore`) |
| client | `UserLoad` restituisce già il livello effettivo (Pro) più `forzata`: menu, lucchetti e pulsanti si comportano da Pro |
| prezzo, pagamenti, rinnovo, scadenza, rinnovo automatico | **invariati**: la forzatura non li tocca |
| licenza scaduta oltre la grace, disdetta, sospesa o in attesa | la forzatura **non tiene in vita nulla**: vale solo finché l'abbonamento è valido (stesso criterio di validità delle altre licenze, grace compresa). La riga conserva il flag: se la stessa riga viene rinnovata torna attiva; una nuova sottoscrizione (o il cambio piano, che annulla la precedente e ne crea una nuova) parte senza forzatura |

**Cosa vede l'azienda**: nella Gestione licenze la funzione mostra "Pro (forzato) – piano Standard" (piano reale accanto) e la riga della licenza riporta "Pro (forzato)"; livello, limiti e uso sono quelli Pro. I modelli `LicenseFunctionStatusModel` e `LicenseSubscriptionModel` espongono `Forzata`/`LivelloReale` e `ForzataPro` (il `Livello` della licenza resta quello reale). La nota e l'utente della forzatura li vede solo il SuperUser.

**Pagina "Forzatura piano"** (`/licenseforcing`, SuperUser, voce di menu `menu.licenseForcing` zorder 450, subito sotto "Sposta aziende"): selezione a cascata centro → studio → azienda (stessa gerarchia di `CompanyMoveTree`, sola lettura); ci si ferma allo studio per le licenze dello studio, si sceglie l'azienda per le sue. Per ogni licenza: funzione, piano, stato, scadenza, interruttore **Forza Pro** e nota facoltativa (max 300); le licenze già Pro non hanno interruttore. Per un'azienda si vedono anche le licenze dello studio che la coprono, **in sola lettura** con il badge "Forzata a Pro" se lo sono (la forzatura di una licenza dello studio si imposta scegliendo lo studio e vale per tutte le sue aziende). Salvataggio coerente con le altre pagine di modifica (`BasePageConfirmCancelComponent`): **un solo Conferma e un solo Annulla**; Conferma è abilitato solo se c'è almeno una licenza cambiata, chiede conferma ("cambia livello e limiti...") e salva in una chiamata le sole licenze cambiate; si resta sulla pagina con l'elenco ricaricato. Scelta rispetto all'azione per riga con conferma: più forzature si decidono insieme e il flusso è lo stesso di "Sposta azienda".

**API** (`LicenseForcingController`, servizio `LicenseForcingService`, modelli in `License/Models/LicenseForcingModel.cs`): `LicenseForcingGet` (per `IdCompany` o `IdFinancialAdvisor`, mai entrambi) e `LicenseForcingPut` (elenco di `IdAbbonamento`, `ForzaturaPro`, `Nota`). Solo SuperUser, controllo nel servizio sul login (`IsSuperUserAsync`, vale anche mentre impersona). `Put` rifiuta una licenza inesistente, annullata o già Pro, note oltre 300 caratteri; togliendo la forzatura si azzerano nota, data e utente; non riscrive le righe invariate.

**Letture di livello e limiti fuori dal punto centrale** (verifica con grep su server e client): in Infrastructure_Dev solo `StudioCoverageLevelAsync` e il calcolo di `AmbitoSuperiore` in `LicenseStatusGet` leggevano `Lic_Abbonamento.Livello` direttamente: ora usano il livello effettivo. Restano sul livello reale per scelta: l'elenco delle licenze del soggetto (si mostra il piano sottoscritto), il blocco "già sottoscritto questo livello", i pagamenti. Nei rami dei moduli (verificato su AllFunction) nessuna lettura diretta di abbonamenti o `Max*Bloccato`: usano `ILicenseGuard` (es. `FormuleAccesso`, `FormuleRunner`); i `*LicenseCatalogSeed` leggono solo i valori dei listini iniziali.

### 5.5 Altri limiti Free, pulizia degli export, avviso disco e interruttore iscrizioni (03/12/2026)

Completano l'offerta Free (ANALISI_INFRASTRUCTURE_LANCIO_BETA.md §10-ter, BETA45, BETA48, BETA53). Stesso schema degli altri limiti del §5.2: parametri `AppSetting` per livello, colonne su `Lic_Piano` e `Lic_Abbonamento` (`*Bloccato`), `LicenseSettingsProvider`, `LicenseDefaults`, `LicenseGuard.Effettivo` (con la forzatura Pro), pagine Impostazioni licenze e piano di listino, `License/FreePlanLimitsGet` e quindi la pagina legale del piano Free. Sono limiti **dell'azienda, non di una funzione**: ogni listino li porta e vale il piano di livello più alto tra tutte le coperture valide (`CompanyLimitsAsync`, come domande AI ed email); senza coperture valide valgono i valori Free delle impostazioni; con `Licenze_Attive` spento nessun limite.

| Limite | Parametro `AppSetting` | Colonna del piano / dell'abbonamento | Free | Standard | Pro |
|---|---|---|---|---|---|
| Sedi dell'azienda | `Licenze_MaxSedi_*` | `MaxSedi` / `MaxSediBloccato` | **2** | 10 | illimitate |
| Reparti dell'azienda (di tutte le sedi) | `Licenze_MaxReparti_*` | `MaxReparti` / `MaxRepartiBloccato` | **5** | 30 | illimitati |
| Dipendenti attivi senza accesso (senza utente collegato) | `Licenze_MaxDipendentiSenzaAccesso_*` | `MaxDipendentiSenzaAccesso` / `...Bloccato` | **25** | 100 | illimitati |
| Giorni di conservazione dei file degli export | `Licenze_GiorniExport_*` | `GiorniExport` / `GiorniExportBloccato` | **7** | 30 | 90 |

Standard e Pro sono proposte iniziali (parametri). Vuoto o 0 = illimitato; per i giorni degli export vuoto = i file di quell'azienda non si cancellano in automatico. Regola "alzato vale subito, abbassato dal rinnovo" come per gli altri limiti (per i giorni: più giorni è il caso favorevole). Migration `AddFreeCompanyLimitsAndSignupSwitch` (separata da `LegalAcceptances`): nuove colonne, nuovi `AppSetting` e valori del livello sui piani e sugli abbonamenti già presenti (nessuna licenza perde niente).

**Dove si applicano i limiti.** Sedi, reparti e dipendenti **si creano solo nei rami dei moduli** (in Infrastructure `CommonOrganizzazioneService` legge soltanto, e gli utenti creati da `CommonDipendenteUtility` hanno sempre un accesso): per questo Infrastructure predispone in `ILicenseGuard` i metodi e **non** li chiama; il collegamento va fatto nel modulo, chiamando il metodo con l'`idCompany` della richiesta **prima** di creare la riga nuova (id 0):

| Cosa | Metodo del guard | Punto da collegare (verificato su AllFunction) |
|---|---|---|
| Sede nuova | `EnsureCanAddLocationAsync(idCompany)` | AttendanceTracking: `GestionePresenze/Az_SediService/Az_SediService.cs`, `AzSediPut` (ramo di inserimento) |
| Reparto nuovo | `EnsureCanAddDepartmentAsync(idCompany)` | AttendanceTracking: `GestionePresenze/Az_SediRepartoService/Az_SediRepartoService.cs`, `Az_SediRepartoPut` (ramo di inserimento) |
| Dipendente senza accesso | `EnsureCanAddEmployeeWithoutAccessAsync(idCompany)` | HumanResources: `HumanResources/Hr_DipendenteService.cs`, ramo `d.Id == 0` prima di `_Dip_AnagraficaCommon.CreateAsync` (e, se un giorno si potrà scollegare l'utente da un dipendente, anche lì) |

Gli stessi dati sono leggibili con `MaxLocationsAsync`, `MaxDepartmentsAsync`, `MaxEmployeesWithoutAccessAsync` e gli usi `ActiveLocationsAsync`, `ActiveDepartmentsAsync`, `EmployeesWithoutAccessAsync` (per mostrare "2 su 2" nelle pagine dei moduli). I conteggi leggono le tabelle comuni dell'azienda (`Az_Sedi`, `Az_SediReparto`, `Dip_Anagrafica` con `IdAspNetUsers` vuoto e `Attivo`) con i repository sul contesto Common creato dalla factory, come per i clienti. Superamento (downgrade, limite abbassato): non si cancella né si disattiva niente, si bloccano solo le nuove creazioni, con messaggi dedicati (`LicenseLocationLimitReached`, `LicenseDepartmentLimitReached`, `LicenseEmployeeWithoutAccessLimitReached`, it/en).

**Pulizia automatica degli export (BETA48).** `JobFileCleanupService` (hosted service in `nvxapp.server/Utility`) non gira più ogni ora con una sola conservazione per tutti: è diventato **notturno** (dopo le 4 e al primo giro dopo l'avvio, come le altre manutenzioni) e usa `IExportCleanupService`: per ogni file della cartella `NVXSystem.ExportFolder` legge nel `.meta` l'utente che ha lanciato il job, risale alla sua azienda (`UserCompany`) e cancella il file (e il `.meta`) quando è più vecchio dei **giorni di conservazione del piano** (`ExportRetentionDaysAsync`, Free 7). Senza azienda (centro, studio, SuperUser, anche in impersonificazione, file senza registrazione) o con le licenze spente vale la conservazione tecnica `Export:RetentionHours` (24 ore, come prima); un piano con giorni vuoti non cancella i file di quell'azienda. Un file in uso resta e si riprova la notte dopo. Il log riporta quanti file ha cancellato per piano e per conservazione tecnica. Nota: i file dei dipendenti di un'azienda ora restano fino a 7 giorni invece di 24 ore (è il comportamento richiesto dal piano Free); è un parametro.

**Avviso disco (BETA53).** Job periodico `DiskSpaceMonitorService` (ogni 30 minuti e al primo giro dopo l'avvio) che chiama `IDiskAlertService`: `IDiskSpaceMonitor` misura con `DriveInfo` il volume della cartella dei file degli applicativi (`FileStorage:Root`, come `FileSystemFileStorage`) e quello degli export, un volume condiviso si conta una volta e vale il più occupato. Se supera la soglia (`BaseConfiguration.DiskAlertThresholdPercent`, predefinita 80, valida 1-99) manda **una notifica nell'app** (categoria `generale`, nessuna email) a tutti i SuperUser, con link a `/superuser`, e ricorda il superamento in `BaseConfiguration.DiskAlertActive` (stato interno, non modificabile dal form): finché resta sopra non ne manda altre; si riarma quando il disco scende di almeno 2 punti sotto la soglia (isteresi, per evitare ripetizioni se la percentuale oscilla). Senza SuperUser da avvisare il superamento non si ricorda e si riprova al controllo dopo. La pagina `/superuser` mostra la percentuale misurata adesso (`DiskUsedPercent`, solo lettura).

**Interruttore delle nuove iscrizioni (BETA53).** Colonna `BaseConfiguration.FreeSignupsClosed` (predefinito false), nel form di `/superuser` insieme alla soglia del disco (un solo Conferma e un solo Annulla). `RegistrationService.CompanyRegister` rifiuta lato server con il messaggio `RegistrationClosed` ogni nuova richiesta (azienda e studio: la registrazione pubblica crea solo aziende e studi del ramo DEMO, tutti sul piano Free); le richieste già fatte si possono ancora confermare dal link (`CompanyRegisterConfirm` non cambia) e gli utenti esistenti non sono toccati. `BaseConfiguration/SignupStatusGet` (**anonimo**, restituisce solo `closed`) alimenta `BaseConfigurationService.signupsClosed()` del client: la pagina Registrazione mostra un messaggio al posto del modulo e Conferma resta spento.

---

## 6. Sottoscrizione e rinnovo (punto 6)

Flusso dalla pagina "Gestione licenze" (§10), lato soggetto (CompanyPowerAdmin per l'azienda, FinancialAdvisorPowerAdmin per lo studio):

1. **Scelta**: ambito → piano → periodicità; il prezzo è quello del listino risolto (§4.1), bloccato in `Lic_Abbonamento.PrezzoBloccato`.
2. **Pagamento** (§7) se il prezzo > 0; i piani gratuiti (Free) saltano il pagamento e creano subito l'abbonamento.
3. **Attivazione**: creato/aggiornato `Lic_Abbonamento` (`DataInizio`=oggi, `DataScadenza`=+1 mese/+1 anno), e di conseguenza l'applicativo risulta coperto (§3.4).
4. **Rinnovo**:
   - **manuale**: stessa pagina, "Rinnova", estende `DataScadenza` dalla scadenza corrente (non da oggi, per non perdere giorni);
   - **automatico** (`RinnovoAutomatico`): un **hosted service** notturno (sul modello di `StorageMaintenanceService`/`CrmReminderService`) rinnova gli abbonamenti in scadenza, crea il `Lic_Pagamento`, e in caso di esito negativo porta lo stato a `InScadenza`→`Scaduto` con avviso email.
5. **Avvisi**: a N giorni dalla scadenza (`InScadenza`) email al PowerAdmin del soggetto (riuso del servizio email dell'infrastruttura, come gli avvisi quota storage).

Ogni operazione è un metodo di servizio (`ServiceBase`), accesso DB **solo via repository**.

---

## 7. Pagamenti: gateway e modalità debug (punti 7, 8)

### 7.1 Astrazione del gateway

Interfaccia unica `IPaymentGateway` (in Infrastructure), con implementazioni intercambiabili:
- `CreditCardPaymentGateway` (provider da scegliere, §13 – tipicamente Stripe per carte);
- `PayPalPaymentGateway`;
- `DebugPaymentGateway` (§7.2).

Contratto (proposta):
```
Task<PaymentResult> StartAsync(PaymentRequest req);     // importo, valuta, soggetto, metodo, ritorno
Task<PaymentResult> ConfirmAsync(string gatewayRef);    // callback/redirect del provider
Task<PaymentResult> RefundAsync(string gatewayRef);     // opzionale, v2
```
Il servizio licenze parla **solo** con `IPaymentGateway`: non conosce i dettagli del provider. La scelta carta/PayPal seleziona l'implementazione (factory/strategy su `Metodo`). I **secret** del provider stanno in configurazione (come `NVXAPP_Email__*`), mai nel codice.

### 7.2 Modalità debug (punto 8)

Flag di configurazione (es. `NVXAPP_Payments__Debug=true`) che fa risolvere l'`IPaymentGateway` al **`DebugPaymentGateway`**:
- **implementazione (10/11/2026)**: `Payments:Debug` in `appsettings.json`, per ora `true` anche in Production (vedi §15.3);
- esegue **tutto il giro** (crea `Lic_Pagamento`, aggiorna l'abbonamento, chiude il flusso) **senza chiamare alcun provider né muovere denaro**;
- marca il pagamento con `Debug=true` e `Stato=Debug`, così lo storico resta distinguibile;
- serve per demo, test end-to-end e sviluppo senza credenziali reali.

> Analogo alla regola "email nel server di prova con host vuoto": in debug il giro si completa ma **nessuna transazione reale** parte. Da tenere coerente nel server di prova.

### 7.3 Sicurezza e idempotenza

- Mai fidarsi dell'importo dal client: il server ricalcola il prezzo dal listino risolto.
- Callback del provider verificati (firma/webhook) e **idempotenti** (un rinnovo non deve contare due volte): chiave sul `RiferimentoGateway`.
- Rilevante per `piano-security.md` (auth/authz): gli endpoint di pagamento richiedono il ruolo PowerAdmin del soggetto e verificano l'appartenenza, mai l'id soggetto dal client.

### 7.4 PayPal (17/11/2026)

`PayPalPaymentGateway` (`License/Payment/PayPalPaymentGateway.cs`), API REST **Orders v2** con pagamento ospitato da PayPal.

**Configurazione** (`Payments:PayPal` in `appsettings.json`, secret mai nel repository):
- `Mode`: `sandbox` (conti di prova di developer.paypal.com, denaro finto) o `live`;
- `ClientId`, `Secret`: variabili d'ambiente `NVXAPP_Payments__PayPal__ClientId` e `NVXAPP_Payments__PayPal__Secret`. Windows (Visual Studio, IIS): `docs/imposta-variabili-nvxapp.ps1` o la copia locale `*.segreti.ps1`. Docker: `DockerLocale.env` / `DockerVps.env` (modello `.env.example`), passate dal `docker-compose.yml` (anche `NVXAPP_Payments__PayPal__Mode`, predefinito `sandbox`). Vedi `ANALISI_INFRASTRUCTURE_DOCKER.md` §8;
- `BrandName`: nome mostrato sulla pagina PayPal;
- `SandboxBuyer` (17/11/2026, solo per le prove): `Users` (nomi utente separati da virgola, es. `CompanyPowerAdmin_1_1_1`), `Email` e `Password` del conto "personal" della sandbox (variabili `NVXAPP_Payments__PayPal__SandboxBuyer__Email` / `__Password`). Con PayPal in sandbox e l'utente collegato nell'elenco, `LicenseStatusGet` restituisce `ContoProvaPayPal` e la Gestione licenze mostra email e password, ciascuna con il pulsante **Copia**, sotto le note dei pagamenti (debug, sandbox, attesa del pagamento): restano visibili mentre si paga nella finestra di PayPal (17/11/2026; prima erano nella pagina di sottoscrizione, che si lascia all'apertura della finestra). Con `Mode = live` non si mostrano mai.

**Scelta del gateway** (`PaymentGatewayResolver`, per metodo): un gateway reale configurato per il metodo vince sempre; altrimenti, con `Payments:Debug = true`, quello di debug. Con le chiavi PayPal, quindi, **PayPal passa dal provider vero e la carta resta simulata**. Senza chiavi tutto resta come prima (anche il deploy Docker). Il client riceve `MetodoSimulato` e `MetodoSandbox` per mostrare la nota giusta per il metodo scelto.

**Flusso**:
1. `LicenseSubscribe` / `LicenseRenew`: il server crea l'ordine (intent `CAPTURE`, importo dal listino, `custom_id` = abbonamento) e restituisce `RedirectUrl`. Il pagamento resta `InAttesa` con `RiferimentoGateway` = id dell'ordine; la nuova sottoscrizione resta `InAttesa`, il rinnovo non tocca ancora l'abbonamento (il periodo è sul pagamento).
2. Il login del client vive **solo in memoria**: un redirect a pagina intera lo perderebbe. PayPal si apre quindi in una **finestra a parte**, aperta nello stesso clic (`ProviderCheckoutService`), mentre l'app resta sulla Gestione licenze ad aspettare.
3. PayPal riporta la finestra su `assets/pagamento-ritorno.html?pagamento=ok|annullato&token=<ordine>`: la pagina statica passa l'esito all'app con un `BroadcastChannel` (funziona anche se PayPal stacca `window.opener`) e prova a chiudersi.
4. L'app chiama `LicensePaymentConfirm` con la sua sessione → `LicenseSubscriptionManager.ConfirmPaymentAsync`:
   - si chiede **sempre** a PayPal lo stato dell'ordine; se è approvato lo si incassa (capture, `PayPal-Request-Id` fissa sull'ordine): anche un "annullato" con ordine già approvato viene incassato, così un pagamento fatto non si perde;
   - `Completato` si applica **una sola volta** (UPDATE condizionato sul pagamento): nuova sottoscrizione → `Attiva`, cambio piano come `SubscribeAsync`, attivazione degli applicativi dell'azienda (§15.6); rinnovo → periodo del pagamento;
   - annullato e ordine non approvato → pagamento `Fallito`, nuova sottoscrizione `Annullata`;
   - non ancora approvato o incasso in verifica (`PENDING`) → resta in attesa.
5. **Verifica pagamento** (Gestione licenze, accanto agli abbonamenti `InAttesa` e nel riquadro di attesa): la stessa conferma sull'ultimo pagamento in attesa dell'abbonamento. Copre la finestra chiusa, bloccata dal browser (c'è anche "Apri la pagina di pagamento") o l'esito perso.

**Sicurezza**: `LicensePaymentConfirm` solo per il PowerAdmin del soggetto e solo sui pagamenti dei suoi abbonamenti; l'URL di ritorno indicato dal client è accettato solo se è sullo stesso sito (`App:PublicUrl` o origine della richiesta), altrimenti si usa la pagina statica.

**Limiti**:
- niente rinnovo automatico con PayPal (la manutenzione notturna salta i gateway reali: servirebbero le subscription PayPal);
- niente webhook: senza ritorno nell'app il pagamento si chiude con "Verifica pagamento" (l'ordine approvato e non incassato non addebita nulla);
- al rinnovo confermato prezzo e limiti restano quelli già sull'abbonamento (la nuova fotografia del piano non è salvata finché il pagamento è in attesa);
- in `live` serve un conto PayPal Business e l'app approvata per il live.

---

## 8. Inibizione delle funzioni a licenza scaduta (punto 9)

Le funzioni da inibire **non sono pianificate**: qui si predispone solo il **gancio unico**, già pronto quando si deciderà cosa bloccare.

### 8.1 Il punto di verità

Servizio `ILicenseGuard` (Infrastructure):
```
Task<LicenseState> StateAsync(int idCompany, ApplicationType ambito);
// LicenseState: Licensed / Grace / Expired / NotSubscribed
```
Risolve con la regola del §4.3: abbonamento proprio della Company e abbonamento dello studio con `DisponibileSuCompany`. Se valgono entrambi vince il piano più alto. Se non ce n'è nessuno, la funzione non è coperta. Tiene conto di `DataScadenza` e di un eventuale periodo di **grace** (giorni dopo la scadenza in cui si avvisa ma non si blocca).

### 8.1.1 Metodi vero/falso sul livello di licenza (deciso il 09/11/2026)

Poiché cosa distingue Free, Standard e Pro non è ancora definito (§5), `ILicenseGuard` espone metodi che rispondono **solo vero/falso** sul livello. Le funzioni li usano dove serve una differenza tra livelli, senza conoscere abbonamenti, listini o studio:

```
Task<LivelloLicenza?> LevelAsync(int idCompany, ApplicationType ambito);   // null = nessuna licenza valida

Task<bool> IsLicensedAsync(int idCompany, ApplicationType ambito);   // qualsiasi livello valido, anche Free
Task<bool> IsFreeAsync(int idCompany, ApplicationType ambito);       // livello effettivo esattamente Free
Task<bool> IsStandardAsync(int idCompany, ApplicationType ambito);   // livello effettivo esattamente Standard
Task<bool> IsProAsync(int idCompany, ApplicationType ambito);        // livello effettivo esattamente Pro
Task<bool> HasAtLeastAsync(int idCompany, ApplicationType ambito, LivelloLicenza minimo);   // es. Standard o superiore
```

- Il **livello effettivo** è quello risolto dalla regola del §4.3 (proprio, dello studio o Cumulativo, vince il più alto). Una licenza **scaduta** oltre la grace vale come nessuna licenza: tutti i metodi rispondono `false` e `LevelAsync` risponde `null`. Durante la grace i metodi rispondono come se fosse valida.
- `HasAtLeastAsync` è il metodo da preferire nelle funzioni ("questa cosa richiede almeno Standard"): resta corretto anche se un domani un livello superiore sostituisce o si aggiunge a quelli attuali. `IsFree`/`IsStandard`/`IsPro` servono per i casi in cui conta il livello esatto (es. messaggi o pulsanti "passa a Pro").
- Per lo **studio** (funzioni lato studio, `FinancialAdvisorApplication`) ci sono gli stessi metodi con il prefisso `Studio` e `idFinancialAdvisor` (es. `StudioLevelAsync`, `StudioHasAtLeastAsync`): due metodi con un solo `int` non si possono distinguere per sovraccarico.
- **Frontend**: il livello effettivo per ambito viene caricato in `UserLoad` insieme agli applicativi attivi; `AuthService` espone gli equivalenti sincroni (`licenseLevel(app)`, `isLicensed(app)`, `isFree(app)`, `isStandard(app)`, `isPro(app)`, `hasLicenseAtLeast(app, livello)`) per menu e pulsanti. Il server ricontrolla sempre con `ILicenseGuard`: il frontend serve solo a mostrare o nascondere.
- Finché il sistema licenze non è attivo (prima della Fase 4 o con abbonamenti non ancora migrati) i metodi devono avere un **comportamento neutro configurabile** (proposta: rispondere come `Pro`), così aggiungere un controllo a una funzione non blocca nessuno prima del tempo.

### 8.1.2 Metodi sui limiti (09/11/2026, rivisto il 10/11/2026)

Sempre in `ILicenseGuard`, con le regole del §5.1:

```
// utenti (Presenze)
Task<int?> CompanyUserLimitAsync(int idCompany);   // limite della licenza Presenze; null = illimitati o Presenze non coperte
Task<int>  ActiveUsersAsync(int idCompany);        // utenti non disabilitati dell'azienda
Task<bool> CanAddUserAsync(int idCompany);
Task<int?> MaxUsersAsync(int idCompany, ApplicationType ambito);          // solo Presenze ha un limite utenti
Task<bool> IsWithinUserLimitAsync(int idCompany, ApplicationType ambito);

// clienti (CRM)
Task<int?> ClientLimitAsync(int idCompany);        // limite della licenza CRM; null = illimitati o CRM non coperto
Task<int>  ActiveClientsAsync(int idCompany);      // clienti attivi (Cliente o Entrambi) nello schema Common dell'azienda
Task<bool> CanAddClientAsync(int idCompany);
Task       EnsureCanAddClientAsync(int idCompany); // messaggio per l'utente se il limite e' raggiunto
bool       ContaComeCliente(Az_Cliente? cliente);  // attivo e non solo fornitore

// spazio (Documentale)
Task<LicenseStorageQuota?> StorageQuotaAsync(int idCompany);   // quota della licenza; null = nessuna copertura (licenze spente: illimitato; accese: quota zero)
```

- Per gli utenti dello studio: `StudioUserLimitAsync`, `StudioActiveUsersAsync`, `StudioCanAddUserAsync`, `StudioMaxUsersAsync` (limite della licenza Presenze dello studio).
- Frontend: `UserLoad` porta per funzione i tre limiti, il limite utenti (`userLimit`, `canAddUser`) e il limite clienti (`clientLimit`, `canAddClient`); `AuthService` espone `maxUsers(app)`, `canAddUser()`, `clientLimit()`, `canAddClient()`, `maxStorageMB()`.
- Con il comportamento neutro (sistema licenze non attivo) tutti i limiti sono illimitati.

### 8.2 Dove si applica (tre livelli, da attivare quando si pianifica)

1. **Attivazione applicativi** (`CompanyApplicationService`): un abbonamento scaduto porta `CompanyApplication.Active` a bloccato (o un sotto-stato "sospeso per licenza"), riusando il meccanismo che **già** blocca l'accesso agli applicativi non attivi (`TenantSchemaAccessor`). È il blocco più "forte" e gratis: la funzione sparisce come un applicativo spento.
2. **Backend per-azione** (granularità fine, futura): attributo/filtro `[RequiresLicense(ApplicationType.Crm)]` sui controller che interroga `ILicenseGuard`; su `Expired` → messaggio utente dedicato (non un 500).
3. **Frontend**: estendere `AuthService.hasApplication` con lo stato licenza (es. `isLicensed(app)`), così il menu e i pulsanti mostrano lo stato "scaduto / rinnova" invece di sparire di colpo, con link alla pagina licenze.

### 8.3 Distinzione importante

"Scaduto" (licenza) è **diverso** da "nascosto per scelta" (`CompanyMenuRestriction`) e da "non attivato" (`CompanyApplication`). I tre stati coesistono: la UI deve dire *perché* una funzione non c'è (non attivata / non licenziata-scaduta / nascosta dall'admin).

---

## 9. Registrazione: scelta del tipo di soggetto (punto 1)

Oggi la registrazione pubblica crea solo aziende (§1.4). Serve introdurre la scelta **Company / FinancialAdvisor**:

- **Frontend** (`register-page.component.ts`): aggiungere un selettore "Mi registro come **Azienda** / **Studio (consulente)**" in cima al form; i campi comuni restano, cambiano etichette e (eventualmente) i nomi admin predefiniti.
- **Backend** (`RegistrationService`): `CompanyRegistrationRequest` acquisisce un campo `TipoSoggetto`; alla conferma, se `FinancialAdvisor`, creare uno **studio** (sotto il Dealer DEMO) invece di un'azienda, riusando il CRUD esistente (`AccountService.FinancialAdvisorPut` invece di `CompanyPut`).
- **Collegamento con le licenze**: dopo la conferma, il soggetto parte **senza licenza** (o con il piano **Free** dell'ambito, se previsto) e viene portato alla pagina "Gestione licenze" per sottoscrivere.

Da decidere (§13): se la registrazione di uno Studio dallo showcase pubblico sia davvero voluta (oggi gli studi li crea il Dealer/SuperUser) o se la scelta serva solo a instradare la licenza.

---

## 10. Menu e UI (punto 10)

### 10.1 Voce di menu

Sotto **Assistenza** (`Pages4Support` in `main-menu-infrastructure.service.ts`, dove stanno già ticket, documenti AI, manuale).
**Implementazione (09/11/2026): due voci invece di una**, perché le due pagine sono molto diverse: **"Gestione licenze"** (`/licensemanagement`, azienda e studio) e **"Listini licenze"** (`/licensecataloglist`, SuperUser e centro; dalla pagina il SuperUser apre le Impostazioni licenze). Dal 10/11/2026 **entrambe stanno nella sezione Accesso** (visibili dopo il login a chi ha uno di quei ruoli), non più sotto Assistenza. Il contenuto per ruolo resta quello previsto (il server ricontrolla i permessi):
  - **SuperUser**: gestione listini globali + abilitazione Dealer;
  - **DealerPowerAdmin** (se `PuoGestireListini`): gestione dei propri listini;
  - **CompanyPowerAdmin / FinancialAdvisorPowerAdmin**: stato licenze del proprio soggetto, sottoscrivi/rinnova, storico pagamenti.
- `MainMenuItem` con `roles` adeguati; essendo in Assistenza è in fondo, visibile ai soggetti collegati.

### 10.2 Pagine (Angular, `BasePageConfirmCancelComponent`)

- **Listini** (SuperUser/Dealer): elenco listini per TipoSoggetto/Ambito, modifica piani e prezzi, flag `DisponibileSuCompany`. Sul modello di `/storageplanlist`.
- **Gestione licenze del soggetto**: stato per ambito (Attivo/In scadenza/Scaduto), pulsante Sottoscrivi/Rinnova, scelta piano+periodicità, avvio pagamento, storico `Lic_Pagamento`.
- Lingua attiva (transloco, chiavi `menu.*`/`pages.*`), pulsanti predefiniti del progetto.

---

## 11. Multi-tenant e impatti sui contesti

- Tutte le `Lic_*` stanno in `public` (trasversali ai tenant): nessuno schema per-azienda, nessuna FK dagli schemi applicativi verso di loro.
- I contesti applicativi **non** referenziano le `Lic_*`: l'inibizione (§8) passa dall'infrastruttura (`ILicenseGuard`, `CompanyApplication`), non da query cross-schema.
- Migration nel `PublicDbContext` (Infrastructure). Nessun impatto sugli schemi `tenant_*`.

---

## 12. Autorizzazioni (riepilogo)

| Azione | Chi |
|---|---|
| Definire listini globali, abilitare Dealer | SuperUser |
| Definire listini propri | DealerPowerAdmin del centro, se abilitato |
| Sottoscrivere/rinnovare per l'azienda | CompanyPowerAdmin dell'azienda |
| Sottoscrivere/rinnovare per lo studio | FinancialAdvisorPowerAdmin dello studio |
| Vedere stato licenze | PowerAdmin/Admin del soggetto |

Regola ferma: ruoli e appartenenza dal **token**, mai dal client (come `ApplicationActivationAuthorizer`). Riuso di `IApplicationActivationAuthorizer` dove possibile.

---

## 13. Punti aperti (da decidere con l'utente prima di implementare)

**Modello e listini**
1. Prezzo come due colonne (Mensile/Annuale) sul piano, o tabella figlia per più periodicità? (proposta: due colonne)
2. Cumulativo come `Ambito` con prezzo proprio o come bundle/sconto sui singoli? (proposta: `Ambito` a sé)
3. Valuta unica (EUR) o multi-valuta? (proposta: EUR)
4. ~~I piani portano già **limiti/capability** (es. quote), o solo prezzo/accesso in v1?~~ **Deciso il 09/11/2026 (§5, §5.1, §8.1.1, §8.1.2)**: tre livelli fissi Free (0 €) / Standard (*x*) / Pro (*y*), con limite utenti parametrico Free 10 / Standard 50 / Pro illimitati. Le altre differenze tra i livelli si decideranno strada facendo; intanto si predispongono i metodi vero/falso sul livello di licenza e sul limite utenti.

**Attivazione e licenze**
5. La sottoscrizione **attiva automaticamente** l'applicativo, o resta la doppia azione (SuperUser/Dealer attiva + licenza copre)?
6. Periodo di **grace** dopo la scadenza (giorni in cui si avvisa ma non si blocca)? Durata?
7. ~~Ereditarietà studio→aziende (punto 12): **piena** o **a tetto**?~~ **Deciso il 09/11/2026 (§4.3)**: copertura piena e automatica di tutte le aziende dello studio, prezzo fisso, upgrade autonomo dell'azienda a un piano superiore.

**Registrazione e pagamenti**
8. La registrazione pubblica di uno **Studio** è voluta, o la scelta serve solo a instradare la licenza? (punto 1)
9. Provider carte: **Stripe** o altro? PayPal con quale SDK/flow (redirect/REST)?
10. Rimborsi/upgrade-downgrade a metà periodo: in v1 o rimandati?

**Perimetro v1**
11. Fatturazione/documenti fiscali: fuori dalla v1? (proposta: sì, fuori)
12. Quali funzioni inibire a scadenza (punto 9): confermato che si predispone solo il gancio e si rimanda la scelta?

---

## 14. Fasi di implementazione (bozza, dopo le decisioni §13)

**Fase 0 – Modello (Infrastructure_Dev)**
- Entità `Lic_Listino`, `Lic_Piano`, `Lic_Abbonamento`, `Lic_Pagamento`; enum `TipoSoggetto`, `Periodicita`, `LivelloLicenza`, stati; `Lic_Piano.MaxUtenti`, `Lic_Abbonamento.MaxUtentiBloccato`, chiavi `AppSetting` `Licenze_MaxUtenti_*` con i valori predefiniti (§5.1); flag `Dealer.PuoGestireListini`; repository `Repositories/Public`; migration `PublicDbContext`.

**Fase 1 – Listini (SuperUser/Dealer)**
- Servizi + controller di gestione listini e piani; `ILicenseCatalogResolver` (§4.1); pagina Angular listini (sul modello `/storageplanlist`); autorizzazioni.

**Fase 2 – Sottoscrizione senza pagamento reale**
- `Lic_Abbonamento`, flusso sottoscrivi/rinnova con **`DebugPaymentGateway`** (§7.2); pagina "Gestione licenze" del soggetto; voce menu Assistenza; hosted service dei rinnovi/avvisi.

**Fase 3 – Pagamenti reali**
- `IPaymentGateway` + Stripe/PayPal; webhook idempotenti; configurazione secret; coerenza col server di prova (debug di default).

**Fase 4 – Inibizione (quando pianificata)**
- `ILicenseGuard` con i metodi vero/falso sul livello (§8.1.1) e sul limite utenti (§8.1.2) e gli equivalenti in `AuthService`; controllo del limite in `AccountService.UserCompanyPut` e contatore utenti nelle pagine; aggancio a `CompanyApplicationService`/`TenantSchemaAccessor`; attributo `[RequiresLicense]`; stato licenza in `AuthService`/menu; messaggi utente dedicati.

**Fase 5 – Registrazione per tipo soggetto (punto 1)**
- Selettore in `register-page`; `TipoSoggetto` in `CompanyRegistrationRequest`; instradamento Studio/Azienda in `RegistrationService`.

---

## 15. Stato dell'implementazione (09/11/2026)

Implementato su **Infrastructure_Dev**: Fasi 0, 1 e 2, `ILicenseGuard` (§8.1, §8.1.1, §8.1.2) e il controllo del limite utenti. Verificato con una build del server e del client e con una prova completa delle API su un database PostgreSQL di prova (35 controlli: listini, sottoscrizione Free e a pagamento in debug, cambio piano, rinnovo, copertura dello studio, limite utenti, permessi), più rinnovo automatico e scadenza dalla manutenzione notturna.

### 15.1 Cosa c'è

| Parte | Dove |
|---|---|
| Entità ed enum | `nvxapp.server.data/Entities/Public/Lic_*.cs`, `LicenseEnums.cs`; `Dealer.PuoGestireListini` |
| Tabelle, indici, impostazioni | `PublicDbContext_Infrastructure.cs` (`Gen_License`), migration `Licenses` |
| Repository | `Repositories/Public/Lic_*Repository.cs` |
| Punto di verità | `License/LicenseGuard.cs` (`ILicenseGuard`) |
| Risoluzione del listino (§4.1) | `License/LicenseCatalogResolver.cs` |
| Sottoscrizione, rinnovo, scadenza, avvisi | `License/LicenseSubscriptionManager.cs` |
| Pagamenti | `License/Payment/PaymentGateway.cs` (`IPaymentGateway`, `DebugPaymentGateway`, `IPaymentGatewayResolver`), `License/Payment/PayPalPaymentGateway.cs` (§7.4); client `provider-checkout.service.ts`, `assets/pagamento-ritorno.html` |
| API | `License/LicenseService.cs`, `Controllers/Infrastructure/LicenseController.cs` |
| Manutenzione notturna | `nvxapp.server/Utility/LicenseMaintenanceService.cs` (dopo le 3: rinnovi automatici, scadenze, avvisi) |
| Limiti per funzione (§5.1) | utenti: `AccountService.UserCompanyPut` / `UserFinancialAdvisorPut`; clienti: `Az_ClienteService` e ramo CRM; spazio: `StorageQuotaService` |
| Stato per il client | `UserLoad` → `userData.license`; `AuthService` (`isLicensed`, `isFree`, `isStandard`, `isPro`, `hasLicenseAtLeast`, `maxUsers`, `isWithinUserLimit`, `canAddUser`) |
| Pagine | `license-catalog-list`, `license-catalog-edit`, `license-settings`, `license-management`, `license-subscribe`; contatore e blocco nell'elenco utenti dell'azienda |
| Testi | `InfrastructureMessages*.resx` (server), `assets/i18n/infrastructure/*.json` (client), manuale `Manuals/infrastructure.*.md` |

### 15.2 Interruttore generale

`AppSetting` **`Licenze_Attive`**, **acceso alla creazione del database** (dal 10/11/2026; prima spento), si cambia dalla pagina Impostazioni licenze. Spento: `ILicenseGuard` risponde in modo neutro (Pro, utenti illimitati) e nessuno viene bloccato; listini e sottoscrizioni funzionano lo stesso, così si possono preparare prima di accenderlo. È il "comportamento neutro configurabile" del §8.1.1.

### 15.3 Scelte fatte sui punti ancora aperti (provvisorie, da confermare)

Dove il §13 è aperto ho scelto la soluzione più semplice e, quando possibile, parametrica:
- **Grace e preavviso** (§13.6): parametri in `AppSetting`, `Licenze_GraceGiorni` = 7 e `Licenze_AvvisoGiorni` = 10.
- **Attivazione automatica** (§13.5): **non** fatta. La licenza non tocca `CompanyApplication`; l'attivazione resta manuale di SuperUser e centro.
- **Valuta** (§13.3): solo EUR. **Cumulativo** (§13.2): funzione a sé con prezzo proprio. **Prezzi** (§13.1): due colonne sul piano.
- **Cambio piano a metà periodo** (§13.10): il nuovo piano parte da oggi e il precedente viene annullato, senza pro-rata né rimborso.
- **Rinnovo**: riparte dal giorno dopo la scadenza se la licenza vale ancora (anche nella grace), altrimenti da oggi. Al rinnovo si rifotografano prezzo, limite utenti ed etichette dal piano, se esiste ancora ed è attivo.
- **Rinnovo automatico**: la manutenzione notturna rinnova solo i piani gratuiti e, in modalità debug, quelli a pagamento. Con un provider reale i rinnovi li addebiterà il provider (subscription e webhook).
- **Avvisi di scadenza**: email ai PowerAdmin del soggetto per le licenze senza rinnovo automatico, una volta per periodo, solo se l'invio email è configurato. Le aziende coperte da uno studio non ricevono avvisi propri.
- **Listini iniziali**: nessuno precaricato (i prezzi *x* e *y* non sono ancora decisi). Il SuperUser li crea dalla pagina Listini licenze; i nuovi listini propongono i tre piani con gli utenti predefiniti.
- **Debug dei pagamenti** (deciso il 10/11/2026): **per ora acceso ovunque**, anche nei deploy Docker (Production), con `Payments:Debug = true` in `appsettings.json` (o la variabile `NVXAPP_Payments__Debug`). In Production all'avvio il log segnala che nessun pagamento è reale. Va rimesso a `false` quando arriveranno i pagamenti reali (Fase 3).
- **Cancellazioni**: gli abbonamenti spariscono con l'azienda o lo studio, i listini con il centro (piano e listino dell'abbonamento diventano null: l'abbonamento ne conserva la fotografia). I pagamenti restano.

### 15.4 Cosa manca

- **Fase 3, pagamenti reali**: **PayPal fatto il 17/11/2026** (§7.4, con conferma al ritorno e "Verifica pagamento"). Mancano la carta (es. Stripe Checkout), i webhook (`ConfirmAsync` è già idempotente sul `RiferimentoGateway`, con indice univoco) e i rinnovi automatici con il provider. Senza debug e senza un provider configurato, i piani a pagamento rispondono "metodo di pagamento non disponibile".
- **Fase 4, inibizione delle funzioni**: i metodi ci sono; nessuna funzione li usa ancora tranne il limite utenti. Manca anche il blocco tramite `CompanyApplication` alla scadenza.
- **Fase 5**: scelta Azienda/Studio nella registrazione.
- **Schermate del manuale** per le due nuove voci di menu: si rigenerano con `nvxapp.server/Tools/ManualScreenshots`.

### 15.5 Listini iniziali (10/11/2026)

All'avvio, dopo le migration, `LicenseCatalogSeeder` crea i listini globali dichiarati dai rami con `ILicenseCatalogSeed` (registrazione automatica, come gli inizializzatori di azienda). Riproducono i listini configurati il 10/11/2026:

| Ramo | Listino | Soggetto | Copre le aziende | Standard (mese/anno) | Pro (mese/anno) | Utenti Free / Std / Pro |
|---|---|---|---|---|---|---|
| Infrastructure | Piano base ALL (Cumulativo) | Studio | sì | 80 / 800 | 160 / 1600 | 10 / 50 / illimitati |
| AttendanceTracking | Piano base presenze | Studio | sì | 50 / 500 | 100 / 999,95 | 10 / 50 / illimitati |
| CRM | Piano base CRM | Studio | no | 20 / 200 | 40 / 400 | 10 / 50 / illimitati |
| DocumentManagement | Piano base documentale | Studio | sì | 30 / 300 | 60 / 600,14 | 10 / 50 / illimitati |
| Infrastructure | Piano base ALL aziende (Cumulativo) | Azienda | - | 85 / 805 | 165 / 1605 | 10 / 50 / illimitati |
| AttendanceTracking | Piano base presenze aziende | Azienda | - | 55 / 505 | 105 / 1004,95 | 10 / 50 / illimitati |
| CRM | Piano base CRM aziende | Azienda | - | 25 / 205 | 45 / 405 | 10 / 50 / illimitati |
| DocumentManagement | Piano base documentale aziende | Azienda | - | 35 / 305 | 65 / 605,14 | 10 / 50 / illimitati |

I listini per le aziende (aggiunti il 10/11/2026) sono quelli degli studi con 5 euro in più su Standard e Pro: servono alle aziende che si abbonano da sole (§4.3, §15.6).

- Ogni listino si crea **una sola volta** (segnato in `AppSetting` con `Licenze_ListinoIniziale_<TipoSoggetto>_<Ambito>`): se il SuperUser lo modifica o lo elimina non viene ricreato; se esiste già un listino globale per lo stesso tipo di soggetto e funzione non si tocca.
- Il listino di una funzione sta nel ramo della funzione (`ClientServer-Service/<ramo>/Initializer/...LicenseCatalogSeed.cs`); in Infrastructure solo il Cumulativo (`License/Seed/InfrastructureLicenseCatalogSeed.cs`).
- Un errore nella creazione non ferma l'avvio: finisce nel log.
- I **limiti** dei piani dei listini iniziali non li scrivono i rami: `LicenseCatalogSeedData.Listino` assegna i valori predefiniti della funzione del listino (`LicenseDefaults`, gli stessi del §5.1: Presenze utenti, CRM clienti, Documentale spazio, Cumulativo tutti e tre). I rami dichiarano solo listino, piani e prezzi.

### 15.6 Applicativi e licenze (10/11/2026)

Con il sistema licenze acceso un applicativo si usa solo se è **attivo** (`CompanyApplication`) **e coperto da una licenza** (propria dell'azienda, dello studio con `DisponibileSuCompany`, o cumulativa: la regola di `ILicenseGuard`, §4.3). Con il sistema spento tutto resta come prima.

- **Menu**: `UserLoad` restituisce in `activeApplications` solo gli applicativi attivi e coperti da licenza (e in `financialAdvisorApplications` quelli dello studio coperti dalla sua licenza), quindi il menu mostra le sezioni degli applicativi solo con la licenza. Dopo una sottoscrizione il client rilegge gli applicativi (`RefreshLicense`).
- **Chi attiva/disattiva** (`CompanyApplicationService.CanChangeAsync`): il SuperUser sempre; con il sistema licenze acceso, solo per gli applicativi coperti da licenza, il DealerPowerAdmin del centro e il **FinancialAdvisorPowerAdmin dello studio** dell'azienda (pagina companyedit). Con il sistema spento la regola di sempre (SuperUser e DealerPowerAdmin).
- **companyedit**: per ogni applicativo il server dice se è coperto da licenza (`Licensed`) e se l'utente può cambiarlo (`CanChange`); gli applicativi senza licenza sono disabilitati con la nota "Nessuna licenza". Il salvataggio dell'azienda salta gli applicativi che l'utente non può cambiare invece di fallire. Per un'azienda nuova la licenza è la copertura dello studio verso le sue aziende.
- **Sottoscrizione dell'azienda in autonomia**: a sottoscrizione riuscita si attivano gli applicativi coperti (Cumulativo = tutti) con schema e dati iniziali, come in companyedit (`ActivateForLicenseAsync`). Un errore nell'attivazione non annulla la sottoscrizione: l'utente riceve un avviso. Con i pagamenti reali (Fase 3) l'attivazione andrà fatta alla conferma del pagamento.
- La **scadenza** della licenza non disattiva l'applicativo: lo nasconde dal menu (non più coperto); rinnovando torna visibile.

### 15.7 Eliminazione dei pacchetti di spazio (11/11/2026)

Con la quota della licenza Documentale i pacchetti di spazio non servivano più (valevano solo senza licenza, cioè con il Documentale nascosto, o con il sistema licenze spento). Eliminati:

- entità `StoragePlan`, `IStoragePlanRepository`, colonne `CompanyStorage.IdStoragePlan` e `CompanyStorage.MaxFileMB`, impostazione `Storage_MaxFileMB` (migration `RemoveStoragePlan` di `PublicDbContext`);
- API `StoragePlanPut` / `StoragePlanDelete`, pagine `/storageplanlist` e `/storageplanedit`, messaggi `StoragePlan*`, `StorageNoPlan`, `StorageFileTooLarge`;
- il **limite sulla dimensione del singolo file**: conta solo lo spazio totale.

Regole ora:
- quota = `ILicenseGuard.StorageQuotaAsync`;
- sistema licenze **spento**: spazio **illimitato** (`LicenseGuard.SpazioIllimitatoBytes`, `CompanyStorageModel.Illimitato`);
- sistema licenze **acceso** e azienda **senza** licenza Documentale valida: **quota zero**, `ReserveAsync` rifiuta ogni caricamento con `StorageNoLicense` e non partono avvisi di soglia (`StorageStatus.SenzaLicenza`, `CompanyStorageModel.SenzaLicenza`). Serve perché il Documentale senza licenza è solo nascosto dal menu e le sue API non controllano la licenza (Fase 4 non fatta): con "illimitato" si sarebbe potuto caricare senza limite (correzione dell'11/11/2026);
- `/companystoragelist` mostra solo le aziende con il Documentale attivo (`CompanyApplication`) e, con il sistema licenze acceso, coperte da una licenza Documentale valida (11/11/2026: prima le non coperte comparivano con "senza licenza"); la scheda della singola azienda mostra ancora "senza licenza";
- restano la soglia di avviso (predefinita in `/storagesettings`, voce di menu del SuperUser "Impostazioni spazio", e propria dell'azienda in `/companystorageedit`), gli avvisi email, il riallineamento notturno e lo storico mensile `CompanyStorageHistory` (che ora registra la descrizione della licenza, "Spazio illimitato" o "Senza licenza Documentale").

### 15.8 Disdetta di una licenza (12/11/2026)

Richiesta: poter **disdire un piano** per non avere nel menu voci di funzioni che non servono (ad esempio un Free sottoscritto per prova).

- **Chi**: il PowerAdmin del soggetto (CompanyPowerAdmin per l'azienda, FinancialAdvisorPowerAdmin per lo studio), come sottoscrizione e rinnovo. Gli Admin vedono la licenza ma non il pulsante.
- **Cosa**: pulsante **Disdici** accanto a ogni licenza sottoscritta nella pagina Gestione licenze (`/licensemanagement`), con conferma. API `LicenseCancel` (`LicenseService.LicenseCancel` → `LicenseSubscriptionManager.CancelAsync`).
- **Effetto immediato**: l'abbonamento passa ad `Annullato` e il rinnovo automatico si spegne. Gli annullati non compaiono più nell'elenco e non coprono la funzione, quindi `UserLoad` non restituisce più l'applicativo e il client rilegge applicativi e licenza (`RefreshLicense`): le voci di menu della funzione spariscono subito (se non resta un'altra copertura: dello studio o cumulativa).
- **Nessun rimborso** del periodo residuo (come il cambio piano, §15.3); la conferma lo dice per le licenze a pagamento attive.
- **Licenza dello studio valida per le aziende** (`DisponibileSuCompany`): la disdetta toglie la copertura anche alle aziende dello studio che non hanno una licenza propria; la conferma lo avvisa.
- Disdicibili gli abbonamenti in qualunque stato tranne `Annullato`: `Attivo`, `InAttesa` (pagamento rimasto in sospeso, che altrimenti blocca una nuova sottoscrizione), `Scaduto`, `Sospeso`.
- ~~**L'applicativo non viene disattivato** (`CompanyApplication` resta com'è): come alla scadenza (§15.6) è solo nascosto; una nuova sottoscrizione lo rende di nuovo visibile, con i dati intatti.~~ **Superato dal §15.9** (12/11/2026): per l'azienda la disdetta disattiva l'applicativo ed elimina schema e dati delle funzioni rimaste senza copertura. Nessuna migration.
- Lo storico dei pagamenti resta.
- Testi: `LicenseCancelled`, `LicenseNotCancellable` (`InfrastructureMessages*.resx`), `pages.licenseManagement.cancel` / `confirmCancel*` (`assets/i18n/infrastructure/*.json`), manuale `infrastructure.*.md` (`/licensemanagement`).

### 15.9 Disdetta: notifica ed eliminazione dello schema (12/11/2026)

Richiesta: quando un piano viene disdetto, dare notifica ed eliminare lo schema corrispondente. Decisioni dell'utente (12/11/2026):
- lo schema si elimina **solo alla disdetta** (non alla scadenza: una licenza scaduta nasconde la funzione e conserva i dati, §15.6);
- l'eliminazione è **immediata**, alla conferma della disdetta;
- se disdice lo **studio**, le aziende che perdono la copertura ricevono **solo una notifica**: i loro schemi restano.

Comportamento (`LicenseService.LicenseCancel`):
- **Azienda**, sistema licenze acceso: in una sola transazione con l'annullamento dell'abbonamento, per ogni applicativo della licenza (Cumulativo = tutti) che resta **senza copertura** (nessun'altra licenza propria, dello studio con `DisponibileSuCompany` o cumulativa, `ILicenseGuard.CoverageAsync(reale: true)`), `CompanyApplicationService.RemoveForLicenseCancelAsync`:
  - disattiva l'applicativo (`CompanyApplication.Active = false`), così una nuova sottoscrizione lo riattiva e ricrea lo schema (`ActivateForLicenseAsync`);
  - elimina lo schema `tenant_<IdAzienda>_<IdApp>` con tutti i dati (`ITenantProvisioningService.DropApplicationSchemaAsync`, mai Common; in PostgreSQL il `DROP SCHEMA` si annulla con il rollback);
  - elimina scadenze e prese visione del modulo dell'azienda (`Scadenza`, `PresaVisione` in `public`, colonna `Application`);
  - azzera la cache degli inizializzatori di azienda e utenti per quell'applicativo (`CompanyInitializerRegistry.Forget`, `UserInitializerRegistry.Forget`): alla nuova attivazione i dati iniziali vengono ricreati.
- Gli applicativi ancora coperti da un'altra licenza **non si toccano**.
- **Sistema licenze spento**: nessuna eliminazione (gli applicativi si usano senza licenza); la disdetta annulla solo l'abbonamento.
- **Studio**: nessuno schema da eliminare (`FinancialAdvisorApplication` non ne ha).
- **Notifiche** (categoria nuova `licenze`, app ed email predefinite, disattivabile dalle preferenze), inviate dopo la conferma; un errore nell'invio non annulla la disdetta:
  - ai PowerAdmin del soggetto: chi ha disdetto, piano, funzione e i dati eliminati (oppure "nessun dato eliminato");
  - per una licenza dello studio valida per le aziende: ai PowerAdmin di ogni azienda dello studio che resta senza copertura per applicativi attivi, con le funzioni perse e l'indicazione che i dati sono conservati.
- **Client**: la conferma della disdetta dell'azienda avverte che i dati delle funzioni senza altra copertura vengono eliminati subito e definitivamente; dopo la disdetta la pagina mostra anche l'elenco dei dati eliminati.
- **Limiti noti**:
  - i **file su disco** dei moduli (documenti, allegati: chiavi nelle tabelle dello schema, cartelle per azienda e non per applicativo) **restano** come file orfani; vanno eliminati dai rami dei moduli prima del `DROP SCHEMA` (punto aperto in checklist);
  - in **modalità singola** (non usata: `MultiTenant = true` in configurazione e nei deploy) non c'è uno schema per azienda: si disattiva l'applicativo ma i dati restano nelle tabelle di `public`;
  - le cache degli inizializzatori sono per istanza del server: con più istanze le altre non vengono azzerate;
  - le aziende create dallo studio nascono con Presenze attivo e il suo schema anche senza licenza (`ActivateForNewCompanyAsync`): alla prima disdetta di una licenza che copre Presenze (es. Cumulativo), se non resta un'altra copertura, anche quello schema viene eliminato, compresi i dati inseriti prima della licenza.

---

### Riferimenti nel codice

- Attivazione: `nvxapp.server.service/.../CompanyApplication/CompanyApplicationService.cs`, `ApplicationActivationAuthorizer.cs`; `Entities/Public/CompanyApplication.cs`, `FinancialAdvisorApplication.cs`.
- Applicativi/tenant: `nvxapp.server.data/Infrastructure/Tenancy/ApplicationType.cs`, `TenantSchemaName.cs`, `TenantSchemaAccessor.cs`.
- Spazio del documentale: `StorageQuotaService.cs`, pagine `/storagesettings`, `/companystoragelist` (i pacchetti `/storageplanlist` sono stati eliminati, §15.7).
- Registrazione: `register-page.component.ts`, `RegistrationService.cs`, `Entities/Public/CompanyRegistrationRequest.cs`.
- Menu/auth: `main-menu-infrastructure.service.ts` (`Pages4Support`), `auth.service.ts` (`hasApplication`).
- Soggetti: `Entities/Public/{Company,FinancialAdvisor,Dealer}.cs`, `ApplicationRole.cs` (`RoleCode`).

---

## Checklist

### Limiti del piano Free e parametri (§5.2, 03/12/2026)
- [x] Valori Free 25 utenti e 250 MB in `LicenseDefaults` e nei dati iniziali di `AppSetting`; migration `AddFreeLimits` con aggiornamento dei valori già presenti solo se ancora ai vecchi predefiniti
- [x] Nuovi parametri `Licenze_MaxDomandeAI_*`, `Licenze_EmailNotifiche_*`, `Licenze_MaxFileMB_*`, `Licenze_MaxVersioni_*`; colonne su `Lic_Piano` e `Lic_Abbonamento`; `LicenseSettingsProvider`, modelli, seed dei listini
- [x] `ILicenseGuard`: `CompanyLimitsAsync` (piano più alto tra le coperture), `AiQuestionLimitAsync`, `EmailNotificationsAllowedAsync`, `MaxFileMBAsync`, `MaxVersionsAsync`, `EnsureFileSizeAsync`, `EnsureCanAddVersionAsync`
- [x] Pagine SuperUser: Impostazioni licenze e modifica del piano di listino (it, en); Gestione licenze mostra domande AI ed email
- [x] Domande AI: tabella `AiConsumoMensile`, repository con incremento atomico, `AiQuotaService`, blocco con messaggio e avviso delle domande rimaste nella chat
- [x] Email di notifica spente per i piani senza email (`NotificationSender`, avvisi spazio); email dell'account sempre inviate
- [x] Build server e client (exit code 0) e `has-pending-model-changes` del contesto Public (nessuna modifica pendente)
- [ ] Collegamento di `EnsureFileSizeAsync` e `EnsureCanAddVersionAsync` nel caricamento e nelle versioni del Documentale (ramo DocumentManagement_Dev)
- [ ] Prova in esecuzione (chat AI fino al limite, notifica senza email, pagine SuperUser nel browser) e prova della migration su un database con dati
- [x] Altri usi dell'AI in Infrastructure (riepilogo settimanale, risoluzione ticket) contati nello stesso limite tramite `ILlmClient`; comportamento dei job descritto sopra
- [x] Opzione email disabilitata nelle preferenze di notifica per i piani senza email
- [x] Parametro `MaxTokenRisposta` (Free 800, Standard 2000, Pro illimitata) per livello, su piano e abbonamento, applicato come `max_tokens` nella chat e in `ILlmClient`
- [x] (rami dei moduli) importazione dipendenti, ricetta dell'export paghe, formula con AI e spiegazione delle anomalie passano l'azienda a `ILlmClient` e gestiscono il limite raggiunto (AttendanceTracking_Dev, 03/12/2026; `ANALISI_ATTENDANCETRACKING_EXPORT_AI.md` §14)

### Configurazione di base e modalità piani (§5.3, 03/12/2026)
- [x] Tabella `BaseConfiguration` (una riga, colonne tipizzate, predefinito "Tutti i piani"), migration `AddBaseConfiguration`, repository
- [x] Servizio, controller e modelli: lettura e modifica solo SuperUser, lettura anonima della sola modalità piani
- [x] Server: con "Solo Free" sottoscrizione non Free rifiutata, rinnovo automatico non impostabile
- [x] Pagina SuperUser (`/superuser`) con il campo, un solo Conferma e un solo Annulla (it, en)
- [x] Sottoscrivi licenza e Gestione licenze con "Solo Free"
- [x] Vetrina (Home, Funzionalità, Prezzi, menu e piè di pagina) e Registrazione con "Solo Free"
- [x] Manuale it ed en; build server e client (exit code 0) e `has-pending-model-changes` Public (nessuna modifica pendente)
- [x] Dati del promotore: colonne e migration `BaseConfigurationPromoter`, validazione nel servizio, campi nel form di `/superuser` (it, en), endpoint anonimi `PublicInfoGet` e `FreePlanLimitsGet`, manuale it ed en
- [ ] Prova in esecuzione nel browser (le due modalità, SuperUser che cambia e pagine pubbliche che seguono) e prova della migration su un database con dati (anche `BaseConfigurationPromoter`)
- [ ] (AllFunction_Dev, opzionale) `register.vantaggiSoloFree` con "Tutti e sei gli applicativi"

### Altri limiti Free, pulizia export, avviso disco e interruttore iscrizioni (§5.5, 03/12/2026)
- [x] Parametri `Licenze_MaxSedi_*`, `Licenze_MaxReparti_*`, `Licenze_MaxDipendentiSenzaAccesso_*`, `Licenze_GiorniExport_*`; colonne su `Lic_Piano` e `Lic_Abbonamento` (`*Bloccato`); `LicenseSettingsProvider`, `LicenseDefaults`, `Effettivo` con la forzatura Pro, modelli e `FreePlanLimitsGet`
- [x] `ILicenseGuard`: `MaxLocationsAsync`, `MaxDepartmentsAsync`, `MaxEmployeesWithoutAccessAsync`, conteggi, `EnsureCanAddLocationAsync`, `EnsureCanAddDepartmentAsync`, `EnsureCanAddEmployeeWithoutAccessAsync`, `ExportRetentionDaysAsync`
- [x] Pagine SuperUser: Impostazioni licenze e piano di listino con i nuovi limiti; pagina legale del piano Free con le nuove righe (it, en)
- [x] Pulizia notturna degli export per piano (`JobFileCleanupService` + `IExportCleanupService`), conservazione tecnica per chi non ha azienda
- [x] Avviso disco (`DiskSpaceMonitorService`, `IDiskAlertService`, `IDiskSpaceMonitor`), soglia e stato in `BaseConfiguration`
- [x] Interruttore iscrizioni: rifiuto in `RegistrationService`, `SignupStatusGet` anonimo, messaggio nella pagina Registrazione, campi in `/superuser`
- [x] Migration `AddFreeCompanyLimitsAndSignupSwitch` (nuove colonne, `AppSetting`, valori dei piani e degli abbonamenti già presenti); build server e client (exit code 0) e `has-pending-model-changes` Public (nessuna modifica pendente)
- [x] Manuale it ed en (`/superuser`, `/legal`, `/licensecataloglist`)
- [x] (AttendanceTracking_Dev, 03/12/2026) collegati `EnsureCanAddLocationAsync` in `Az_SediService.AzSediPut` e `EnsureCanAddDepartmentAsync` in `Az_SediRepartoService.Az_SediRepartoPut`
- [x] (HumanResources_Dev, 03/12/2026) collegato `EnsureCanAddEmployeeWithoutAccessAsync` in `Hr_DipendenteService` (inserimento di un dipendente)
- [ ] Prova in esecuzione (limite raggiunto nei moduli, job notturno su file veri, notifica del disco con una soglia bassa, interruttore e messaggio nella Registrazione) e prova della migration su un database con dati

### Disdetta di una licenza (§15.8)
- [x] `LicenseSubscriptionManager.CancelAsync`: stato `Annullato`, rinnovo automatico spento
- [x] `LicenseService.LicenseCancel` (solo PowerAdmin del soggetto, abbonamento del soggetto del token) + endpoint `LicenseController.LicenseCancel` + modelli
- [x] Messaggi server `LicenseCancelled`, `LicenseNotCancellable` (it, en)
- [x] Client: modello e servizio `LicenseCancel`, pulsante **Disdici** con conferma (no rimborso, avviso aziende coperte), `RefreshLicense` per aggiornare il menu
- [x] Testi client (it, en) e manuale `/licensemanagement` (it, en)
- [x] Build server e client
- [x] Prova API su DB di prova (Infrastructure_Dev, listino Cumulativo): disdetta di un Free e di uno Standard in debug, copertura tolta, rinnovo automatico spento, annullato fuori elenco, pagamento nello storico, nuova sottoscrizione possibile; negata all'Admin, allo studio sull'abbonamento dell'azienda e su un abbonamento già disdetto
- [x] Merge nella catena (Infrastructure → rami → AllFunction), 12/11/2026
- [x] Verifica in AllFunction (moduli registrati): CRM Free compare nel menu e sparisce dopo la disdetta; col Cumulativo compaiono i sei applicativi e spariscono tutti dopo la disdetta

### Disdetta: notifica ed eliminazione dello schema (§15.9)
- [x] `ITenantProvisioningService.DropApplicationSchemaAsync` (uno schema, mai Common)
- [x] `CompanyApplicationService.RemoveForLicenseCancelAsync`: applicativi senza copertura disattivati, schema eliminato, scadenze e prese visione del modulo eliminate, cache degli inizializzatori azzerata
- [x] `LicenseService.LicenseCancel`: annullamento ed eliminazione in una transazione; notifiche (categoria `licenze`) ai PowerAdmin del soggetto e alle aziende dello studio che perdono la copertura
- [x] Testi server e client (it, en), conferma con avviso di eliminazione definitiva, manuale `/licensemanagement`
- [x] Build server e client
- [x] Prova API in AllFunction (prova a secco su AllFunction_Dev + questo ramo, DB usa e getta, 29 controlli): schema CRM eliminato e applicativo disattivato alla disdetta, Common conservato, notifica al PowerAdmin; nuova sottoscrizione che ricrea lo schema con tutte le tabelle; CRM coperto anche dal Cumulativo: schema conservato e notifica "nessun dato eliminato"; disdetta del Cumulativo: restano solo gli schemi Common; disdetta dello studio: notifica all'azienda e al PowerAdmin dello studio, schema dell'azienda conservato
- [x] Merge nella catena (fino ad AllFunction, build server e client di AllFunction) e cancellazione del worktree, 12/11/2026
- [ ] (rami dei moduli) eliminazione dei file su disco dell'applicativo prima del `DROP SCHEMA`

### PayPal (§7.4, 17/11/2026)
- [x] `PayPalPaymentGateway` (Orders v2: ordine, link di approvazione, capture idempotente, token OAuth in memoria), configurazione `Payments:PayPal` (secret da variabili d'ambiente)
- [x] `PaymentGatewayResolver`: gateway reale per metodo, altrimenti debug; `MetodiSimulati` / `MetodiSandbox` nello stato
- [x] `LicenseSubscriptionManager.ConfirmPaymentAsync` (applicazione una sola volta, annullo che verifica prima con PayPal, rinnovo dal periodo del pagamento)
- [x] `LicenseService.LicensePaymentConfirm` + endpoint + modelli; URL di ritorno solo sullo stesso sito; attivazione degli applicativi alla conferma
- [x] Testi server (it, en)
- [x] Client: finestra di pagamento (`ProviderCheckoutService`), pagina statica `assets/pagamento-ritorno.html`, attesa e "Verifica pagamento" in Gestione licenze, note debug/sandbox per metodo, testi (it, en)
- [x] Build server e client
- [ ] Prova con le chiavi sandbox dell'utente: sottoscrizione, rinnovo, annullo su PayPal, finestra chiusa + Verifica pagamento
- [x] Merge nella catena (Infrastructure → rami → AllFunction, build server e client di AllFunction), 17/11/2026
- [x] Manuale `/licensemanagement` (it, en): pagamento PayPal nella finestra e "Verifica pagamento"
- [x] Conto PayPal di prova (`Payments:PayPal:SandboxBuyer`) mostrato con il pulsante Copia agli utenti di prova in sandbox, in Gestione licenze sotto le note dei pagamenti, 17/11/2026
- [ ] (più avanti) webhook PayPal, rinnovi automatici con le subscription PayPal, gateway carta

### Forzatura piano (§5.4, 03/12/2026)
- [x] Dato: colonne `ForzaturaPro`, `ForzaturaNota`, `ForzaturaDal`, `ForzaturaUtente` su `Lic_Abbonamento` + migration `LicenseForcingPro`
- [x] `LicenseGuard.Effettivo`: livello Pro e limiti Pro delle impostazioni (mai i `Max*Bloccato`), usato da `Risolvi` e `CompanyLimitsAsync`; `Forzata`/`LivelloReale` nella copertura
- [x] Letture dirette corrette: `StudioCoverageLevelAsync` e `AmbitoSuperiore` col livello effettivo; nessuna lettura diretta nei rami dei moduli
- [x] `LicenseForcingService` + controller (`LicenseForcingGet`/`LicenseForcingPut`), solo SuperUser, messaggi it/en
- [x] `UserLoad` con `Forzata`; Gestione licenze con "Pro (forzato)" accanto al piano reale
- [x] Pagina `/licenseforcing` (centro → studio → azienda, interruttore e nota per licenza, un solo Conferma/Annulla), voce di menu sotto "Sposta aziende", testi it/en
- [x] Manuale `/licenseforcing` e `/licensemanagement` (it, en)
- [x] Build server e client, `has-pending-model-changes` pulito
- [ ] Prova nel browser: forzare una licenza Standard, verificare livello Pro, limiti Pro, formule Presenze, "Solo Free", scadenza e disdetta
- [x] Merge nella catena (Infrastructure → rami → AllFunction), 03/12/2026 (AllFunction f0bc20fb)
- [x] Scelte confermate dall'utente il 03/12/2026: forzatura valida solo a licenza valida (grace compresa; una nuova sottoscrizione riparte senza forzatura, il rinnovo della stessa licenza la mantiene); nessuno storico delle forzature oltre al log; nella pagina, cambiando centro, studio o azienda le modifiche non salvate si perdono
