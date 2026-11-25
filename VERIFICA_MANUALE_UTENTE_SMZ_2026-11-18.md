# Revisione del manuale utente SMZ — 18 novembre 2026

Richiesta: controllare il manuale rispetto al programma corrente, correggerlo e produrre il PDF. La revisione riguarda la documentazione; non modifica dati, regole applicative o pacchetti di aggiornamento già consegnati.

## Correzioni e integrazioni

| Argomento | Risultato della revisione |
|---|---|
| Avvio | Distinti collegamenti dell'installazione operativa e modalità di sviluppo Debug. Descritti scelta del database, primo amministratore e credenziali. |
| Dashboard | Documentate le sei card attuali, Amministrazione nel menu e Gestione missioni con messaggio provvisorio. Eliminati riferimenti a riquadri operativi non più presenti nella dashboard. |
| Calendario reparto | Aggiunte consultazione, appuntamenti, scadenze, modifica, completamento e inclusione nel backup. Distinto dallo scadenzario medico. |
| Personale | Verificati profili, abilitazioni uniche, visite informative e cessazione. Precisato il blocco della cancellazione di una scheda collegata ai servizi. |
| Servizi | Descritti Mese/Giorno/Intervallo, Reimposta, numero annuale, natanti, colonne effettive, esterni e ore individuali conservate. |
| Backup | Corretta la navigazione in Backup e archivio. Distinti dati salvati nell'editor, backup automatico, ripristino completo e archivio anagrafico. |
| Trasferimento dati | Esplicitato che il ripristino sostituisce l'archivio e non unisce né sincronizza i PC. Inclusi account e calendario; chiariti i limiti dei file Export e delle impostazioni esterne. |
| Contabilità | Precisati tariffe finali, Chiudi mese, Rigenera chiusura, CSV da periodo chiuso e conservazione dei prospetti precedenti. |
| Stampe | Aggiunti intervallo Dal–Al, Usa mese, registro A4 per immersione, stampa compatta, Excel/CSV/Word e stampa su PDF. |
| Libretto | Documentati storico completo, esclusione degli esterni omonimi per PerID e carattere provvisorio della Stampa bozza A4. |
| Amministrazione | Aggiunta la gestione del catalogo Abilitazioni con Salva abilitazioni. Verificate operazioni su account, località, mezzi e tariffe. |
| Missioni | Distinti progetto futuro e vecchio .smzsvc, con limiti attuali su duplicati e partecipazioni esterne. |
| Aggiornamento EXE | Aggiunte procedura automatica, conservazione dati, copie, recupero e distinzione dal ripristino di un backup. |

## Riscontri

Confronto con XAML, comandi e modelli correnti di MainWindow, HomeView, PersonaleView, ServizioGiornalieroView, ServicePeriodFilter, ReportsView, LibrettoSommozzatoreView, CalendarioRepartoView, SettingsView e BackupArchiveView; verificati anche i percorsi di backup, ripristino, contabilità, accessi e aggiornamento automatico.

File aggiornati: `MANUALE_UTENTE_SMZ.md` e `PROCEDURA_BACKUP_E_CAMBIO_PC_SMZ.md`. Una copia del manuale precedente è conservata in `.codex-build/manuale-precedente-2026-11-18.md`.

## PDF

Consegna: **dist/SMZ-Manuale-Utente-2026-11-18.pdf**.

- 14 pagine A4 con copertina e logo esistente SMZ.
- 13 capitoli e 13 collegamenti nell'indice; segnalibri PDF presenti.
- 4 tabelle verificate integralmente nella stessa pagina, con colonne leggibili.
- 4.211 parole del corpo del manuale confrontate con il testo estratto, senza frammenti mancanti.
- Verifica dei margini, delle destinazioni dell'indice, delle pagine non vuote e dei caratteri non riconosciuti.
- Controllo visivo della panoramica completa e delle pagine con tabelle, servizi e backup.

Generazione ripetibile con `python scripts/Genera-Manuale-Pdf.py`. Anteprime, HTML ed esito dei controlli si trovano in `artifacts/manuale-utente-2026-11-18/`; l'esito aggiornato è `verifica-pdf.json`.

I precedenti EXE e ZIP di distribuzione restano immutati, con le loro impronte originali. Il PDF corrente si può consegnare separatamente insieme all'aggiornamento. Una pubblicazione successiva includerà il sorgente del manuale corrente secondo gli script di distribuzione.
