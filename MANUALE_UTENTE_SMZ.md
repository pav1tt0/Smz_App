# Manuale utente SMZ

Edizione aggiornata al **25 novembre 2026**.

Guida all'uso del gestionale per personale, servizi giornalieri, immersioni, calendario reparto, contabilità, stampe e protezione dei dati. Descrive le funzioni presenti nella versione corrente; le funzioni ancora in progettazione sono indicate espressamente.

## 1. Installazione, avvio e accesso

### Prima installazione operativa

1. Estrarre interamente il pacchetto di installazione per dati reali.
2. Avviare **INSTALLA-E-AVVIA-SMZ.cmd**.
3. Se viene riconosciuto il database già in uso, scegliere **Sì** per conservarlo. Altrimenti selezionare il database reale o un backup **.smzbak**.
4. Attendere il completamento. L'installatore configura il percorso dei dati e crea i collegamenti **SMZ** sul Desktop e nel menu Start.

Il pacchetto operativo non contiene persone o servizi di esempio. Non occorre creare dati fittizi per iniziare a usare un archivio reale.

### Avvii successivi

Usare il collegamento **SMZ** sul Desktop o nel menu Start. Nella cartella del programma installato è disponibile anche **AVVIA-SMZ.cmd**.

Si apre la pagina iniziale con **Entra nel gestionale**, il pulsante audio e **ESCI**. **Entra nel gestionale** apre l'accesso; la pagina iniziale rimane temporaneamente bloccata finché la finestra di accesso non viene chiusa.

Inserire **PerID** e **password**. Se il database non contiene account, viene richiesta la creazione del primo amministratore con un PerID presente nell'anagrafica e una password di almeno 10 caratteri. Le password non sono memorizzate in chiaro. Una password temporanea deve essere cambiata prima di entrare.

Dopo l'accesso si apre l'area autorizzata. **Disconnetti** torna alla pagina iniziale. Nella modalità di sviluppo Debug il login è volutamente disattivato: questo comportamento è distinto dalla distribuzione operativa.

### Quale archivio viene aperto

La versione installata usa il database selezionato durante l'installazione. Se quel percorso non è disponibile, segnala il problema: non deve essere sostituito con un archivio vuoto. Conservare il file **installazione.json** nella cartella del programma e utilizzare i collegamenti predisposti dall'installatore.

## 2. Navigazione e profili

### Menu laterale

Le voci sono **Dashboard operativa**, **Servizio giornaliero**, **Personale**, **Backup e archivio**, **Contabilita**, **Stampe e report**, **Gestione missioni** e **Amministrazione**. La loro disponibilità dipende dal profilo.

| Profilo | Funzioni disponibili |
|---|---|
| Utente base | Inserire e salvare servizi, stampare i servizi e il libretto del sommozzatore. Non accede a personale, contabilità, backup o amministrazione. |
| Utente avanzato | Usare tutte le funzioni operative, compresi personale, contabilità, stampe e backup. Non accede ad Amministrazione o alla modifica dei cataloghi amministrativi. |
| Admin | Usare tutte le funzioni, compresa Amministrazione con cataloghi, tariffe e gestione degli account. |

Il menu mostra nominativo, PerID e profilo dell'utente corrente. **Cambia password** modifica la propria password; **Disconnetti** chiude la sessione.

### Dimensione dell'interfaccia

I controlli **A−**, **percentuale** e **A+** regolano la dimensione dal 70% al 150%. Il pulsante della percentuale riporta al 100%. Sono disponibili anche **Ctrl e −**, **Ctrl e +**, **Ctrl e 0**.

La preferenza viene ricordata per il profilo dati sul PC. Quando lo spazio diminuisce, i campi si dispongono su più righe e il menu può mostrare soltanto le icone: passando il mouse compare il nome della voce. **PW** apre il cambio password e la freccia permette di disconnettersi.

Pagine e finestre possono scorrere verticalmente. Le tabelle ampie mantengono lo scorrimento orizzontale. La barra inferiore riporta l'esito delle operazioni e lo stato dei backup: controllarla dopo un salvataggio o un'esportazione.

## 3. Dashboard e calendario reparto

### Collegamenti rapidi

La dashboard di utenti avanzati e admin contiene sei card: **Servizio giornaliero**, **Personale**, **Contabilità**, **Backup e archivio**, **Stampe e report** e **Gestione missioni**.

**Amministrazione** resta nel menu laterale. La card e la voce laterale **Gestione missioni** mostrano **«Ci stiamo lavorando»**: il modulo non è ancora disponibile.

### Scadenze visite mediche

Il riquadro mostra il numero di persone con visite scadute o in scadenza e un elenco delle segnalazioni principali. Una segnalazione permette di raggiungere la scheda interessata; **Vai all'elenco** apre Personale.

Le visite sono informative nel gestionale: mancanti o scadute non bloccano il salvataggio di schede, servizi o contabilità. Il calendario reparto è separato dallo scadenzario medico.

### Consultare e inserire eventi

