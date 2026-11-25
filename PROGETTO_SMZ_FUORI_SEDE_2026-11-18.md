# Progetto SMZ Fuori sede

Versione 0.4 — 18 novembre 2026. Proposta funzionale e tecnica da discutere prima dell'eventuale sviluppo del modulo. La card provvisoria Gestione missioni e la corrispondente voce nel menu laterale sono state richieste e realizzate nel codice locale, con il messaggio «Ci stiamo lavorando».

Questo documento sviluppa il [piano dell'11 settembre](PIANO_SERVIZI_FUORI_SEDE.md). Le scelte indicate come proposte non sono ancora approvate. L'utente ha autorizzato successivamente la sostituzione della card della dashboard e l'aggiunta della voce nel menu laterale; lo sviluppo delle funzioni di missione resta da valutare.

## 1. Obiettivo e decisioni confermate

Il team deve poter compilare i servizi durante una trasferta senza Internet. Al rientro, un file trasferisce i dati nel database principale di La Spezia, senza ricopiare manualmente servizi, partecipanti o immersioni.

Nella conversazione del 18 novembre l'utente ha confermato:

- **Un solo PC per tutto il team durante la trasferta.**
- **Raccolta dei soli dati da valorizzare al rientro:** nell'app fuori sede non servono importi in euro.
- **Prima un progetto dettagliato; il codice verrà valutato successivamente.**

Ne consegue che il progetto non richiede sincronizzazione fra PC sul campo né un motore autonomo per calcolare gli importi. Ore, categorie, presenze e indicatori di indennità restano dati operativi indispensabili.

## 2. Proposta di prima versione

Nome di lavoro: **SMZ Fuori sede**.

| Elemento | Proposta |
|---|---|
| Utilizzo | Applicazione Windows autonoma, offline, su un solo PC del team |
| Preparazione | La sede sceglie missione, periodo, personale e cataloghi da portare |
| Archivio sul campo | Archivio locale separato, con salvataggio e riapertura dei servizi |
| Compilazione | Servizi, presenze, immersioni, ruoli, ore individuali, esterni e supporti |
| Contabilità sul campo | Riepilogo dei dati registrati, senza importi in euro |
| Stampe | Foglio di servizio e riepilogo operativo della trasferta |
| Trasferimento | Un file contenente i servizi pronti della missione |
| Importazione | Anteprima, controllo duplicati e correzioni, backup e salvataggio completo |
| Calcoli economici | Nel gestionale principale con le regole contabili di sede |

Si propone di includere le stampe già nella prima versione, da confermare con chi userà il programma. Tablet, telefoni, cloud, collegamento diretto al database di sede e lavoro contemporaneo su più PC sono possibili evoluzioni esterne a questa prima versione.

## 3. Flusso completo

```mermaid
flowchart LR
    A[La Spezia: prepara missione] --> B[File di preparazione]
    B --> C[PC del team: compila e salva offline]
    C --> D[Controlla i servizi pronti]
    D --> E[File di rientro]
    E --> F[La Spezia: anteprima e verifiche]
    F --> G[Backup e importazione]
    G --> H[Servizi e dati per la contabilità]
    G --> I[Ricevuta di importazione]
    I --> J[PC del team: conferma acquisizione e archivia missione]
```

La creazione del file di rientro non significa che il database principale abbia già ricevuto i dati. Solo la ricevuta prodotta dopo il salvataggio in sede conferma l'acquisizione.

### 3.1 Prima della partenza

1. Un amministratore apre **Gestione missioni → Prepara missione** nel gestionale principale.
2. Indica descrizione, destinazione, date previste e responsabile del team.
3. Seleziona il personale da includere, sempre ordinato per qualifica.
4. Controlla i cataloghi operativi e la dotazione di mezzi necessari.
5. Crea il file di preparazione e lo trasferisce sul PC del team.
6. Il team lo apre nell'app dedicata e verifica nominativi, periodo e possibilità di salvare un servizio di prova con dati fittizi prima dell'impiego reale.

Il test fittizio deve usare una missione di prova separata: non deve finire nel pacchetto operativo.

### 3.2 Durante la trasferta

1. Il compilatore apre la missione e sceglie **Nuovo servizio** oppure **Duplica servizio**.
2. Registra testata, presenti, immersioni, incarichi e dati individuali.
3. Salva la bozza anche se è ancora incompleta.
4. Usa **Controlla servizio** per vedere dati mancanti e incongruenze.
5. Quando il servizio è completo, lo imposta come **Pronto per il rientro**.
6. Può stamparlo e produrre il riepilogo operativo.
7. Esegue una copia di sicurezza sul supporto separato disponibile.

### 3.3 Al rientro

1. Il team crea il file di rientro con i servizi pronti.
2. Un amministratore di sede apre **Importa servizi fuori sede**.
3. Il programma legge il file senza registrare servizi o modificare cataloghi.
4. Presenta elenco servizi, abbinamenti, avvisi, correzioni e mesi interessati.
5. L'amministratore risolve le anomalie o annulla l'operazione.
6. Dopo la conferma, il programma esegue un backup verificabile e importa tutto in una sola transazione.
7. Mostra l'esito e produce una ricevuta riutilizzabile sul PC del team.
8. Il team conserva l'archivio della missione fino alla verifica dell'acquisizione e della copia di sicurezza di sede.

## 4. Missione e gestione del periodo

Una missione riunisce più servizi, anche su mesi o anni diversi. La prima versione prevede una sola missione attiva nell'app del team; quelle concluse restano consultabili fino alla pulizia concordata.

| Campo | Comportamento proposto |
|---|---|
| Identificativo missione | Generato una volta dalla sede; non cambia se il file viene copiato |
| Descrizione e destinazione | Visibili nell'intestazione della missione |
| Date previste | Proposte nella compilazione; date esterne al periodo producono un avviso |
| Responsabile | Persona del personale selezionato, distinta dal compilatore materiale |
| Personale autorizzato | Elenco predisposto dalla sede, con i dati minimi |
| Sede di origine | Identità stabile dell'archivio principale, distinta dal percorso del file DB |
| Postazione assegnata | Una sola postazione operativa; eventuale sostituzione gestita come recupero |
| Stato missione | Preparata, in compilazione, consegnata, acquisita, archiviata |

Una missione acquisita può avere una correzione successiva: il programma deve rendere visibile che esistono nuovi dati da consegnare. Lo stato della missione si ricava dagli stati dei servizi e delle ricevute, non da un solo flag manuale.

L'intervallo previsto non deve impedire di registrare una proroga effettiva. L'anomalia viene evidenziata al rientro. Il giorno annuale del servizio si calcola sulla sua data, compresi gli anni bisestili.

## 5. Dati che escono dalla sede

| Dati | Inclusione proposta |
|---|---|
| Personale interno | Solo i nominativi assegnati alla missione |
| Identificazione | PerID, cognome, nome, qualifica; decorrenza qualifica per l'ordinamento |
| Identificazione per le stampe | Matricola e numero brevetto solo se richiesti dai modelli adottati |
| Profilo operativo | Informazioni essenziali per distinguere SMZ, sanitari e supporti |
| Cataloghi | Località, scopi, mezzi, apparati, fasce, categorie, gruppi e ruoli |
| Regole di compilazione | Versione dei controlli compatibili e vincoli operativi necessari |
| Tariffe e importi | Non inclusi: valorizzazione al rientro |
| Credenziali del gestionale | Non incluse |
| Visite e informazioni sanitarie | Non incluse |
| Storico anagrafico e contabile | Non incluso |
| Database completo | Non incluso |

Il pacchetto di preparazione contiene l'elenco minimo del personale, non l'intera scheda anagrafica. Le visite non diventano un requisito per compilare o importare servizi.

Per un interno aggiunto dopo la partenza si propone un'integrazione missione preparata dalla sede. Se non è disponibile, il nominativo può essere annotato come persona da identificare: il servizio si salva in bozza, ma non si importa come interno fino alla risoluzione. Non si inventano PerID e non si trasforma automaticamente la persona in esterno.

## 6. Navigazione e schermate

### Accesso dalla dashboard del gestionale principale

Modifica richiesta il 18 novembre e realizzata nel codice locale: la card **Gestione missioni** sostituisce **Amministrazione** nella dashboard e, al clic, mostra **Ci stiamo lavorando**. La card ha un'icona a valigia e mantiene la visibilità riservata agli amministratori. Il nome dell'app separata può restare SMZ Fuori sede.

Contenuto della card e destinazione futura proposta:

- titolo: **Gestione missioni**;
- sottotitolo: **Preparazione, servizi e rientro**;
- al clic, oggi: messaggio **Ci stiamo lavorando**;
- apertura futura proposta: elenco delle missioni con stato, periodo e responsabile;
- azioni future nella sezione: **Prepara missione**, **Apri missione**, **Importa rientro**, **Storico e ricevute**.

La card mantiene il posto dell'attuale card Amministrazione. **Amministrazione** resta raggiungibile dal menu laterale per account, cataloghi e tariffe. Anche la voce **Gestione missioni** è stata aggiunta al menu laterale, prima di Amministrazione, con la stessa icona a valigia e il messaggio **Ci stiamo lavorando** al clic. La voce mantiene i permessi della card ed è riconoscibile tramite il suggerimento anche quando il menu mostra soltanto le icone.

L'accesso alla futura sezione segue i permessi amministrativi proposti nella sezione 10; il profilo Base conserva la navigazione attuale. La card e la voce laterale provvisorie non navigano alle impostazioni e non aprono funzioni di missione. L'aggiunta della sezione funzionale Gestione missioni resta parte del progetto futuro.

### 6.1 Apertura e missione

Pulsanti **Apri preparazione missione**, **Riprendi missione**, **Ripristina copia**. Dopo l'apertura vengono mostrati destinazione, periodo, responsabile, numero servizi, bozze incomplete e ultima copia di sicurezza riuscita.

Un pacchetto già aperto viene riconosciuto. Una preparazione aggiornata non deve azzerare i servizi già compilati: integra o aggiorna soltanto i dati di missione compatibili, mostrando le differenze.

### 6.2 Elenco servizi

Colonne: data, numero ordine, località, presenti, immersioni, ore effettive distinte e stato. I comandi sono **Nuovo**, **Apri**, **Duplica**, **Stampa** e **Annulla servizio**.

Il riepilogo delle ore mantiene valori come `2` o `2-3`, senza sostituirli con medie o somme. Eventuali totali di lavoro del team, se richiesti, devono comparire in campi separati e con un significato esplicito.

### 6.3 Scheda servizio

La scheda segue l'organizzazione già conosciuta in SMZ:

- testata: data, numero ordine, orario, tipo, località, scopo e responsabile;
- mezzi: principale e ulteriori mezzi previsti dal servizio;
- opzioni: fuori sede, straordinario con orari, indennità OP;
- personale presente, gruppo e ruolo;
- una o più immersioni, con relativi incarichi;
- dati individuali: apparato, profondità, fascia, ore e categoria;
- SMZ esterni, supporti occasionali, attività svolta e note.

**Salva bozza**, **Controlla**, **Pronto per il rientro** e **Stampa** restano nel punto di utilizzo. Quando si chiude una scheda modificata viene richiesto di salvare o scartare le modifiche.

L'ordinamento è sempre per qualifica. Quando si usano due colonne, l'ordine scorre dall'alto in basso nella prima e poi nella seconda. La colonna Immersione mostra i numeri, la colonna Ruolo le descrizioni complete.

### 6.4 Riepilogo missione

Mostra servizi per giorno, presenze individuali, immersioni, ore registrate, straordinario e indicatori fuori sede/OP. È un controllo operativo dei dati da consegnare, non una liquidazione economica e non introduce nuove regole per il diritto alle indennità.

### 6.5 Consegna e copie

Mostra servizi pronti, bozze escluse, annullamenti, esportazioni precedenti, ricevute acquisite e ultima copia di sicurezza. **Esporta rientro** presenta esattamente i servizi inclusi e quelli esclusi.

Le azioni di recupero e copia indicano sempre data, esito e destinazione. Un errore di copia esterna non deve essere presentato come successo.

## 7. Stati e correzioni del servizio

| Stato | Modifica | Trasferimento |
|---|---|---|
| Bozza | Libera; sono consentiti campi incompleti | Non incluso nel rientro |
| Pronto per il rientro | Riapertura esplicita per correggere | Esportabile dopo validazione |
| Esportato, in attesa di acquisizione | Il contenuto esportato resta conservato; una modifica apre una revisione successiva | Il file originale resta riproducibile |
| Acquisito in sede | La ricevuta identifica la revisione acquisita | Nessuna nuova importazione dei medesimi dati |
| Correzione da consegnare | Revisione successiva collegata allo stesso servizio | Richiede confronto con la versione già in sede |
| Annullato | Storico conservato | Se già esportato, si trasferisce una richiesta di annullamento |

L'identificativo del servizio rimane uguale nelle correzioni. La revisione aumenta soltanto quando si prepara una nuova versione consegnabile: i normali salvataggi della bozza non producono decine di revisioni di scambio.

La duplicazione crea invece un servizio con un nuovo identificativo e richiede il controllo della data, del numero ordine e dei dati copiati. Non porta con sé ricevute o collegamenti di importazione del servizio originale.

## 8. Ore individuali, ruoli e dati da valorizzare

Ogni partecipazione a un'immersione conserva il proprio valore di ore. Un'autocompilazione iniziale può proporre valori comuni, ma **qualsiasi modifica salvata deve agire solo su quella cella** e sopravvivere a salvataggio, riapertura, esportazione e importazione.

Caso di riferimento: nella stessa immersione due operatori hanno rispettivamente 2 e 3 ore. Dopo ogni passaggio devono rimanere 2 e 3; il riepilogo mostra `2-3`.

Orario del servizio, durata dell'immersione e ore individuali da valorizzare sono informazioni distinte. L'app non deve ricavare automaticamente un dato dall'altro senza la regola già adottata nel gestionale.

I controlli devono permettere gli incarichi multipli previsti da SMZ e il caso di una persona con incarico in un'immersione e attività subacquea in un'altra. L'assistenza sanitaria mantiene il comportamento corrente e non viene trasformata automaticamente in partecipazione SMZ.

I cataloghi contabili servono a classificare le attività. In sede vengono applicate le tariffe e le regole ordinarie del gestionale al periodo interessato. Non si introducono nuove maggiorazioni, arrotondamenti, importi o criteri per le giornate di indennità.

Se il gestionale non consente oggi di distinguere la tariffa storica necessaria per una missione, l'anomalia deve essere risolta in sede prima della valorizzazione: questo progetto non presume l'esistenza di una gestione tariffaria per decorrenza.

## 9. Identificazione di persone e cataloghi

### 9.1 Personale interno

Il riferimento è il PerID nel contesto dell'archivio di sede che ha preparato la missione. Nome e cognome servono alla verifica visiva, non all'abbinamento automatico.

Un file destinato a un altro archivio deve essere segnalato e non importato automaticamente. Un PerID assente, un nominativo cambiato o una cessazione intervenuta durante la missione richiedono verifica esplicita; la cessazione successiva non cancella di per sé un servizio storico effettivamente svolto.

### 9.2 SMZ esterni e supporti

Gli esterni restano nella sezione del servizio prevista da SMZ, con identificativo locale stabile e i campi necessari, comprese le partecipazioni alle immersioni. Non creano anagrafiche principali, visite o scadenze.

Un esterno con lo stesso PerID numerico di un interno rimane esterno: il riferimento deve includere il tipo di persona. Non deve entrare nel libretto personale dell'interno per una coincidenza di codice.

I supporti occasionali restano una categoria separata. La loro eventuale valorizzazione e quella degli esterni seguono le regole di sede già confermate, senza nuovi automatismi economici.

### 9.3 Cataloghi e nuove voci sul campo

I pacchetti portano un riferimento di origine e una descrizione delle voci usate. I numeri locali delle righe SQLite non sono identificativi validi fra archivi diversi.

Si propone di consentire sul campo nuove descrizioni di località, scopi e mezzi, marcate come **Da verificare in sede**. All'importazione l'amministratore sceglie una voce esistente o conferma la creazione di una nuova voce. Nessun catalogo centrale viene aggiornato nella semplice anteprima.

Apparati, fasce, categorie e regole non si inventano sul campo: una voce sconosciuta resta un'anomalia da risolvere. Le voci divenute inattive rimangono rappresentabili nei servizi storici, senza riattivazione automatica.

Le descrizioni originarie restano nel contenuto di scambio conservato per il confronto. Il servizio importato usa i riferimenti centrali approvati; un'eventuale esigenza di stampare sempre le vecchie etichette richiede una scelta specifica, perché le stampe correnti leggono anche i cataloghi centrali.

## 10. Permessi proposti

La prima versione conserva i due profili del gestionale principale. Non richiede una riorganizzazione generale degli accessi.

| Operazione | Base in sede | Amministratore in sede | Incaricato sul PC del team |
|---|---|---|---|
| Gestione anagrafica | Come oggi | Come oggi | Solo lettura dei nominativi della missione |
| Preparare e integrare una missione | No | Sì | No |
| Compilare servizi della missione | No, come per le altre aree operative attuali | Sì | Sì |
| Controllare, stampare ed esportare | No | Sì | Sì, per la propria missione |
| Importare nel database principale | No | Sì | No |
| Modificare tariffe e account centrali | No | Sì | No |

**Incaricato** è qui una funzione operativa proposta per l'app separata, non un terzo ruolo già implementato nel gestionale. Non si trasferiscono password, hash o account di sede sul PC del team.

Si propone che l'app registri il nominativo del compilatore e il responsabile del servizio, con il controllo di accesso del PC Windows come primo livello. La selezione di un nominativo, da sola, non certifica chi ha operato. Un eventuale accesso locale dedicato e una distinta approvazione del responsabile restano decisioni da confermare prima dello sviluppo.

Il controllo delle operazioni deve avvenire anche nei servizi applicativi, non soltanto nascondendo pulsanti. La firma cartacea del servizio, l'accesso all'app e l'eventuale autenticazione del file sono funzioni differenti.

## 11. File da scambiare

Si propongono tre contenuti distinti, con nome leggibile per l'utente e tipo/versione verificati all'interno. Le estensioni verranno fissate con il formato definitivo.

| File | Contenuto |
|---|---|
| Preparazione missione | Missione, personale minimo, cataloghi e compatibilità |
| Rientro missione | Servizi pronti, revisioni, eventuali annullamenti e descrizioni usate |
| Ricevuta di acquisizione | Pacchetto ricevuto, servizi e revisioni acquisiti, data, esito e riferimenti di sede |

Il file di rientro contiene tutti i servizi pronti della missione, anche se già consegnati. L'importatore distingue quelli invariati da quelli nuovi o corretti. Questa proposta consente di ricreare un pacchetto completo senza affidarsi alla memoria del compilatore.

### 11.1 Identità e revisioni

Campi concettuali richiesti:

- tipo e versione del formato, versione minima del lettore;
- identità dell'archivio di sede, missione e postazione;
- identificativo del pacchetto, data di creazione e versione dell'app;
- per ogni servizio: identificativo globale stabile, revisione, azione, contenuto e impronta;
- riferimento alla revisione precedente per una correzione;
- riferimenti stabili per immersioni, interni, esterni e relative partecipazioni.

Una copia dello stesso file mantiene il medesimo identificativo di pacchetto. **Salva una copia dell'esportazione** riproduce il file già creato. Una nuova esportazione può avere un nuovo identificativo, ma i servizi invariati mantengono identità, revisione e impronta: non diventano nuovi servizi.

L'impronta deve essere calcolata su una rappresentazione definita e ripetibile dei dati operativi, escludendo dettagli come la data di esportazione. Non è sufficiente confrontare il testo JSON grezzo o gli orari dell'ultimo salvataggio.

L'orario di esportazione non stabilisce quale versione prevale: l'orologio del PC può essere errato. Le date dei servizi restano date locali, senza conversioni che possano spostare il giorno.

### 11.2 Completezza

Il contratto deve coprire tutti i campi effettivi del servizio corrente: mezzi aggiuntivi, incarichi, immersioni, partecipazioni interne ed esterne, ore individuali, OP, straordinario, note e supporti. Una matrice campo-per-campo deve confrontare modello, archivio locale, formato e modello importato prima di dichiarare completo lo scambio.

Foto, scansioni e altri allegati non sono inclusi nella prima versione. Gli identificativi tecnici rimangono nelle schermate di dettaglio o nei registri, non occupano la normale compilazione.

## 12. Importazione in sede

### 12.1 Anteprima

Una nuova procedura nel gestionale principale mostra missione, origine, periodo e servizi. Ogni servizio assume uno degli esiti **Nuovo**, **Già acquisito**, **Correzione**, **Da verificare**, **Bloccato**.

Per ogni anomalia vengono indicati servizio, persona o campo, valore ricevuto e intervento richiesto. Gli errori si distinguono dagli avvisi: l'utente non deve dover correggere una voce alla volta attraverso una sequenza di finestre.

La prima versione propone l'importazione dell'intero pacchetto valido, ignorando soltanto i servizi invariati già acquisiti. Se un servizio da modificare è bloccato, non si salva nessuna parte del pacchetto. L'eventuale importazione parziale per servizi sarà un'evoluzione, non un comportamento implicito.

### 12.2 Duplicati e correzioni

| Caso | Comportamento proposto |
|---|---|
| Stesso pacchetto già importato, stessa impronta | Mostra esito precedente; nessuna scrittura di servizi |
| Stesso identificativo pacchetto, contenuto diverso | Rifiuta il file come incoerente |
| Nuovo pacchetto con servizio invariato già acquisito | Nessun duplicato; riepilogo esplicito |
| Stesso servizio e revisione, contenuto diverso | Blocca e richiede verifica |
| Revisione nuova con versione precedente corrispondente | Mostra differenze e richiede conferma |
| Revisione vecchia dopo una correzione già acquisita | Non ripristina dati precedenti; segnala versione superata |
| Revisione con passaggi mancanti o origine precedente diversa | Blocca l'aggiornamento automatico e chiede un confronto |
| Servizio modificato anche in sede dopo l'importazione | Mostra conflitto; nessuna sovrascrittura automatica |
| Stessa data e stesso numero ordine, identità diversa | Possibile doppione da verificare, non prova di identità |
| Richiesta di annullamento di un servizio acquisito | Mostra l'effetto e richiede una scelta esplicita |

Data e numero ordine non diventano un nuovo vincolo univoco: possono esistere attività distinte nello stesso giorno. La provenienza persistente è la chiave per riconoscere lo stesso servizio.

Per rilevare modifiche in sede, il collegamento di importazione conserva sia l'impronta della revisione ricevuta sia quella dei dati effettivamente salvati dopo gli abbinamenti. Prima di sostituire un servizio si confronta il contenuto centrale corrente con quello salvato all'ultima acquisizione.

I confronti considerano l'intero servizio, compresi figli e partecipazioni. Le correzioni non usano una fusione automatica campo per campo: l'anteprima propone l'adozione della revisione ricevuta oppure il mantenimento della versione centrale, motivando la risoluzione. Una risoluzione manuale discordante viene registrata; non si dichiara una revisione acquisita integralmente quando i dati sono stati modificati dall'operatore di sede.

### 12.3 Periodi già chiusi

Prima della conferma si controllano tutti i mesi coinvolti. Per una correzione che sposta la data si controllano sia il vecchio sia il nuovo periodo.

Proposta prudente per la prima versione: **se una scrittura coinvolge una mensilità già chiusa, il pacchetto si blocca**. I servizi invariati già acquisiti non sono scritture e non bloccano da soli il pacchetto.

L'amministratore deve seguire una procedura esplicita in sede, conservando la chiusura precedente prima dell'eventuale riapertura o rigenerazione. L'importatore non esegue **Rigenera chiusura** e non riscrive elaborazioni mensili di propria iniziativa.

La modalità esatta per autorizzare un'importazione tardiva deve essere approvata prima dello sviluppo: non si presume che il gestionale disponga già di un comando completo di riapertura.

### 12.4 Salvataggio

1. Validare formato, struttura, riferimenti e dati, senza effetti sul database operativo.
2. Risolvere abbinamenti e confermare l'anteprima.
3. Impedire modifiche concorrenti tramite l'app durante il passaggio di importazione.
4. Creare e verificare il backup precedente all'importazione; se fallisce, fermarsi.
5. Aprire una sola transazione e ricontrollare conflitti, mesi e identificativi contro lo stato corrente.
6. Salvare servizi, eventuali nuove voci approvate, provenienze, revisioni e registro pacchetti nella stessa transazione.
7. Completare tutto oppure annullare tutto in caso di errore.
8. Aggiornare gli elenchi e i prospetti dei periodi aperti, senza alterare le chiusure.
9. Produrre la ricevuta dal registro persistito dell'importazione.

Se il programma si interrompe dopo il salvataggio ma prima di scrivere la ricevuta sul supporto, la ricevuta deve essere rigenerabile. Ripetere l'importazione non crea doppioni. Il fallimento dell'aggiornamento della schermata o dell'esportazione della ricevuta non deve essere confuso con il fallimento della transazione già conclusa.

Un annullamento acquisito conserva la traccia e una copia del contenuto precedente. Non equivale a cancellare la provenienza del servizio; una successiva esportazione vecchia non deve ricrearlo.

## 13. Backup e recupero sul campo

Il salvataggio locale deve essere transazionale. Il comando **Salva bozza** registra anche una compilazione incompleta; l'eventuale recupero automatico dei campi non salvati è separato dal servizio dichiarato pronto.

Si propone una copia locale versionata a fine giornata e prima di operazioni importanti, oltre al comando **Copia su supporto**. L'utente vede sempre l'ultimo salvataggio e l'ultima copia riusciti.

Il backup della missione deve comprendere archivio, preparazione, esportazioni e ricevute necessari a riprendere il lavoro. Se viene adottata una protezione con chiavi, anche il recupero delle chiavi deve essere progettato e provato su un altro PC.

L'esportazione dei servizi pronti non sostituisce il backup: può escludere bozze e informazioni locali di recupero. L'archivio di lavoro non deve essere aperto direttamente dalla chiavetta di consegna; si propone di lavorare sul disco locale e usare il supporto per le copie.

Se il PC si guasta, il responsabile ripristina l'ultima copia su una postazione sostitutiva e prosegue mantenendo le identità dei servizi. Il vecchio PC non deve continuare parallelamente come seconda postazione: eventuali file prodotti da entrambe vengono riconosciuti come revisioni concorrenti da verificare.

Il ripristino di una copia vecchia non deve riutilizzare alla cieca revisioni già consegnate. Prima di nuove correzioni si riconciliano le esportazioni e le ricevute disponibili; al rientro, l'importatore blocca comunque una stessa revisione con contenuto diverso. Un recupero senza ricevute può salvare e consegnare i dati, ma richiede verifica in sede.

## 14. Protezione dei dati proporzionata all'uso

Il piano di settembre includeva cifratura applicativa, firma, revoca e ruoli separati come requisiti estesi. Questo progetto propone di scegliere una protezione adatta al notebook locale, senza assumere che tutti quei meccanismi siano già approvati o da implementare insieme.

Punti indispensabili del progetto: dati minimi, nessuna credenziale centrale nei file, accesso limitato al PC e ai supporti, validazione completa prima di importare e recupero possibile dopo un guasto.

**Scelta da chiudere prima di fissare il formato e sviluppare i trasferimenti:** usare file su notebook e supporti protetti oppure adottare anche una busta cifrata per i singoli pacchetti. Se i file devono transitare su supporti non protetti o canali diversi, va scelto un formato protetto prima dell'uso con dati reali, compresa la gestione della password o delle chiavi di recupero.

Un'impronta da sola può rilevare corruzioni accidentali ma non certifica il mittente. Il nome della postazione e l'identificativo della missione non sono prove crittografiche di provenienza. L'eventuale requisito di autenticare il produttore del file va confermato separatamente; non si promettono firma digitale o revoca immediata mentre il PC è offline.

Il lettore deve comunque rifiutare strutture incoerenti, riferimenti ripetuti, versioni non supportate e quantità eccessive. Come valori iniziali di progetto si propongono 25 MiB per file, 500 servizi, 200 persone per servizio, 50 immersioni per servizio, 10.000 caratteri per un campo note e 250.000 elementi complessivi. Sono limiti tecnici da verificare con casi realistici, non nuovi limiti operativi approvati. Se si usa compressione, si limita anche la dimensione espansa.

Non si annotano nei registri password o contenuti personali non necessari. La pulizia della missione è manuale e successiva alla ricevuta e al backup verificato di sede; tempi e modalità di conservazione restano da concordare. Non si promette una cancellazione fisica irreversibile dal disco tramite il solo comando di rimozione dell'app.

## 15. Architettura proposta

Si propone di restare nell'ambiente Windows e WPF già usato da SMZ, con un archivio SQLite dedicato al lavoro fuori sede. La versione del runtime e le dipendenze saranno scelte all'avvio dell'eventuale implementazione e provate insieme al gestionale principale.

| Componente | Responsabilità |
|---|---|
| Gestionale principale | Preparazione missione, identità di sede, anteprima, importazione e valorizzazione |
| App SMZ Fuori sede | Compilazione, persistenza locale, controlli, stampa e consegna |
| Libreria condivisa di scambio | Contratti dei file, identità, revisioni, lettura/scrittura e controlli strutturali |
| Libreria condivisa di regole operative | Validazioni e regole della compilazione che devono coincidere nelle due app |
| Archivio locale missione | Bozze, servizi, revisioni consegnate, backup ed esiti |

La separazione deve essere graduale: estrarre soltanto quanto serve, senza rifare tutta l'applicazione o spostare il motore economico sul PC del team. I moduli condivisi non devono dipendere dalle finestre WPF.

La stampa del foglio di servizio è riutilizzabile dopo aver separato i dati necessari dalle letture dirette del repository. L'interfaccia dell'app deve avere soltanto le aree della missione: nascondere il menu del gestionale completo non costituisce una separazione sufficiente.

L'archivio dati del team deve avere una directory dedicata, separata sia dal database ordinario sia dai profili di prova. Una missione operativa non deve essere sostituita con un archivio vuoto in caso di errore di apertura.

## 16. Persistenza e migrazioni proposte

I nomi seguenti sono concettuali: lo schema definitivo verrà scritto soltanto dopo la revisione del progetto.

| Ambito | Entità | Dati principali |
|---|---|---|
| Sede | Identità archivio | Identificativo stabile, mantenuto nei backup |
| Sede | Missioni | Identità, periodo, responsabile, preparazioni prodotte |
| Sede | Pacchetti acquisiti | Pacchetto, impronta, esito persistito, autore, data, riferimento backup |
| Sede | Collegamenti servizi | Identità esterna del servizio, ID centrale, ultima revisione, impronte |
| Sede | Revisioni e risoluzioni | Contenuto precedente, contenuto ricevuto, azione e motivazione |
| Sede | Abbinamenti cataloghi | Riferimenti ricevuti e riferimenti centrali approvati |
| Team | Missione e cataloghi | Dati minimi della preparazione e integrazioni |
| Team | Servizi e dettagli | Bozze, interni, esterni, immersioni, partecipazioni e note |
| Team | Esportazioni | Contenuti congelati delle revisioni consegnate |
| Team | Ricevute e recuperi | Revisioni confermate, copie e sostituzione della postazione |

Vincoli essenziali: unicità del pacchetto acquisito, unicità del collegamento fra origine/missione/servizio e servizio centrale, unicità di ogni revisione ricevuta e riferimenti validi fra i dettagli. Il registro distingue un file ricevuto da un file effettivamente importato.

Le revisioni necessarie al confronto devono essere conservate nella transazione, non dipendere dalla presenza di un file esterno che potrebbe essere cancellato. La ricevuta può essere ricostruita dai dati persistiti.

Le migrazioni del gestionale sono additive e precedute da backup. I normali servizi esistenti restano senza provenienza esterna; non vengono assegnate identità di importazione retroattive. Il ripristino di un backup di sede preserva identità, collegamenti e registro: dopo un ritorno a una copia vecchia, i pacchetti successivi devono essere riconciliati con l'operatore prima della ripresa.

## 17. Compatibilità con lo scambio attuale

Il formato `.smzsvc` versione 1 esiste già, ma non è il formato completo della nuova missione. Non deve essere esteso cambiando silenziosamente il significato di versione 1.

Si propone un contratto di missione distinto e versionato. L'eventuale lettura dei vecchi servizi passa da un percorso esplicito **Importazione precedente**, con avviso sui limiti e controllo dei possibili doppioni. La V1 non contiene abbastanza provenienza persistente per garantire lo stesso riconoscimento delle correzioni della nuova procedura.

Non si aggiungono percorsi alternativi che consentano di evitare le nuove verifiche. Prima dell'uso reale occorre decidere se mantenere la V1 soltanto per consultazione/conversione guidata o disabilitarne l'importazione diretta.

Un pacchetto di versione futura non supportata viene rifiutato senza tentare di salvare i soli campi riconosciuti. La ricevuta viene controllata rispetto a missione, origine, pacchetto e revisioni: una ricevuta diversa non marca i dati come acquisiti.

## 18. Riscontro nel codice attuale

Verifica in sola lettura del 18 novembre 2026; non è stato eseguito un nuovo collaudo dell'applicazione.

| File | Riscontro e conseguenza |
|---|---|
| `SMZ.Conta.App/Models/AccessRole.cs` | Sono presenti Base e Amministratore; non esiste un ruolo operativo intermedio |
| `SMZ.Conta.App/ViewModels/MainWindowViewModel.Access.cs` | Gestione account e controlli amministrativi riutilizzabili per le nuove funzioni in sede |
| `SMZ.Conta.App/Models/ServizioGiornaliero.cs` | Esistono immersioni, partecipazioni esterne, ore individuali, mezzi aggiuntivi e indicatori contabili |
| `SMZ.Conta.App/Models/ServizioScambioPackage.cs` | V1 per un servizio con PackageId, ma senza copertura completa degli esterni |
| `SMZ.Conta.App/Data/ServizioScambioService.cs` | Esporta/importa V1; non registra il PackageId per impedire duplicati |
| `SMZ.Conta.App/ViewModels/MainWindowViewModel.Services.cs` | Dopo l'import attuale aggiorna i dati e avvia il backup; il nuovo flusso richiede il backup prima |
| `SMZ.Conta.App/ViewModels/MainWindowViewModel.Mapping.cs` | Parte dei controlli è nel ViewModel; va estratta con attenzione |
| `SMZ.Conta.App/ViewModels/MainWindowViewModel.ServiceDrafts.cs` | Autocompilazioni da preservare senza sovrascrivere dati individuali alla riapertura |
| `SMZ.Conta.App/Data/PersonaleRepository.ServiceDetails.cs` | Il salvataggio attuale apre una transazione propria per singolo servizio; non basta richiamarlo in un ciclo per ottenere un pacchetto atomico |
| `SMZ.Conta.App/Data/PersonaleRepository.Accounting.cs` | Sono presenti elaborazioni mensili salvate e letture dei dati operativi; da integrare senza rigenerare chiusure |
| `SMZ.Conta.App/Data/BackupService.cs` | È disponibile la base per copie e ripristino del gestionale; il backup missione va adattato al suo archivio separato |
| `SMZ.Conta.App/Printing/ServizioGiornalieroPrintService.cs` | Base esistente per il foglio di servizio da adattare ai dati missione |
| `SMZ.Conta.Tests/Program.OreIndividuali.cs` | Esistono casi per persistenza delle ore individuali, da mantenere come riferimento |
| `SMZ.Conta.sln` | Non contiene ancora un progetto dedicato all'app fuori sede |

L'atomicità del pacchetto richiede un punto di salvataggio che accetti una connessione e una transazione comuni. Il normale salvataggio manuale deve continuare a funzionare come prima.

## 19. Fasi dell'eventuale sviluppo

| Fase | Consegna concreta | Condizione per considerarla terminata |
|---|---|---|
| 0. Revisione del progetto | Decisioni aperte risolte, esempi operativi e schermate concordati | Conferma esplicita del perimetro prima del codice |
| 1. Contratti e casi di prova | Formato completo, stati, identità e pacchetti fittizi | Tutti i campi del servizio rappresentati e casi di importazione definiti |
| 2. Importazione affidabile in sede | Anteprima, provenienza, duplicati, correzioni, backup e transazione unica | Nessun doppione o salvataggio parziale nei casi di errore |
| 3. Preparazione missione | Selezione dati minimi, integrazioni e apertura del pacchetto | Nessun dato estraneo alla missione esportato |
| 4. App offline | Schede, salvataggio, controlli, stampe e rientro | Missione completabile senza rete e riprendibile dopo riavvio |
| 5. Ricevute e recupero | Acquisizione confermata, copie e ripristino su altro PC | Ripresa del lavoro senza perdere identità e revisioni |
| 6. Prova operativa | Missione fittizia completa confrontata con inserimento in sede | Dati e contabilità risultanti equivalenti; procedura comprensibile al team |

La fase 2 precede la consegna di un'app da usare con dati reali. Ogni fase deve essere verificabile senza pubblicare automaticamente un pacchetto operativo. Tempi e costo dello sviluppo saranno stimati dopo la revisione delle scelte e la prova dei componenti da estrarre.

## 20. Collaudo previsto

| Caso | Risultato richiesto |
|---|---|
| Missione di più giorni e due mesi | Tutti i servizi nei periodi corretti |
| 31 dicembre, 1 gennaio e anno bisestile | Giorno annuale e date corretti |
| Più servizi con stesso giorno e numero | Nessuna fusione automatica; possibile doppione segnalato |
| Operatori con 2 e 3 ore | Valori invariati dopo riapertura e import; riepilogo `2-3` |
| Incarichi multipli e ruolo in un'altra immersione | Dati e descrizioni conservati |
| Servizio con più mezzi, esterni e supporti | Tutti i dettagli presenti dopo il trasferimento |
| Esterno e interno con stesso PerID numerico | Nessuna sovrapposizione o contaminazione del libretto |
| Servizio senza immersioni | Presenze e altri dati conservati senza immersioni inventate |
| Visite mancanti o scadute | Nessun blocco e nessun dato sanitario trasferito |
| Doppia importazione dello stesso file | Nessun nuovo servizio e ricevuta coerente |
| Nuova esportazione di servizi invariati | Nessun doppione anche con un nuovo PackageId |
| Stessa revisione con contenuto diverso | Importazione bloccata |
| Correzione dopo prima acquisizione | Aggiornamento riconosciuto con confronto e storico |
| Modifica anche in sede | Conflitto visibile; nessuna perdita silenziosa |
| Pacchetto vecchio dopo correzione o annullamento | Nessun ripristino di dati superati |
| Nuova voce o catalogo inattivo | Abbinamento esplicito; storico preservato |
| Persona interna mancante o archivio diverso | Blocco prima di scrivere dati operativi |
| Mese chiuso, inclusa correzione fra mesi | Nessuna rigenerazione silenziosa |
| Backup precedente non riuscito | Nessuna importazione |
| Errore a metà salvataggio di più servizi | Nessun servizio, catalogo o registro acquisito parzialmente |
| Arresto dopo commit prima della ricevuta | Dati riconosciuti e ricevuta rigenerabile |
| File corrotto, troppo grande o incompatibile | Rifiuto senza modifiche al database |
| Missione con bozze incomplete | Esclusioni evidenti prima dell'esportazione |
| Ricevuta di altra missione o revisione | Nessuna falsa conferma di acquisizione |
| Recupero da backup sul PC sostitutivo | Servizi e identità conservati, revisioni concorrenti segnalate |
| Mancanza di rete | Nessuna funzione operativa essenziale dipende da Internet |
| Stampa con molte righe e finestre strette | Campi leggibili e paginazione completa |
| Utente Base nel gestionale | Nessun accesso ai nuovi comandi amministrativi |
| Confronto con inserimento manuale equivalente | Stessi dati e stessi risultati economici nei periodi aperti |

Le prove devono usare archivi separati e dati fittizi. Oltre ai test automatici serve una simulazione con il collega: preparare una missione, compilare due o tre servizi realistici, spegnere e riaprire l'app, consegnare il file e verificare la contabilità prodotta in sede.

## 21. Esempio operativo da approvare

Missione fittizia di tre giorni, quattro interni, un esterno e un supporto occasionale.

1. La sede prepara personale e cataloghi, senza tariffe né storico contabile.
2. Il primo giorno il team registra un servizio con due immersioni; due partecipanti della stessa immersione hanno 2 e 3 ore.
3. Il secondo giorno registra un servizio senza immersioni, ma con presenze, straordinario e fuori sede.
4. Il terzo giorno usa due mezzi e registra l'esterno con la sua immersione.
5. Salva, chiude, riapre e stampa: i dati individuali sono invariati.
6. Esporta la missione; la sede vede tre servizi nuovi, controlla e importa.
7. Lo stesso file viene riaperto in sede: tre servizi già acquisiti, zero duplicati.
8. Il team corregge un'ora sul primo servizio e produce una nuova consegna: la sede vede una correzione e due servizi invariati.
9. Dopo la conferma, il riepilogo e la contabilità di sede coincidono con gli stessi servizi inseriti manualmente in un archivio fittizio di confronto.

Se il primo mese è già chiuso oppure il servizio è stato modificato in sede, il punto 8 deve produrre un blocco o un conflitto esplicito, non un aggiornamento invisibile.

## 22. Decisioni ancora da confermare

Queste proposte non richiedono di scegliere subito dettagli tecnici. Servono a rendere concreto il progetto prima dell'eventuale codice.

| Decisione | Proposta iniziale |
|---|---|
| Accesso dalla dashboard e dal menu | Card e voce laterale già realizzate con messaggio Ci stiamo lavorando; contenuti futuri della sezione da confermare |
| Personale disponibile | Solo gli assegnati; integrazione dalla sede per nuovi interni |
| Unità di consegna | Un file con tutti i servizi pronti della missione |
| Compilazione e consegna | Un incaricato sul PC del team; importazione da amministratore in sede |
| Approvazione del responsabile | Controllo operativo/stampa; separazione obbligatoria dei ruoli solo se richiesta |
| Stampe fuori sede | Foglio servizio e riepilogo dati missione, senza importi |
| Nuovi cataloghi sul campo | Località, scopi e mezzi proposti; conferma definitiva in sede |
| Periodi chiusi | Importazione bloccata fino a una procedura esplicita concordata |
| Importazione con errori | Nessun salvataggio parziale nella prima versione |
| Trasporto e protezione file | Da scegliere in base a PC, supporto e canale effettivi |
| Accesso locale | Controllo Windows e incarico di missione; eventuale login locale da decidere |
| Conservazione | Nessuna cancellazione automatica; durata da concordare dopo acquisizione e backup |
| Vecchio formato V1 | Conversione guidata o disattivazione dell'importazione diretta, da scegliere |

Il nome del programma e l'aspetto grafico possono essere definiti dopo il flusso operativo. I due vincoli già confermati — un solo PC e nessun importo sul campo — sono la base di questa versione del progetto.

## 23. Cosa occorre prima di passare al codice

Il progetto sarà pronto per l'implementazione dopo:

1. revisione delle proposte della sezione 22 con l'utente e chi compilerà i servizi;
2. scelta di un esempio reale da riprodurre con dati fittizi e della stampa richiesta;
3. accordo sul comportamento per correzioni, annullamenti e mensilità chiuse;
4. scelta del supporto di trasferimento e della protezione/recupero dei dati;
5. conferma esplicita dell'utente di iniziare lo sviluppo.

Il modulo resta in progettazione. Le modifiche applicative successivamente richieste sono la card provvisoria della dashboard e la voce nel menu laterale, entrambe con il messaggio Ci stiamo lavorando. Nessuna funzione di missione implementata e nessuna modifica al database operativo.
