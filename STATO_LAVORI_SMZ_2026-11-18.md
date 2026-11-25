# Stato lavori SMZ — chiusura del 18 novembre 2026

Promemoria richiesto dall'utente prima di chiudere. Ripartire da questo documento.

## Decisioni confermate

- Esistono due livelli di accesso: Base e Amministratore. Le funzioni amministrative restano riservate all'amministratore.
- Per il futuro lavoro fuori sede: **un solo PC per tutto il team**; registrare dati operativi, ore, immersioni e indennità, **senza importi in euro**, da valorizzare al rientro.
- Prima progetto dettagliato e revisione delle scelte, poi eventuale codice del modulo missioni.
- La pulizia delle cartelle di compilazione e dei materiali intermedi è rinviata alla fine del lavoro. Nessuna pulizia eseguita.
- Il database aggiornato del PC di lavoro è quello di riferimento. Su questo PC i dati sono per lo più fittizi e possono essere sostituiti con un backup del PC di lavoro.
- Il ripristino del backup sostituisce il database locale: non è una fusione o sincronizzazione. Nessun database reale è stato trasferito o ripristinato durante questa sessione.

## Gestione missioni

Progetto dettagliato: [PROGETTO_SMZ_FUORI_SEDE_2026-11-18.md](PROGETTO_SMZ_FUORI_SEDE_2026-11-18.md), versione 0.4. Il precedente [PIANO_SERVIZI_FUORI_SEDE.md](PIANO_SERVIZI_FUORI_SEDE.md) rinvia al progetto aggiornato.

Il progetto tratta preparazione della missione, anagrafiche minime, servizi offline, ore individuali, esterni, pacchetti versionati di esportazione/importazione, controlli contro duplicazioni, rettifiche, mesi chiusi, backup e recupero. Le scelte ancora aperte sono indicate nel progetto.

Implementata soltanto la voce provvisoria richiesta:

- La card **Gestione missioni**, con icona valigia e testo «Preparazione, servizi e rientro», sostituisce Amministrazione nella dashboard.
- La stessa voce è presente nel menù laterale per l'amministratore. Amministrazione resta nel menù laterale.
- Entrambi gli accessi mostrano **«Ci stiamo lavorando»**. Il modulo operativo fuori sede non è ancora implementato.

File interessati: `SMZ.Conta.App/Views/HomeView.xaml`, relativo code-behind, `SMZ.Conta.App/MainWindow.xaml` e relativo code-behind. Aggiornati i controlli della dashboard in `SMZ.Conta.Tests/Program.Calendario.cs`.

## Aggiornamento automatico consegnato

Creato l'aggiornatore operativo in un unico eseguibile, senza database dimostrativo. Documentazione completa: [AGGIORNAMENTO_AUTOMATICO_SMZ_2026-11-18.md](AGGIORNAMENTO_AUTOMATICO_SMZ_2026-11-18.md).

**File da distribuire:** [SMZ-Aggiornamento-win-x64-2026-11-18.exe](dist/SMZ-Aggiornamento-win-x64-2026-11-18.exe)

- Dimensione: 232.875.089 byte.
- SHA-256: `A04EBE318B1F04450ABA67A16B8396097991B7AE549A711151A77792A3CDC43C`.
- Sono presenti anche istruzioni, manifesto, hash e resoconto del collaudo accanto all'eseguibile.
- Salvare e chiudere SMZ; copiare l'aggiornatore sul Desktop o in Download, fuori dalla cartella di installazione; eseguirlo; al termine scegliere Avvia SMZ.
- Riconosce l'installazione standard oppure permette di scegliere l'eseguibile installato. Se SMZ è aperto chiede di chiuderlo e riprovare, senza terminare il programma.
- Prima della sostituzione crea backup SQLite coerente anche con WAL, pacchetto `.smzbak` con Export e copia delle altre impostazioni/dati necessari. I backup storici restano conservati.
- Conserva database, account, configurazione, preferenze, file aggiuntivi e collegamenti; salva il programma precedente e gestisce ripristino e ripresa dopo interruzioni.
- Verifica percorsi, integrità, contenuto e hash. Non crea silenziosamente un database vuoto.
- L'eseguibile non è firmato digitalmente. Il funzionamento sul PC destinatario non è stato verificato direttamente.

Sorgenti e strumenti: `scripts/SMZ.Updater/`, `scripts/SMZ.Updater.Tests/`, `scripts/Publish-Aggiornamento.ps1`, `scripts/Test-Aggiornamento.ps1`, `scripts/updater-package/`. La protezione di avvio durante la sostituzione è in `SMZ.Conta.App/App.xaml.cs`.