Il **Calendario reparto** funziona senza Internet e conserva gli eventi nel database SMZ.

1. Usare le frecce per cambiare mese o **Oggi** per tornare alla data corrente.
2. Selezionare un giorno per vedere gli eventi della giornata.
3. Premere **+ Nuovo evento**.
4. Compilare **Titolo**, **Categoria** e **Data**; l'ora e le note sono facoltative.
5. Premere **Salva**.

Le categorie sono **Appuntamento** e **Scadenza**. Le scadenze possono essere segnate come completate. Per modificare o eliminare un evento, selezionarlo nell'elenco sotto il calendario.

Gli indicatori colorati distinguono appuntamenti, scadenze, scadenze superate e completate. Le visite mediche non vengono inserite automaticamente come eventi. Gli eventi salvati sono inclusi nel backup del database.

## 4. Personale

### Ricerca e apertura della scheda

Usare i filtri disponibili, fra cui cognome, abilitazione e visite entro una data. **Cerca** applica la ricerca e **Pulisci** azzera i filtri. **Apri scheda** apre il nominativo; **Nuovo** prepara una nuova scheda.

Il personale è sempre ordinato per qualifica, dalla più alta alla più bassa. A parità di qualifica viene prima la decorrenza più anziana; a parità anche di decorrenza si applica l'eventuale precedenza concordata, poi cognome e nome. L'ordine vale anche nei servizi, nei report e nelle stampe.

Per i Vice Sovrintendenti con decorrenza **01/01/2022**, la precedenza concordata è **Mario Giambalvo → Luca Deferrari → Nicola Smeraldi**. È collegata ai rispettivi PerID e vale soltanto per quella qualifica e decorrenza: se cambiano, si applica nuovamente l'ordinamento ordinario. Ulteriori casi di parità possono essere concordati e aggiunti al programma.

Negli elenchi del personale e nei prospetti, le righe dello stesso dipendente mantengono lo stesso sfondo. Il bianco e il grigio chiaro si alternano tra dipendenti, anche nelle stampe e nei prospetti Excel e Word. Nei dettagli di contabilità e report il criterio viene aggiornato dopo filtri e ordinamenti.

La scheda contiene dati anagrafici, recapiti, stato di servizio, qualifica e decorrenza, abilitazioni, visite mediche e attagliamento. Compilare i campi richiesti e premere **Salva**. Le modifiche dell'editor devono essere salvate esplicitamente.

### Correggere un PerID inserito per errore (solo Admin)

Aprire la scheda in **Personale** e premere **Correggi PerID**, ultimo comando della barra superiore **Scheda anagrafica**. Il pulsante compare solo all'admin sulle schede già salvate. Se ci sono modifiche non salvate alla scheda, al servizio o alle tariffe, salvarle o annullarle prima. Nella finestra indicare il numero corretto e, se necessario, correggere cognome e nome. Verificare i dati, selezionare la conferma e premere **Conferma correzione**.

L'app rifiuta numeri già assegnati e crea un backup locale prima di intervenire; se il backup non riesce, la correzione non parte. Servizi, immersioni, abilitazioni, visite, attagliamento, chiusure mensili interne e account restano collegati alla stessa persona. Gli importi delle chiusure e la password restano conservati. Per gli account, il nuovo PerID diventa il numero da usare al login; se si corregge il proprio account, l'app richiede un nuovo accesso. Una chiusura con identità non riconoscibile viene segnalata: verificarla e rigenerarla da **Contabilità** prima di riprovare.

Le copie nell'archivio personale e i documenti già esportati restano storici; le nuove stampe usano i dati corretti. Il salvataggio della scheda segnala eventuali numeri nel nome o nel cognome: il PerID va nel proprio campo.

### Abilitazioni individuali

Nella scheda **Abilitazioni**:

1. Scegliere il tipo e compilare i campi previsti per quella voce.
2. Premere **Aggiungi abilitazione** per inserire la riga nella scheda.
3. Per correggere una riga, selezionarla e usare **Aggiorna abilitazione**.
4. Premere **Salva** sulla scheda personale per registrare le modifiche nel database.

Ogni tipo può comparire una sola volta per persona. Un duplicato viene rifiutato. Se una vecchia scheda contiene doppioni, verificare quali dati conservare e mantenere una sola riga per tipo prima di salvare. **Pulisci editor** prepara un nuovo inserimento; **Rimuovi selezionata** toglie la riga selezionata.

### Visite mediche

Le periodicità impostate nell'app sono **24 mesi** per il mantenimento brevetto M.M. e **12 mesi** per la visita D.Lgs. 81/08. La visita bimestrale è disattivata e non compare nei menu o nello scadenzario; eventuali registrazioni precedenti restano conservate.

Le visite sono facoltative ai fini del salvataggio nel gestionale. Dopo aver compilato o aggiornato i dati della visita, salvare la scheda personale. La mancanza di una visita non impedisce di compilare i servizi.

### Cessazione ed eliminazione

