# Distribuzione operativa con dashboard e calendario - 16 novembre 2026

Pacchetto: [SMZ-Installazione-Dati-Reali-win-x64-2026-11-16-Dashboard.zip](dist/SMZ-Installazione-Dati-Reali-win-x64-2026-11-16-Dashboard.zip).

- Modalità operativa, Release, Windows x64, runtime incluso.
- Codice applicativo: commit `6ae9dd0595f00ae56463264996a77d18504a8620`.
- Dimensione ZIP: 68.715.232 byte.
- SHA-256: `33BD49AA5F4BF7B89C53EFDB59FCCE66264048FDA7DE671986319403A3D2DC50`.
- [File del checksum](dist/SMZ-Installazione-Dati-Reali-win-x64-2026-11-16-Dashboard.zip.sha256.txt).
- Nessun database o dato dimostrativo incluso; database esistente o selezionato obbligatorio.
- Incluse la dashboard definitiva con sei card, le visite e il calendario locale con gestione degli eventi.
- Aggiornato `LEGGIMI-PRIMA.txt` con le istruzioni del calendario.

Questo ZIP è distinto dal pacchetto precedente del 16 novembre, che non includeva
la nuova dashboard. Per questo aggiornamento usare il file con suffisso `-Dashboard`.

## Aggiornare l'altro PC conservando i dati

1. Chiudere tutte le copie di SMZ sul PC da aggiornare.
2. Copiare lo ZIP ed estrarlo interamente in una cartella locale.
3. Eseguire `INSTALLA-E-AVVIA-SMZ.cmd`.
4. Alla proposta del database già in uso, scegliere **SÌ** per mantenerlo.
5. Se non viene trovato, selezionare il vecchio database reale o un backup `.smzbak`.
6. Accedere con lo stesso PerID e la stessa password già presenti nel database.

Riutilizzando il database configurato, il file resta nella sua cartella e
l'installatore crea una copia di sicurezza prima dell'avvio. Account, password,
anagrafiche, servizi e dati contabili vengono conservati. Il percorso dei dati
e della copia di sicurezza è mostrato al termine e registrato in
`installazione.json` nella cartella del programma installato.

Al primo avvio il programma aggiunge la tabella del calendario senza azzerare
i dati esistenti. Gli eventi del calendario saranno compresi nei backup abituali.
Le visite mediche non vengono trasformate automaticamente in eventi.
Se il database configurato non è disponibile, l'avvio si ferma senza passare a
un database vuoto o dimostrativo.

## Verifiche effettuate

- `dotnet run --project SMZ.Conta.Tests -c Release --no-restore -v quiet`: 47 controlli superati su dati isolati.
- Pubblicazione Release autonoma win-x64 riuscita tramite `scripts/Publish-Operativo.ps1`.
- `scripts/Test-Pacchetto-Operativo.ps1`: 14 verifiche della distribuzione superate.
- Verificati riutilizzo e reinstallazione senza cambiare il file del database, conservazione di account/cataloghi, backup prima dell'avvio, importazione DB e `.smzbak`, Export e collegamenti.
- Verificati anche il rifiuto di database non validi e di pacchetti alterati, l'assenza di DB distribuiti e l'obbligo di usare un database reale.
- SHA-256 ricalcolato sullo ZIP finale e confrontato con il report di collaudo.

Report: [.codex-build/collaudo-operativo-45c613dda70f46be811446b6779cc741/esito-collaudo.json](.codex-build/collaudo-operativo-45c613dda70f46be811446b6779cc741/esito-collaudo.json).

L'avviso NU1900 segnala che il servizio online NuGet per verificare le
vulnerabilità non era raggiungibile: non è un errore di compilazione e non
costituisce una verifica delle vulnerabilità completata.

Installazione e aggiornamento sono stati verificati su cartelle e database di
prova nel workspace; l'altro PC non è stato ispezionato direttamente.
