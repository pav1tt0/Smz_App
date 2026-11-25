# Procedura backup e cambio PC SMZ

Aggiornata al 18 novembre 2026; per la guida completa vedere il manuale utente corrente.

Questa procedura serve agli operatori che usano SMZ senza competenze tecniche.

## Regola principale

Non affidarsi solo al PC dove gira il programma.

Salvare le schede e i servizi con il comando Salva. Il programma crea anche copie di sicurezza dopo le principali operazioni, ma per proteggersi da guasto, furto, formattazione o cambio computer bisogna configurare una cartella di backup esterno.

Cartelle consigliate:

- chiavetta USB dedicata
- disco esterno
- cartella OneDrive o altra cartella sincronizzata approvata dall'ufficio
- cartella di rete accessibile dal reparto

## Prima configurazione

1. Aprire SMZ.
2. Andare in `Backup e archivio`.
3. Nel riquadro `Backup dati`, premere `Scegli dispositivo esterno`.
4. Scegliere la chiavetta o il disco nel selettore `Dispositivo`, che mostra nome e lettera dell'unità. Se è stato appena collegato, premere `Aggiorna`.
5. Verificare la cartella proposta oppure usare `Sfoglia...` per sceglierne una diversa, anche di rete o sincronizzata.
6. Premere `Usa cartella e crea backup`: il programma crea il primo backup e memorizza la destinazione solo se l'operazione riesce.

Per spostare la destinazione dei backup locali usare `Cambia cartella locale`.
La scelta vale anche per i backup automatici e viene ricordata alla riapertura.
Le copie precedenti restano nella loro cartella; non vengono spostate o eliminate
dal cambio di destinazione. Se non si sceglie un percorso diverso, resta in uso
la cartella locale già prevista da SMZ.

Dopo questa configurazione, ogni salvataggio importante crea:

- un backup locale sul PC
- un backup esterno nella cartella configurata

## Controllo periodico

Una volta a settimana controllare nel riquadro `Backup dati`:

- `Ultimo backup locale`
- `Ultimo backup esterno`
- `Cartella locale`
- `Cartella esterna`

Se il backup esterno non e aggiornato, collegare il supporto esterno o verificare che la cartella sia raggiungibile, poi premere `Crea backup esterno`.

## Cambio PC

Sul vecchio PC:

1. Aprire SMZ.
2. Andare in `Backup e archivio`.
3. Premere `Crea backup esterno`.
4. Verificare che il file `.smzbak` sia presente nella cartella esterna.

Sul nuovo PC:

1. Estrarre il pacchetto di installazione per dati reali.
2. Avviare `INSTALLA-E-AVVIA-SMZ.cmd`.
3. Se il database reale e gia presente e viene riconosciuto, scegliere `SI` per usarlo.
4. Altrimenti scegliere il file `.smzbak` salvato sul nuovo PC, oppure il database `.db` reale. Il file sorgente resta conservato; un altro database gia presente non viene sovrascritto.
5. L'installatore crea una copia di sicurezza, configura il database e aggiunge il collegamento `SMZ` al desktop e al menu Start.
6. Accedere con gli account presenti nel database. Se non ce ne sono, creare il primo amministratore usando un PerID dell'anagrafica reale.
7. Verificare personale, servizi e contabilita, quindi riconfigurare la cartella backup esterno.

Il pacchetto operativo non contiene dati di esempio. Non occorre creare prima un'anagrafica fittizia per poter ripristinare il backup.

## Cosa contiene il backup

Il file `.smzbak` contiene:

- database principale
- anagrafica
- abilitazioni e visite mediche
- servizi e immersioni
- contabilita ed elaborazioni mensili
- eventi del calendario reparto
- cataloghi e tariffe
- account e password memorizzate nel database
- export gia prodotti, se presenti nella cartella export dell'app

I documenti salvati in altre cartelle non sono inclusi automaticamente. Verificare e riconfigurare la destinazione dei backup esterni sul nuovo PC.

## Aggiornare i dati di un PC dove SMZ e gia presente

1. Salvare il lavoro e creare un backup `.smzbak` sul PC con i dati aggiornati.
2. Trasferire il file sul PC di destinazione.
3. Aprire `Backup e archivio` e premere `Ripristina da backup`.
4. Selezionare il file e confermare dopo averne controllato data e provenienza.
5. Il programma crea una copia di sicurezza dell'archivio corrente e applica il backup.
6. Riaprire o accedere nuovamente e verificare personale, ultimi servizi e contabilita.

Il ripristino sostituisce l'archivio locale: non unisce due database e non sincronizza automaticamente i PC. Il PC del lavoro resta l'archivio principale.

L'eseguibile di aggiornamento cambia invece il programma conservando i dati gia configurati. Le due operazioni sono distinte. La guida completa aggiornata e in [MANUALE_UTENTE_SMZ.md](MANUALE_UTENTE_SMZ.md).

## Regola pratica

Prima di interventi importanti, cambio PC, assistenza tecnica o aggiornamenti: premere sempre `Crea backup esterno`.