**Cessa da oggi** imposta la fine del servizio alla data corrente. Conserva la scheda e lo storico, ma la persona non viene proposta nei nuovi servizi successivi alla data di fine servizio. Se esiste un account, viene proposta anche la sua sospensione.

**Elimina definitivamente** è destinato alle schede create per errore. Se la persona è collegata a servizi salvati, l'eliminazione viene bloccata. La cessazione non equivale a una cancellazione definitiva.

## 5. Servizio giornaliero

### Cercare i servizi

I filtri **Localita** e **N. servizio** si combinano con **Periodo**:

| Modalità | Selezione |
|---|---|
| Mese | Mese e anno da consultare. |
| Giorno | Una data specifica. |
| Intervallo | Date Dal e Al, entrambe comprese. |

Per un intervallo occorre compilare entrambe le date; **Dal** deve precedere o coincidere con **Al**. La ricerca comprende tutti i servizi del periodo selezionato. **Reimposta** cancella la ricerca e torna al mese corrente. Gli stessi filtri sono presenti nella scheda Servizi di Stampe e report.

### Creare, aprire o duplicare

- **Nuovo** apre una nuova scheda servizio.
- **Apri** apre il servizio della riga selezionata.
- **Duplica** prepara un nuovo servizio dai dati di uno esistente: controllare data, numero ordine, presenze e dati delle immersioni prima di salvarlo.
- **Elimina** rimuove il servizio selezionato dopo conferma.
- **Importa** legge il vecchio formato di pacchetto servizio; vedere i limiti nella sezione 10.

### Testata del servizio

Compilare data, numero ordine, tipo servizio, orario, località, natanti, scopo, responsabile, attività e note.

Il numero ordine viene proposto dal giorno progressivo dell'anno, nel formato **001–366**. Può essere modificato; se è stato personalizzato, controllarlo quando si cambia la data.

La scheda presenta **Natante 1** e **Natante 2**, con il secondo facoltativo. I mezzi selezionati vengono conservati e riportati nelle stampe. **Orario in deroga** permette di specificare un orario diverso da quello proposto.

**Lavoro straordinario**, **Indennita fuori sede** e **Indennita OP** sono opzioni distinte. Attivando lo straordinario compaiono i campi di inizio e fine. Se lo spazio è ridotto, alcune righe scorrono orizzontalmente.

### Personale impiegato

Selezionare i presenti e assegnare, quando necessario, **Ruolo** e **Gruppo**. Le colonne della selezione interna sono **Qualifica**, **Nome**, **Presente**, **Ruolo** e **Gruppo**.

Il personale è sempre ordinato per qualifica. L'ordine delle due colonne si legge dall'alto in basso nella prima e poi nella seconda. Passando il mouse sulla qualifica abbreviata si legge la descrizione estesa.

Le sezioni aggiuntive sono:

- **Operatori sub altri reparti**: operatori SMZ o OSSALC registrati per quel servizio, con PerID, qualifica, nominativo, reparto, gruppo e note. Una volta compilati compaiono fra i partecipanti disponibili alle immersioni.
- **Assistenza SMZ**: assistenze occasionali, con nominativo, qualifica, ruolo, presenza, contatti e note.

Queste registrazioni restano legate al servizio e non creano automaticamente schede nell'anagrafica principale o nuove scadenze mediche.

### Immersioni e incarichi

Usare **Aggiungi immersione** per creare una o più immersioni. Per ciascuna compilare orari, incarichi e note. Gli orari possono essere digitati anche come **0830**: il campo li formatta come **08:30**.

Gli incarichi previsti sono **Direttore immersione**, **Operatore soccorso**, **Assistenza BLSD** e **Assistenza sanitaria**. Le assegnazioni vengono riportate nel **Dettaglio contabile SMZ**: la colonna **Immersione** mostra i numeri e la colonna **Ruolo** le descrizioni complete. Più incarichi vengono mostrati su righe corrispondenti.

Per chi si immerge, scegliere il numero dell'immersione e compilare apparato, profondità, fascia, ore e categoria. Se una persona svolge un incarico in un'immersione e si immerge in un'altra, la scelta come **Operatore subacqueo** resta separata dall'incarico. Le immersioni nelle quali svolge direzione o assistenza sono escluse da quella scelta. I sanitari incaricati senza abilitazione Tecnico iperbarico sono mostrati per consultazione.

Il personale con profilo **Sanitario** e abilitazione **Tecnico iperbarico** può partecipare come **Operatore C.I.** alle sole immersioni in camera iperbarica. Il profilo, il ruolo Infermiere/Medico e la qualifica restano quelli dell'anagrafica. Nel dettaglio contabile sono disponibili soltanto apparato **C.I.** e categoria **ORE C.I.**: scegliere il numero dell'immersione e compilare profondità e ore effettive. Per esempio, l'infermiere può assistere la prima immersione e partecipare in C.I. alla seconda, assegnando l'assistenza della seconda a un'altra persona. Non può svolgere un incarico di assistenza e partecipare in C.I. nella stessa immersione.

