# SMZ

Gestionale locale Windows per personale, servizi, immersioni, contabilità e stampe.

## Avvio su questo PC

Aprire **Avvia-SMZ.cmd**. Anche `Avvia-SMZ-Dati-Reali.cmd` usa lo stesso database.
Entrambi passano da `Avvia-SMZ.ps1`, che seleziona esclusivamente:

```text
Dati\smz-conta.db
```

Se il file manca, l'avvio si ferma senza scegliere un altro database.
La cartella `Dati` contiene dati personali ed è esclusa da Git.
I backup automatici e gli export dell'app sono relativi a questo profilo reale.

Il database conservato è quello importato il 25 novembre 2026: al momento della
pulizia contiene 21 persone e 18 servizi. Turturiello è registrata come Cecilia,
PerID **234473**. Lo spostamento nella cartella `Dati` ha conservato tutte le
32 tabelle e la stessa impronta del file.

## Ordine degli elenchi del personale

Gli elenchi di persone, a video, nelle stampe e negli export, seguono sempre la
gerarchia delle qualifiche (dalla più alta), poi la decorrenza più anziana nella
qualifica e infine cognome e nome. Le decorrenze mancanti seguono quelle note;
le qualifiche non riconosciute o mancanti vanno in fondo. Sigle e qualifiche estese
riconosciute hanno lo stesso ordine. La regola comune è
`QualificaFormatter.OrdinaPerQualifica`, basata su `GetChiaveOrdinamento`.
Si mantiene la cronologia per gli elenchi di servizi, immersioni di una singola
persona ed eventi; lo scadenziario mantiene la priorità degli avvisi.

## Cartelle principali

| Percorso | Contenuto |
| --- | --- |
| `Dati` | Unico profilo locale reale, con i suoi backup ed export. |
| `SMZ.Conta.App` | Sorgenti dell'applicazione WPF. |
| `SMZ.Conta.Tests` | Test automatici; i dati fittizi vengono creati solo nelle prove isolate. |
| `scripts` | Pubblicazione, installazione e verifica delle distribuzioni. |
| `dist` | Ultimo aggiornamento del reparto e ZIP operativo corrente, senza database inclusi. |
| `verifiche` | Esiti dei controlli della distribuzione e della pulizia, senza copie dei database. |
| `file per programma` | Facsimili e materiali originali di riferimento. |

Le directory di compilazione `bin`/`obj` vengono ricreate quando servono.
I vecchi database fittizi, i relativi backup, i collaudi temporanei, le anteprime
e le distribuzioni superate sono stati eliminati. Sono conservati codice,
documenti di progetto, facsimili e storia Git.

## Distribuzione sul PC del reparto

Usare `dist/SMZ-Aggiornamento-win-x64-2026-11-25.exe`: aggiorna il programma
installato, conservando il database già configurato su quel PC. **Non trasferire
la cartella Dati di questo progetto per un semplice aggiornamento.**

- [Manuale utente](MANUALE_UTENTE_SMZ.md).
- [Istruzioni e verifica dell'ultima distribuzione](DISTRIBUZIONE_AGGIORNAMENTO_SMZ_2026-11-25.md).
- [Esito della pulizia](PULIZIA_PROGETTO_2026-11-25.md).
- [Progetto missioni, ancora in progettazione](PROGETTO_SMZ_FUORI_SEDE_2026-11-18.md).
