# Pulizia del progetto SMZ — 25 novembre 2026

Eseguita su richiesta dell'utente, che ha confermato come fittizi i precedenti
dati locali e autorizzato la loro eliminazione.

## Database conservato

Unico database operativo locale: `Dati/smz-conta.db`, spostato dalla precedente
cartella temporanea `artifacts/dati-reali-pc/Dati` dopo aver chiuso SMZ.

- 21 persone, 18 servizi, 1 account.
- Cecilia Turturiello, PerID **234473**, senza il numero nel nome.
- Confronto delle 32 tabelle identico prima e dopo lo spostamento.
- Controlli SQLite di integrità e relazioni validi.
- Impronta del database identica prima e dopo lo spostamento, prima del riavvio:
  `8560206836D884F8CCD9BD8EB26DAB07698B836A9B9103A13D824ACC424544BE`.

Dopo il riavvio, il confronto conferma ancora tutte le 32 tabelle invariate.
L'impronta rilevata sul file dopo l'avvio è registrata in `verifica-finale.json`:
il confronto dei contenuti conferma la conservazione dei dati anche dopo
l'inizializzazione di SQLite da parte dell'app.

`Avvia-SMZ.ps1` e i due avvii CMD selezionano il profilo reale in `Dati`.
Se il database manca, l'avvio da questi collegamenti si ferma. La cartella è
esclusa da Git. Gli eventuali nuovi backup sono copie del database reale corretto.

## Eliminazioni

- 5.326 file del progetto: **11,04 GiB** di vecchie compilazioni, prove,
  database fittizi, backup precedenti, anteprime e distribuzioni superate.
- Altri 33 file del vecchio profilo fittizio
  `C:\Users\LENOVO\AppData\Local\SMZ\Conta`, compresi database e backup.
- Rimosse anche le copie locali precedenti alla correzione di Turturiello:
  restano il database corretto e il rapporto della correzione, senza duplicati.

Le cancellazioni sono state limitate a percorsi risolti e controllati.
Nessuna operazione è stata eseguita sulla chiavetta Kingston o sul PC del reparto.

## Materiale conservato

- Sorgenti, test, script, documenti e facsimili originali: verificati **271 file**
  invariati durante le cancellazioni. Successivamente aggiornati solo i riferimenti
  di documentazione alla nuova disposizione del progetto.
- Storia Git e configurazioni del progetto.
- Ultimo EXE di aggiornamento e relativi file di istruzioni, impronta e verifica.
- Ultimo ZIP operativo `SMZ-Installazione-Dati-Reali-win-x64-2026-11-25-Reparto.zip`
  e relativa impronta; la copia estratta duplicata è stata rimossa.
- Esiti del collaudo della distribuzione in `verifiche/distribuzione-2026-11-25`.

L'EXE da consegnare al reparto resta quello collaudato con 107 controlli:
SHA-256 `463269EFD80D5C56723C202C8C61B5C97E903C519EBDAEC06C557E4A9E89E836`.
La pulizia non ha modificato la distribuzione.

## Evidenze

- `verifiche/pulizia-2026-11-25/spostamento-dati.json`.
- `verifiche/pulizia-2026-11-25/dati-conservati.json`.
- `verifiche/pulizia-2026-11-25/rimozioni.json`.
- `verifiche/pulizia-2026-11-25/profilo-fittizio-eliminato.json`.
- `verifiche/pulizia-2026-11-25/sorgenti-prima.json`.
- `verifiche/pulizia-2026-11-25/verifica-finale.json`.
- `verifiche/pulizia-2026-11-25/backup-reale-verificato.json`.

Ricompilazione Debug completata e avvio da `Avvia-SMZ.cmd` verificato: app aperta
e reattiva, senza ricreazione del vecchio profilo AppData. L'avvio ha creato
un nuovo backup automatico del solo database reale corretto, verificato anche
per contenuto; tutte le 32 tabelle corrispondono al database conservato.
La ricompilazione ha ricreato soltanto i file necessari all'avvio locale.