Le partecipazioni C.I. del sanitario compaiono nella contabilità immersioni con le tariffe C.I., nel registro, nei report e nel libretto personale. Il riepilogo Assistenza SMZ continua a conteggiare le giornate di presenza secondo la regola esistente, una sola volta per data.

### Ore individuali e riepiloghi

L'autocompilazione iniziale può proporre ore comuni, ma **una modifica salvata deve agire soltanto sulla cella interessata**. Il valore individuale viene conservato anche dopo la riapertura del servizio.

Esempio: se due operatori hanno rispettivamente **2** e **3** ore, devono rimanere 2 e 3 nelle rispettive righe. Il riepilogo delle ore effettive mostra **2-3**, senza trasformarle in una media o in un totale. Orari del servizio, orari dell'immersione e ore individuali sono informazioni distinte.

### Salvare e stampare

Premere **Salva** in alto oppure **Salva servizio** in fondo. Verificare il messaggio di esito prima di chiudere la scheda. **Stampa servizio** apre la finestra di stampa del foglio operativo; controllare il formato e la stampante selezionata.

La chiusura del programma segnala eventuali modifiche non salvate. La presenza di un backup automatico non sostituisce il comando Salva dei dati ancora nell'editor.

## 6. Backup, ripristino e trasferimento dei dati

### Creare le copie di sicurezza

Aprire **Backup e archivio**. I comandi sono:

| Comando | Operazione |
|---|---|
| Crea backup locale | Crea un file .smzbak sul PC. |
| Cambia cartella locale | Sceglie una cartella diversa per i backup locali, anche automatici. |
| Scegli dispositivo esterno | Mostra i dispositivi disponibili, con nome e lettera dell'unità, e permette di scegliere la cartella esterna. |
| Crea backup esterno | Apre la scelta del dispositivo e della cartella, proponendo la destinazione precedente, e crea la copia dopo la conferma. |
| Ripristina da backup | Controlla il file scelto e sostituisce l'archivio corrente con il suo contenuto. |

Per la copia esterna usare il supporto previsto dall'ufficio, per esempio una chiavetta o un disco separato. Nel selettore **Dispositivo** scegliere l'unità; **Sfoglia...** consente di indicare una cartella precisa. Dopo aver collegato un nuovo supporto premere **Aggiorna**.

La nuova destinazione viene memorizzata solo dopo la creazione del primo backup. Il percorso rimane valido alle riaperture e per i backup automatici; i backup precedenti restano nella vecchia cartella. Se il primo backup fallisce, rimane in uso la destinazione precedente.

Controllare **Ultimo backup locale**, **Ultimo backup esterno**, **Cartella locale** e **Cartella esterna**. Se la destinazione non è disponibile, il programma segnala l'errore: riprovare dopo aver collegato il supporto.

Il programma esegue backup anche dopo le principali operazioni di salvataggio e all'avvio quando necessario. Salvare comunque il lavoro e creare una copia esterna prima di aggiornamenti, trasferimenti o interventi importanti.

### Cosa contiene un backup ordinario

Il file **.smzbak** contiene il database con personale, abilitazioni, visite, servizi, immersioni, calendario, contabilità, chiusure mensili, cataloghi, tariffe, account e password memorizzate nel database. Include anche i file presenti nella cartella **Export** dell'applicazione, quando disponibili.

Documenti salvati in altre cartelle non sono automaticamente inclusi. La configurazione del supporto esterno va verificata sul PC di destinazione. Il backup dei dati non contiene l'intero programma installato.

### Ripristinare un backup

1. Salvare le modifiche aperte.
2. Aprire **Backup e archivio → Ripristina da backup**.
3. Selezionare il file **.smzbak**, controllandone data e provenienza.
4. Leggere la conferma: i dati attuali vengono sostituiti.
5. Confermare e attendere il messaggio di completamento.
6. Accedere nuovamente con un account del database ripristinato; se il programma si chiude, riaprirlo.
7. Verificare personale, ultimi servizi, periodo contabile e destinazione dei backup esterni.

Prima della sostituzione SMZ crea un backup di sicurezza dell'archivio corrente e ne mostra il percorso. Un file non valido o danneggiato viene rifiutato. Le modifiche rimaste non salvate nell'editor non sono comprese nella copia e vengono perse con il ripristino.

**Il ripristino sostituisce i dati: non unisce due database.** Ripristinare un vecchio backup può quindi far tornare i dati a una data precedente. Non confonderlo con l'aggiornamento del programma.

### Portare su questo PC i dati aggiornati del lavoro

Sul PC del lavoro, salvare tutto e creare un backup esterno. Trasferire il file **.smzbak** sul PC di destinazione e usare la procedura di ripristino appena descritta. Le modifiche al programma installato restano; sono i dati locali a essere sostituiti.

Il PC del lavoro rimane l'archivio principale. Le copie sui due computer non si aggiornano automaticamente: evitare di riportare al lavoro una copia più vecchia che cancellerebbe i servizi registrati nel frattempo.