Pacchetto operativo di base conservato: `dist/SMZ-Installazione-Dati-Reali-win-x64-2026-11-18-Missioni.zip`, SHA-256 `652744CC65701D163EB62B4FB199AE3D1EC90375374114DBF2AB22074FD75A4A`.

## Manuale rivisto e PDF consegnato

Aggiornato [MANUALE_UTENTE_SMZ.md](MANUALE_UTENTE_SMZ.md) confrontando testi e procedure con l'applicazione. Corretti ruoli e navigazione, calendario, visite informative, servizi e ore individuali, contabilità e mesi chiusi, stampe, backup/ripristino e aggiornamento. Chiariti il libretto ancora in bozza e Gestione missioni ancora provvisoria.

Corretta anche [PROCEDURA_BACKUP_E_CAMBIO_PC_SMZ.md](PROCEDURA_BACKUP_E_CAMBIO_PC_SMZ.md): percorso Backup e archivio, salvataggio prima della chiusura, ripristino su PC già utilizzato e distinzione dall'aggiornamento del programma.

**PDF finale:** [SMZ-Manuale-Utente-2026-11-18.pdf](dist/SMZ-Manuale-Utente-2026-11-18.pdf)

- 14 pagine A4, 13 capitoli, indice con 13 collegamenti e segnalibri.
- Dimensione: 1.459.911 byte.
- SHA-256: `497A29D2B32C14C65F9C7E96804AC772B69C815087F8F8582807AC56177A589B`.
- Controllati testo completo (4.211 parole del corpo), quattro tabelle intere sulla stessa pagina, collegamenti e resa visiva di tutte le pagine.
- Generatore ripetibile: `scripts/Genera-Manuale-Pdf.py` (PyMuPDF e markdown_it).
- Resoconto: [VERIFICA_MANUALE_UTENTE_SMZ_2026-11-18.md](VERIFICA_MANUALE_UTENTE_SMZ_2026-11-18.md); riscontri in `artifacts/manuale-utente-2026-11-18/`.

Il PDF aggiornato è consegnato separatamente. EXE e ZIP già collaudati non sono stati rigenerati dopo la revisione del manuale: contengono la versione precedente del manuale. Includere la revisione corrente nella prossima distribuzione.

## Verifiche completate

**99 controlli locali superati:** 47 test applicativi Release, 25 dell'aggiornatore, 14 del pacchetto operativo, 13 di integrazione completa.

Le prove dell'aggiornatore usano dati fittizi isolati in `.codex-build`: controllano WAL, invariabilità dei dati, impostazioni, programma precedente, interruzioni e ripristino effettivo del backup con l'applicazione. Nessuna prova ha aggiornato un'installazione operativa reale.

Riscontri principali:

- `.codex-build/collaudo-updater-2026-11-18/esito-collaudo.json`
- `.codex-build/collaudo-operativo-879d28ac0a5044a9b35aacfc3a6131d6/esito-collaudo.json`
- `.codex-build/collaudo-aggiornamento-completo-15bce926298c44ac9c036ef1674421d8/esito-collaudo.json`
- `artifacts/manuale-utente-2026-11-18/verifica-pdf.json`

L'avviso NU1900 segnala l'indisponibilità del servizio online di verifica degli avvisi NuGet; non è stato completato un controllo online delle vulnerabilità.

## Stato del salvataggio e prossima ripresa

File salvati localmente. HEAD verificato: `6ae9dd0` («Rinnova la dashboard e aggiunge il calendario locale del reparto»). Le modifiche di questa sessione sono ancora **non committate**; non è stato effettuato push.

`scripts/operational-package/LEGGIMI-PRIMA.txt` modificato e `DISTRIBUZIONE_DASHBOARD_DATI_REALI_2026-11-16.md` non tracciato erano già presenti prima di questi interventi: conservarli. Gli artefatti in `dist`, `artifacts` e `.codex-build` restano sul disco e sono ignorati da Git.

Alla ripresa, secondo le priorità dell'utente:

1. Verificare l'aggiornamento sul PC di lavoro, conservando dati e backup; non considerarlo già verificato sul destinatario.
2. Eventualmente portare qui un backup `.smzbak` aggiornato del PC di lavoro tramite Backup e archivio → Ripristina da backup.
3. Rivedere il progetto missioni e le decisioni aperte prima di avviare il modulo operativo.
4. Il libretto resta in bozza: per il formato definitivo servono ancora i riferimenti/scansioni previsti.
5. Rigenerare le future distribuzioni con il manuale aggiornato. Fare pulizia soltanto quando l'utente riprenderà esplicitamente questo punto.
