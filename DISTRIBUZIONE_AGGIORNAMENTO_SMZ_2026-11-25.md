# Aggiornamento SMZ per il PC del nucleo — 25 novembre 2026

Consegna operativa Windows x64: aggiorna il programma già installato conservando
il database configurato sul PC destinatario. Nessun database o backup di questo
PC è incluso; nessun dato di prova è distribuito. Runtime .NET incluso.

## File da trasferire

- `dist/SMZ-Aggiornamento-win-x64-2026-11-25.exe` — **232.920.145 byte**.
- `dist/SMZ-Aggiornamento-win-x64-2026-11-25.exe.LEGGIMI.txt` — istruzioni.
- `dist/SMZ-Aggiornamento-win-x64-2026-11-25.exe.sha256.txt` — impronta della consegna.

SHA-256 dell'EXE, ricalcolato dopo il collaudo:

```text
463269EFD80D5C56723C202C8C61B5C97E903C519EBDAEC06C557E4A9E89E836
```

## Sul PC SMZ

1. Salvare il lavoro e chiudere SMZ.
2. Copiare l'EXE sul Desktop o in Download del PC SMZ, poi aprirlo con doppio clic.
3. Attendere **Aggiornamento completato** e premere **Avvia SMZ**.
4. Accedere con gli stessi PerID e password e verificare gli ultimi servizi.

L'installazione standard viene riconosciuta automaticamente. Se richiesto,
selezionare `SMZ.App.exe` nella cartella del programma già installato. Non serve
ripristinare un backup né importare il database usato su questo PC di sviluppo.
Se la configurazione o il database non sono disponibili, l'aggiornamento si ferma.

## Tutela dei dati

L'aggiornatore apre il database sorgente in sola lettura per crearne una copia
consistente, comprensiva dei dati confermati nel WAL. Prima di sostituire il
programma verifica la copia e crea un `.smzbak` con gli export. Conserva anche
programma precedente, configurazione, preferenze e impostazioni dei backup.
Non cancella i backup storici, non cambia il percorso dei dati e non sostituisce
o azzera il database. Conserva i collegamenti Desktop e menu Start.

Le copie si trovano nella cartella sorella `<programma>-Aggiornamenti`; il
percorso effettivo viene mostrato alla fine. Se SMZ è aperto, l'aggiornamento
chiede di chiuderlo; non termina forzatamente il processo.

Il primo avvio della nuova versione applica le normali migrazioni della struttura,
inclusa quella per i tre livelli utente. Dati e credenziali restano conservati;
la copia precedente al primo avvio rimane disponibile. La correzione del PerID
di Turturiello eseguita sulla copia locale non viene applicata automaticamente
al database del reparto: l'admin può usare **Correggi PerID** nella scheda.

## Modifiche incluse

- Contabilità con la sola tabella Assistenza SMZ al posto della tabella sanitari.
- Riepiloghi mensili Assistenza SMZ e Indennità fuori sede secondo i facsimili.
- Utente base, utente avanzato e admin con i permessi richiesti.
- Correzione PerID e nominativo dall'app, riservata all'admin, con backup e
  conservazione dei collegamenti. Pulsante nella barra superiore della scheda.
- Scelta del dispositivo per il backup esterno e cartella configurabile per quello locale.
- Manuale Markdown aggiornato al 25 novembre 2026 incluso nel programma aggiornato.

## Verifica locale

**107 controlli superati**, tutti su dati fittizi isolati:

- 55 test applicativi Release sul codice corrente.
- 25 prove dell'aggiornatore, compresi WAL, interruzioni, recupero e pacchetti alterati.
- 14 verifiche della distribuzione operativa senza database inclusi.
- 13 verifiche di integrazione sull'EXE finale: DB invariato byte per byte,
  dati/account/cataloghi, impostazioni, collegamenti e ripristino del backup.

Evidenze:

- `verifiche/distribuzione-2026-11-25/updater.json`.
- `verifiche/distribuzione-2026-11-25/pacchetto.json`.
- `verifiche/distribuzione-2026-11-25/integrazione.json`.
- `dist/SMZ-Aggiornamento-win-x64-2026-11-25.exe.collaudo.json`.

Gli esiti sono stati conservati durante la pulizia del progetto; le cartelle
temporanee `.codex-build` citate al loro interno erano installazioni fittizie
di collaudo e sono state eliminate.

Base operativa verificata: `dist/SMZ-Installazione-Dati-Reali-win-x64-2026-11-25-Reparto.zip`.
SHA-256: `35F70A12BB1B9D80FF95E67DBA192A4C81DF3AB2BA1230344FE603C71B31FD55`.
Per aggiornare il programma già installato usare l'EXE indicato sopra.

L'EXE non è firmato con certificato Authenticode (`NotSigned`): Windows può
mostrare l'avviso sul produttore. Gli avvisi di build NU1900 indicano che il
servizio online degli avvisi NuGet non era raggiungibile; non costituiscono
una verifica online delle vulnerabilità completata.

Il PC destinatario non è stato verificato direttamente. Nessun aggiornamento
è stato applicato durante il collaudo ai dati operativi locali o del reparto.
La copia reale locale, ora in `Dati/smz-conta.db`, resta invariata: 21 persone e 18 servizi, confronto delle
32 tabelle identico e controlli di integrità/relazioni superati.