Per un PC nuovo, usare prima l'installatore operativo e selezionare direttamente il backup o il database reale. Non copiare soltanto il file **.db** mentre SMZ è aperto: usare il backup prodotto dall'applicazione.

### Archivio personale

La stessa sezione contiene le schede presenti nell'archivio anagrafico recuperabile. **Ripristina** riporta una scheda nell'elenco operativo; **Elimina** rimuove definitivamente quella scheda archiviata dopo conferma.

L'archivio personale e il backup completo sono funzioni diverse: il primo riguarda singole schede, il secondo l'intero database. Le persone cessate restano nello storico secondo il loro stato di servizio.

## 7. Contabilità e chiusure mensili

### Consultare il periodo

Aprire **Contabilita**, scegliere mese e anno e premere **Aggiorna**. Sono disponibili i prospetti per immersioni SMZ e assistenza SMZ. I filtri del dettaglio immersioni comprendono data, numero servizio, nominativo e apparato; **Pulisci filtri** li azzera. I sanitari rimangono inclusi nel prospetto mensile di assistenza delle stampe, senza una tabella separata nella pagina Contabilità.

Le righe contabili distinguono data, ordine di servizio e dati della partecipazione. I prospetti di sanitari e assistenza mostrano giornate e trentesimi secondo le regole impostate nel gestionale.

### Tariffe e ore

L'importo delle immersioni deriva dalla **tariffa oraria finale della categoria moltiplicata per le ore contabili registrate**. Le tariffe ADD sono già ridotte del 50%, quelle C.I. del 20% e quelle SPER già maggiorate del 25%: il gestionale non applica nuovamente queste percentuali.

Esempio di calcolo: con tariffa configurata di **2,50 euro** e **2 ore**, l'importo è **5,00 euro**. L'esempio illustra il calcolo e non sostituisce la verifica della tariffa effettivamente configurata in Amministrazione.

### Chiudere o rigenerare un mese

**Chiudi mese** salva un'elaborazione del periodo. Quando esiste già una chiusura, il comando diventa **Rigenera chiusura** e chiede conferma prima di sostituirla con i conteggi correnti.

Un mese chiuso mostra gli importi salvati. La successiva modifica di un servizio o di una tariffa non cambia automaticamente quella chiusura. Per aggiornare gli importi del mese occorre scegliere consapevolmente **Rigenera chiusura**.

Prima di rigenerare un mese già utilizzato per stampe o pagamenti, creare un backup esterno e conservare i prospetti precedenti. Il comando sostituisce la chiusura salvata: non equivale a una cronologia automatica di tutte le versioni.

### Esportazioni contabili

In **Stampe e report → Contabilità immersioni** sono disponibili **Esporta Excel**, **Esporta Word** e **Stampa**. **Esporta Word** salva un documento `.docx` modificabile, con lo stesso prospetto della stampa: intestazione, dichiarazione, tabella delle ore e degli importi, totali per operatore, totale generale e firme. Usa il periodo e i filtri correnti; come la stampa, prima della chiusura usa i dati correnti e dopo la chiusura usa il riepilogo salvato. È possibile scegliere cartella e nome del documento. L'esportazione CSV è stata rimossa.

Controllare periodo, filtri e contenuto prima di inviare un prospetto. Per assistenza/sanitari e indennità fuori sede sono disponibili i documenti Word descritti nella sezione successiva.

## 8. Stampe, report e libretto

### Servizi

In **Stampe e report → Servizi** cercare il periodo, selezionare il servizio e usare **Stampa servizio** o **Apri servizio**. **Esporta pacchetto** riguarda il vecchio scambio servizi e presenta i limiti descritti nella sezione 10.

Il foglio è in **A4 verticale** e contiene presenze, immersioni, straordinario e fuori sede. Ogni pagina riporta il riferimento all'ordine di servizio e la numerazione. Riepilogo e firma restano nello stesso blocco. Controllare le pagine se il servizio contiene molti partecipanti o immersioni.

### Registro immersioni

La scheda **Registro immersioni** consente di selezionare mese e anno oppure un intervallo **Dal–Al**. Le due date, quando compilate, hanno precedenza sul mese. **Usa mese** cancella l'intervallo e ripristina la consultazione mensile; **Aggiorna** ricarica i dati.

- **Stampa registro** produce una scheda A4 per ciascun servizio, con una riga di incarichi per ogni immersione e un elenco unico del personale presente. Ogni nominativo riporta separatamente numero immersione, categoria (ORD, ADD, SPER, C.I.), tipologia, profondità e ore. Sono inclusi anche i presenti che non si sono immersi.
- **Stampa compatta** usa il modello compatto disponibile.

Il frontespizio indica il mese, per esempio **Mese di Novembre 2026**, senza le date Dal–Al. Se il periodo comprende più mesi, indica il mese iniziale e quello finale. Località, scopi e note delle singole immersioni restano distinti nella scheda del servizio; il riepilogo finale conserva il periodo selezionato.

