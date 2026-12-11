# Stato lavori SMZ — chiusura del 10 dicembre 2026

Promemoria richiesto dall'utente: «segna tutto che devo chiudere, riprendiamo domani». Ripresa prevista l'11 dicembre 2026.

## Punto da cui ripartire

La gestione del sanitario tecnico iperbarico è stata implementata e collaudata nel progetto locale. Nella prova dell'utente la riga di Cecilia Turturiello rimaneva però disabilitata come sola assistenza: manca il dato anagrafico che abilita la funzione.

Verifica SQLite in sola lettura, ripetuta alla chiusura:

- Persona: **Cecilia Turturiello**, PerID **234473**, qualifica **Ispettore Capo Tecnico**, profilo **Sanitario**, ruolo **Infermiere**.
- Nessuna abilitazione registrata per questa persona nei due database locali controllati; manca quindi **Tecnico iperbarico**.
- Il tipo di abilitazione esiste ed è attivo: ID **6**, codice **TECNICO_IPERBARICO**.
- Nessun dato operativo è stato corretto dall'assistente. L'utente non ha ancora confermato di avere aggiunto il titolo.

Prima verifica alla ripresa:

1. Controllare se l'utente ha già registrato l'abilitazione.
2. Se manca, aprire **Personale → Cecilia Turturiello → Abilitazioni**, scegliere **Tecnico iperbarico**, premere **Aggiungi abilitazione** e poi **Salva scheda**. Mantenere profilo Sanitario, ruolo Infermiere e qualifica. Non inventare date.
3. Tornare alla bozza del servizio: il salvataggio della scheda aggiorna il personale del servizio preservando le scelte. L'infermiera deve poter mantenere l'assistenza nell'immersione 1 e scegliere la partecipazione **2**, apparato **C.I.**, categoria **ORE C.I.**. L'assistenza dell'immersione 2 deve essere assegnata a un'altra persona.
4. Confermare con l'utente la prova effettiva, poi verificare salvataggio e riapertura del servizio. Il corretto esito della prova dell'utente resta aperto.

## Database: distinzione importante verificata oggi

Non presumere che i due database siano intercambiabili:

- `C:\Users\LENOVO\AppData\Local\SMZ\Conta\smz-conta.db`: il manifesto del backup `smz-backup-2026-12-10_131443.smzbak` riporta questo come `SourceDatabasePath`. La data del file coincide con l'avvio dell'app osservato oggi. È il profilo usato dalle operazioni documentate dal backup recente.
- `C:\Users\LENOVO\Desktop\SMZ\Dati\smz-conta.db`: copia operativa locale distinta, con contenuti differenti nei servizi; il launcher `Avvia-SMZ.ps1` imposta esplicitamente questa directory tramite `SMZ_CONTA_APPDATA`.
- Il processo osservato era `SMZ.Conta.App\bin\Debug\net8.0-windows\SMZ.App.exe`, avviato alle 14:13:15 del 10 dicembre.
- Entrambe le copie sono state soltanto lette. Nessun ripristino, importazione, sincronizzazione o sostituzione è stato effettuato.
- Alla ripresa verificare il database effettivamente aperto prima di qualsiasi modifica. Non copiare una copia sull'altra e non usare dati demo/Mario Rossi.

## Regole concordate e implementate

- Un'unica anagrafica con profilo **Sanitario**, ruolo Infermiere/Medico, qualifica originale e abilitazione **Tecnico iperbarico**.
- Il sanitario abilitato può partecipare come **Operatore C.I.**, limitatamente ad apparato **CI** e categoria contabile **CI**.
- Può svolgere assistenza in una prima immersione e partecipare in camera in un'altra. Le immersioni nelle quali ha un incarico sono escluse dalla scelta come partecipante.
- Salvataggio e importazione applicano gli stessi controlli: abilitazione presente, apparato/categoria CI, persona presente nel servizio, nessun incarico nella stessa immersione.
- I sanitari senza titolo restano di sola assistenza. I permessi **base, avanzato, admin** sono separati e non sono stati modificati.
- Contabilità, registro, report e libretto includono le effettive partecipazioni C.I. del sanitario, con tariffe C.I. e categoria di registro camera iperbarica.
- Il conteggio giornaliero Assistenza SMZ mantiene la regola preesistente: una giornata per data di presenza. Non sono state introdotte nuove regole di cumulo o compensi.
- Lo storico C.I. rimane consultabile anche se il titolo viene successivamente rimosso; le partecipazioni salvate restano visibili alla riapertura e il nuovo salvataggio richiede nuovamente l'abilitazione.
- Corretto anche il riempimento automatico delle righe, che non deve compilare righe di sola assistenza o trasferire apparati non CI al sanitario tecnico iperbarico.

## Sorgenti e verifiche

Nuovi file:

- `SMZ.Conta.App/Models/RegoleImmersioneSanitario.cs`
- `SMZ.Conta.App/Data/PersonaleRepository.ImmersioniSanitari.cs`
- `SMZ.Conta.Tests/Program.SanitarioCamera.cs`

Aggiornati i modelli personale, i view model di servizio/anagrafica/libretto, le schermate Personale e Servizio giornaliero, i filtri di `PersonaleRepository.AccountingHelpers.cs`, il salvataggio servizi, la registrazione dei test e `MANUALE_UTENTE_SMZ.md`.

Ultima verifica della versione corrente:

- `dotnet build SMZ.Conta.sln --no-restore -v minimal`: riuscita in **Debug**, zero errori e zero avvisi.
- `dotnet run --project SMZ.Conta.Tests --no-build`: **61 test applicativi superati**, su database temporanei isolati.
- Compresi il caso assistenza 1 / partecipazione C.I. 2 / sostituto nell'assistenza 2, importi e ore C.I., riapertura, registro, report, libretto, costruzione stampe, esportazione/importazione, rifiuto dati non ammessi e conservazione storico senza abilitazione attuale.
- `git diff --check`: nessun errore di whitespace. Gli avvisi Git sui fine riga o sul file ignore personale non sono errori applicativi.
- Nessun collaudo operativo completato sul servizio dell'utente dopo l'aggiunta del titolo; nessuna distribuzione aggiornata o installazione su altro PC verificata.

## Stato Git e limiti della consegna

Branch `restyling-ui-2026`, HEAD verificato alla chiusura: `921d7f1`. I sorgenti sono salvati sul disco ma le modifiche della sessione sono **non committate e non inviate con push**. Non sono stati prodotti nuovi installer, updater, ZIP o PDF del manuale. Il manuale Markdown è aggiornato.

Conservare i backup `.smzbak` già presenti nella radice, compresi quelli del 26/27/28 novembre e del 10 dicembre: risultano non tracciati, non sono sorgenti da aggiungere a Git. Non è stata eseguita pulizia.

Non chiudere automaticamente SMZ: il servizio mostrato nello screenshot potrebbe essere ancora una bozza non salvata. Il promemoria documenta lo stato ma non salva la bozza dell'applicazione.
