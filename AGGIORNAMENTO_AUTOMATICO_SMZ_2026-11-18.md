# Aggiornamento automatico SMZ — 18 novembre 2026

Richiesta: produrre un singolo eseguibile che aggiorni il programma sul PC del lavoro conservando database e dati gia salvati. Distribuzione operativa Windows x64; nessun database incluso.

## Utilizzo

1. Salvare il lavoro e chiudere SMZ.
2. Copiare l'eseguibile `SMZ-Aggiornamento-win-x64-2026-11-18.exe` sul Desktop o in Download del PC da aggiornare.
3. Fare doppio clic e attendere il completamento. L'installazione standard viene riconosciuta automaticamente.
4. Premere **Avvia SMZ** e verificare ultimi servizi, personale e contabilità.

Se il programma è aperto, l'aggiornamento si ferma con il pulsante **Riprova**. Se l'installazione è in una cartella diversa, viene richiesta la selezione del programma installato. Non viene mai chiuso forzatamente un processo e non viene creato un database vuoto.

Il file aggiorna il programma che usa il database già configurato. Non trasferisce i dati dal lavoro a questo PC: per quello resta la procedura separata di backup e ripristino `.smzbak`.

## Protezione dei dati

- I file incorporati sono verificati mediante un elenco chiuso e impronte SHA-256.
- Sono richieste un'installazione operativa configurata e una cartella dati separata dal programma.
- `installazione.json` viene conservato byte per byte; il database non viene spostato o sostituito dall'updater.
- Prima della sostituzione viene creata una copia del DB tramite l'API di backup SQLite, con inclusione dei dati confermati nel WAL.
- La copia passa controlli di integrità, relazioni e struttura; viene anche prodotto un `.smzbak` con gli export.
- Le altre impostazioni vengono copiate separatamente. I backup storici rimangono nella loro posizione, senza cancellazioni o riduzioni della conservazione.
- La vecchia installazione completa viene mantenuta nella cartella di sicurezza. Il nuovo programma mantiene lo stesso percorso, preservando i collegamenti esistenti.
- La sostituzione usa due rinomine di directory sul medesimo volume con un registro persistente. Ogni rinomina è un passo distinto: il recupero gestisce anche l'interruzione tra i due passi.
- Un marcatore impedisce l'avvio della nuova versione prima della conclusione dell'aggiornamento. Riaprendo l'updater si recupera una sostituzione interrotta.
- Un errore prima del completamento ripristina il programma precedente; il database non viene ripristinato automaticamente perché l'updater non lo modifica.

Il primo avvio della versione aggiornata applica le normali inizializzazioni e migrazioni di SMZ. La copia precedente al primo avvio rimane disponibile. Non si avvia automaticamente un programma vecchio su un database eventualmente già migrato: un ritorno a una versione precedente richiede la verifica con la relativa copia dei dati.

Le copie sono nella cartella sorella dell'installazione `<nome>-Aggiornamenti/<data-identificativo>`. Per l'installazione standard: `%LOCALAPPDATA%/Programs/SMZ-Aggiornamenti/`. La schermata finale mostra il percorso effettivo. I backup sullo stesso disco non sostituiscono la copia esterna.

## Sorgenti e riproduzione

- `scripts/SMZ.Updater`: finestra e motore dell'aggiornamento.
- `scripts/SMZ.Updater.Tests`: collaudo con soli dati fittizi e simulazione delle interruzioni.
- `scripts/Publish-Aggiornamento.ps1`: incorpora una distribuzione operativa già verificata in un eseguibile autonomo.
- `scripts/updater-package/LEGGIMI-AGGIORNAMENTO.txt`: istruzioni per l'operatore.
- `SMZ.Conta.App/App.xaml.cs`: controllo del marcatore prima di aprire il database.

La pubblicazione richiede prima una distribuzione operativa corrente. Esempio:

```powershell
powershell -NoProfile -ExecutionPolicy Bypass -File scripts/Publish-Operativo.ps1 -PackageName SMZ-Installazione-Dati-Reali-win-x64-2026-11-18-Missioni
powershell -NoProfile -ExecutionPolicy Bypass -File scripts/Test-Pacchetto-Operativo.ps1 -ZipPath dist/SMZ-Installazione-Dati-Reali-win-x64-2026-11-18-Missioni.zip
powershell -NoProfile -ExecutionPolicy Bypass -File scripts/Publish-Aggiornamento.ps1 -PackageName SMZ-Aggiornamento-win-x64-2026-11-18 -OperationalPackageDirectory dist/SMZ-Installazione-Dati-Reali-win-x64-2026-11-18-Missioni
```

L'updater contiene la versione operativa pubblicata: per una consegna successiva occorre rigenerare sia quella versione sia l'eseguibile di aggiornamento. Non può conoscere modifiche future del codice.

## Limiti della verifica

Le prove si eseguono in cartelle isolate nel repository. Nessun aggiornamento viene applicato durante lo sviluppo al database operativo di questo PC o al PC del lavoro. Il collaudo non costituisce una verifica diretta dell'installazione del destinatario.

La versione distribuita non è firmata con un certificato Authenticode. L'impronta esterna identifica il file della consegna, ma non sostituisce una firma digitale. Eventuali avvisi NU1900 indicano che il servizio online degli avvisi NuGet non è raggiungibile, non una verifica di vulnerabilità completata.

Riferimenti tecnici: [backup online Microsoft.Data.Sqlite](https://learn.microsoft.com/dotnet/standard/data/sqlite/backup), [API BackupDatabase](https://learn.microsoft.com/en-us/dotnet/api/microsoft.data.sqlite.sqliteconnection.backupdatabase).

## Esito del collaudo e consegna

Completati **99 controlli locali**:

- **47 test applicativi Release**, compresa dashboard, navigazione, permessi, ore individuali, stampe, contabilità e ripristino;
- **25 prove del motore di aggiornamento**, comprese interruzioni prima/dopo le rinomine, recupero, SQLite WAL, pacchetti alterati e programma aperto;
- **14 verifiche della distribuzione operativa** senza dati inclusi;
- **13 verifiche di integrazione** sul contenuto estratto dall'eseguibile finale: aggiornamento di un'installazione fittizia completa, confronto del DB anche byte per byte, account/cataloghi/preferenze/collegamenti e ripristino del backup tramite il programma operativo.

Il vecchio test della dashboard presupponeva che tutte le sei card fossero comandi di navigazione. È stato aggiornato per la card provvisoria Gestione missioni richiesta dall'utente e per la presenza di Amministrazione nel menu laterale. L'intera suite passa dopo questa correzione del test.

Eseguibile: [SMZ-Aggiornamento-win-x64-2026-11-18.exe](dist/SMZ-Aggiornamento-win-x64-2026-11-18.exe), **232.875.089 byte**, autonomo Windows x64, Release, senza database incorporati.

SHA-256:

```text
A04EBE318B1F04450ABA67A16B8396097991B7AE549A711151A77792A3CDC43C
```

Istruzioni a fianco dell'eseguibile: `dist/SMZ-Aggiornamento-win-x64-2026-11-18.exe.LEGGIMI.txt`. Impronta e metadati sono nei file `.exe.sha256.txt` e `.exe.json`; riepilogo delle verifiche in `.exe.collaudo.json`.

Distribuzione operativa usata come base: `dist/SMZ-Installazione-Dati-Reali-win-x64-2026-11-18-Missioni.zip`, SHA-256 `652744CC65701D163EB62B4FB199AE3D1EC90375374114DBF2AB22074FD75A4A`.

Evidenze locali:

- `.codex-build/collaudo-updater-2026-11-18/esito-collaudo.json`;
- `.codex-build/collaudo-operativo-879d28ac0a5044a9b35aacfc3a6131d6/esito-collaudo.json`;
- `.codex-build/collaudo-aggiornamento-completo-15bce926298c44ac9c036ef1674421d8/esito-collaudo.json`.

Avvisi riscontrati: NU1900 per servizio degli avvisi NuGet non raggiungibile; firma Authenticode assente, verificata sull'eseguibile finale. Nessuna verifica eseguita sul PC del lavoro. Nessun database operativo sostituito su questo PC.