Dopo la scelta della stampante, la preparazione e l'invio del registro proseguono in background: è possibile passare alla dashboard e alle altre sezioni. La barra inferiore mostra l'avanzamento, compreso il numero delle pagine impaginate. I due pulsanti di stampa del registro restano disabilitati fino al termine, per evitare invii doppi. Attendere il messaggio di invio completato prima di chiudere SMZ; eventuali errori sono indicati nella stessa barra. Chiudendo la finestra di scelta della stampante, la stampa risulta annullata.

I nominativi sono ordinati per qualifica e decorrenza. Controllare il riepilogo del periodo e i dati individuali prima della stampa.

In tutte le stampe le qualifiche usano le sigle concordate, per esempio **Agt.**, **V.Sov.**, **Isp.C.** e **Isp.C.T.**. Le stesse sigle sono usate nei prospetti Word ed Excel; le qualifiche in anagrafica restano salvate per esteso.

### Prospetti contabili e Word

In **Stampe e report** sono disponibili due schede mensili dedicate. Scegliere mese e anno e premere **Aggiorna**, quindi **Stampa riepilogo mensile** oppure **Esporta Word**:

- **Assistenza SMZ**: riepilogo di assistenza e sanitari, con nominativi e trentesimi;
- **Indennità fuori sede**: riepilogo mensile delle persone impiegate, delle date di servizio e delle giornate.

Entrambi i prospetti seguono i facsimili forniti: stemma, intestazione, oggetto,
circolare, dichiarazione, tabella e spazi per le firme del Responsabile e del
Direttore. Mese, anno e righe vengono compilati con i dati selezionati. Le stampe
A4 ripetono le intestazioni sulle pagine successive e riportano le firme a fine
elenco; la data della dichiarazione e il nominativo del dichiarante restano da compilare.

Per questi Word il programma chiede dove salvare il documento. Controllare sempre il percorso mostrato nell'esito; un documento salvato fuori dalla cartella Export non viene incluso automaticamente nel backup ordinario.

### Altri report

La scheda **Altri report** raccoglie le righe relative al personale, ai servizi e alle immersioni. Usare i selettori di periodo disponibili e il filtro nominativo; **Aggiorna** ricarica i dati e **Pulisci** azzera il filtro nominativo.

Il periodo di questa scheda è indipendente dalla contabilità. Scegliere **Mese**,
**Giorno**, **Intervallo** oppure **Anno intero**: vengono mostrati solo i campi
della modalità selezionata. Nell'intervallo, le date **Dal** e **al** sono entrambe
incluse e possono appartenere ad anni diversi. Se le date mancano o sono invertite,
un messaggio indica cosa completare e l'elenco resta vuoto.
**Reimposta periodo** torna al mese corrente mantenendo il filtro nominativo.

Il selettore della visualizzazione permette di passare da **Riepilogo per operatore**
a **Dettaglio attività**, mantenendo lo stesso periodo e filtro nominativo.
Il riepilogo riporta qualifica, nome, tipo di personale, date delle giornate svolte,
totale giornate, servizi, immersioni e ore individuali. Più servizi nella stessa
data contano come una sola giornata per la persona.

I totali in alto riguardano i risultati filtrati: servizi distinti, persone,
giornate operative (date distinte), immersioni effettive, partecipazioni e ore
operatori. Un'immersione svolta da tre operatori conta come **una immersione** e
**tre partecipazioni**. Le ore operatori sono la somma dei tempi individuali,
non la durata del servizio. Anche gli esterni senza immersioni compaiono negli
impieghi; interni, esterni e supporti restano distinti con nomi o PerID coincidenti.
I supporti occasionali sono raggruppati per nominativo, senza distinzione tra
maiuscole e minuscole: eventuali omonimi dello stesso tipo richiedono nomi distinguibili.

Se un supporto occasionale corrisponde senza ambiguità al nome completo di un
sanitario in anagrafica, viene riconosciuto come la stessa persona anche con
maiuscole, spazi o nome e cognome invertiti. Nell'Assistenza SMZ compare una sola
riga, con la qualifica dell'anagrafica e tutte le date delle due fonti: una data
presente in entrambe conta una sola volta. La stessa regola evita doppi impieghi
in Altri report. Le registrazioni originali e le chiusure contabili sono conservate.

### Libretto del sommozzatore

Aprire **Libretto del sommozzatore**, scegliere l'operatore e l'**Anno**, quindi premere **Aggiorna**. Il libretto mostra soltanto le immersioni dell'anno selezionato, con dati dell'operatore e riepilogo di immersioni e ore. L'anno corrente è proposto all'apertura; l'anno scelto si conserva aggiornando l'elenco.

L'anno del libretto è indipendente dal periodo scelto negli altri report. Selezionando un anno precedente si consultano e si stampano le relative immersioni. Un operatore esterno con lo stesso PerID numerico non viene aggiunto allo storico dell'interno.

**Stampa libretto annuale A4** produce un frontespizio con **Anno XXXX**, senza dicitura di bozza, matricola e ore complessive. La seconda pagina elenca le abilitazioni registrate in anagrafica, con livello, profondità massima, data di conseguimento, scadenza e note: le date sono riportate come registrate, senza ricostruire uno storico annuale delle abilitazioni. Seguono le immersioni dell'anno, con colonne proporzionate e **Direttore immersione** al posto di **Serv./Imm.**. Il direttore è quello assegnato alla singola immersione e usa la qualifica abbreviata; se non è registrato il campo resta vuoto. Gli elenchi estesi proseguono su pagine numerate con intestazioni ripetute.

### Salvare una stampa in PDF

Quando si apre la finestra di stampa di Windows, scegliere **Microsoft Print to PDF**, se disponibile, e indicare il nome del file. È una modalità di stampa; il PDF non sostituisce il backup dei dati modificabili.

## 9. Amministrazione

La sezione è accessibile dal menu laterale agli amministratori. Contiene gestione utenti, località, mezzi, abilitazioni e tariffe.

### Gestione utenti

Ogni account è collegato al PerID di una persona già presente in anagrafica.

| Comando | Funzione |
|---|---|
| Nuovo account | Crea un profilo Utente base, Utente avanzato o Admin con password temporanea. |
| Reset password | Imposta una password temporanea da cambiare al prossimo accesso. |
| Sospendi / Riattiva | Blocca o ripristina l'accesso senza eliminare l'account. |
| Applica profilo | Assegna il livello scelto nel selettore Utente base / Utente avanzato / Admin. |

Non è possibile sospendere o declassare l'account della sessione corrente né rimuovere l'ultimo amministratore attivo. **Cambia password** nel menu laterale permette invece a ciascun utente di modificare la propria password.

### Località e mezzi nautici

Scrivere il nome nel campo di inserimento e premere **Aggiungi** per creare una voce. Modificare le celle della tabella e usare **Salva localita** oppure **Salva mezzi** per registrare le correzioni.

Le località hanno descrizione, provincia, ordine e stato attivo. I mezzi hanno descrizione, sigla, ordine e stato attivo. Disattivare una voce che non deve più essere proposta nei nuovi servizi, conservando i riferimenti storici.

### Catalogo abilitazioni

Nel riquadro **Abilitazioni**, usare **Aggiungi** per una nuova voce. La tabella permette di modificare descrizione, categoria, ordine, stato attivo e i campi previsti: livello, scadenza e profondità. Confermare con **Salva abilitazioni**.

Le voci disattivate restano nelle schede già registrate. Non creare una nuova voce soltanto per correggere il nome di una voce esistente: aggiornare quella corretta e salvare.

### Tariffe contabili

Modificare la tariffa relativa ad apparato, fascia e categoria e premere **Salva tariffe**. Inserire l'importo orario finale, già comprensivo della riduzione o maggiorazione prevista dalla categoria.

Le tariffe personalizzate sono conservate all'avvio. I vecchi cataloghi interamente coincidenti con i valori iniziali possono essere aggiornati dal programma al criterio corrente. Una modifica alle tariffe non rigenera da sola i mesi già chiusi.

## 10. Gestione missioni e vecchio scambio servizi

### Gestione missioni: funzione in preparazione

La card della dashboard e la voce laterale **Gestione missioni** mostrano **«Ci stiamo lavorando»**. Al momento non preparano missioni e non aprono un'applicazione fuori sede.

Il progetto futuro prevede un solo PC per il team, compilazione offline e consegna dei servizi al rientro, con importi calcolati in sede. Questa procedura non è ancora implementata e non va confusa con il trasferimento di un backup completo.

### Vecchio formato .smzsvc

Sono già disponibili **Esporta pacchetto** in Stampe e report e **Importa** nel Servizio giornaliero. Riguardano un singolo servizio nel formato precedente, non una missione completa.

Questo scambio è incompleto: non impedisce di importare più volte lo stesso file e non trasferisce tutti i dati degli operatori sub esterni. Non considerarlo una procedura definitiva per i servizi reali fuori sede. Prima di un eventuale utilizzo occorre verificare il caso su una copia separata e controllare tutti i dati ricevuti.

Per avere su un altro PC l'intero archivio aggiornato, usare invece **backup .smzbak e ripristino**.

## 11. Aggiornamento automatico del programma

L'eseguibile di aggiornamento, per esempio **SMZ-Aggiornamento-win-x64-2026-11-18.exe**, aggiorna un'installazione operativa Windows a 64 bit già esistente. Contiene il programma e non un database di esempio; non richiede una separata installazione di .NET sul PC destinatario.

### Procedura

1. Salvare il lavoro e chiudere SMZ.
2. Copiare il file di aggiornamento sul Desktop o in Download del PC da aggiornare, fuori dalla cartella di installazione.
3. Avviarlo con doppio clic. L'installazione standard viene riconosciuta automaticamente; se necessario viene chiesto di selezionare il programma installato.
4. Attendere **Aggiornamento completato**, poi premere **Avvia SMZ**.
5. Controllare l'apertura dell'archivio abituale e gli ultimi servizi salvati.

Se SMZ è ancora aperto, l'aggiornamento chiede di chiuderlo e premere **Riprova**. Non chiude forzatamente il programma. Se una verifica o un backup falliscono, l'aggiornamento si ferma e mostra il problema.

### Dati conservati e copie

L'aggiornamento conserva percorso del database, account, password, cataloghi, tariffe, export, preferenze, impostazioni dei backup e collegamenti. Prima della sostituzione verifica una copia del database e degli export, copia le altre impostazioni e mantiene il programma precedente.

Nell'installazione standard le copie sono in **%LOCALAPPDATA%\Programs\SMZ-Aggiornamenti**, in una sottocartella per ogni aggiornamento. La schermata finale mostra il percorso effettivo.

La cartella contiene **prima-aggiornamento.smzbak**, una copia del database, **Dati-e-impostazioni**, la configurazione precedente e **Programma-precedente**. I backup storici non vengono cancellati. Queste copie locali non sostituiscono il backup su supporto separato.

### Interruzione o messaggio di recupero

Riaprire lo stesso eseguibile di aggiornamento. La procedura controlla l'operazione sospesa e tenta il recupero del programma precedente prima di riprovare. Non eliminare il file di segnalazione dell'aggiornamento per forzare l'avvio e non avviare il vecchio programma direttamente dalla cartella di sicurezza.

Se il recupero non riesce, conservare le copie e il messaggio per l'assistenza. La versione corrente dell'eseguibile non ha firma Authenticode: Windows può mostrare un avviso sul produttore; verificare di usare il file ricevuto e la relativa impronta SHA-256.

**Aggiornamento e ripristino sono operazioni diverse:** l'aggiornamento conserva il database già presente su quel PC; il ripristino lo sostituisce con quello contenuto nel backup scelto.

## 12. Date, salvataggio e chiusura

Le date si possono digitare nel formato **gg/mm/aaaa** oppure scegliere dal calendario disponibile accanto al campo. Per un intervallo servono entrambe le date. Gli orari usano il formato **HH:mm**; nei campi immersione è prevista anche la digitazione compatta, per esempio 0830.

Usare **Salva** nella scheda che si sta modificando. Dopo un'operazione controllare il messaggio nella barra di stato: un avviso di backup non riuscito richiede di verificare la copia, anche se il salvataggio dei dati può essere già riuscito.

Per chiudere usare **ESCI** o la **X**. Dopo l'accesso vengono controllate le aree con modifiche non salvate. Se non si vuole perderle, annullare la chiusura, tornare alla scheda e salvarla. Dalla pagina iniziale di accesso non compare l'avviso sulle modifiche delle schede.

## 13. Problemi frequenti e controllo di fine lavoro

### Non vedo le ultime modifiche al programma

Chiudere SMZ e riaprire il collegamento della versione aggiornata. Verificare di non avere avviato una vecchia copia da un'altra cartella. Se manca ancora la modifica, applicare l'aggiornamento previsto per quel PC.

### Non trovo un servizio

Verificare i filtri **Localita**, **N. servizio** e **Periodo**. **Reimposta** torna al mese corrente: per servizi più vecchi selezionare il mese, il giorno o l'intervallo corretto. Nel registro immersioni controllare anche le date **Dal–Al**, che hanno precedenza sul mese.

### Una modifica alle ore non compare nel mese

Riaprire il servizio e verificare il valore della singola persona e immersione. Controllare poi mese, filtri e stato della chiusura. Se il mese è chiuso, gli importi salvati cambiano soltanto con **Rigenera chiusura**, da usare dopo aver conservato una copia dei dati precedenti.

### Il backup esterno non è aggiornato

Collegare il supporto, controllare la destinazione configurata e premere **Crea backup esterno**. Verificare data ed esito del nuovo file, non soltanto che la cartella esista.

### Dopo il ripristino non riconosce il mio account

Il database ripristinato comprende gli account di quel backup. Usare le credenziali valide su quell'archivio; in caso di password dimenticata rivolgersi a un amministratore. Non creare un archivio fittizio per aggirare l'accesso ai dati reali.

### Il programma non trova il database

Controllare che la cartella o il supporto configurato siano disponibili. Conservare il messaggio e **installazione.json** e verificare il percorso con l'assistenza. Non cancellare il database e non scegliere un archivio vuoto come sostituto.

### Controllo di fine lavoro

1. Salvare le schede e i servizi modificati e controllare gli esiti.
2. Verificare periodo e nominativi nei prospetti da stampare o esportare.
3. Creare o controllare la copia esterna aggiornata.
4. Conservare documenti e backup nel supporto previsto, ricordando che contengono dati personali.
5. Chiudere SMZ soltanto dopo aver risolto le modifiche non salvate.
