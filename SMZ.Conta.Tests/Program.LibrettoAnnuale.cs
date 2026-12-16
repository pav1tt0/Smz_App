using System.IO;
using SMZ.Conta.App.Models;
using SMZ.Conta.App.Printing;
using SMZ.Conta.App.ViewModels;

namespace SMZ.Conta.Tests;

internal static partial class Program
{
    private static void TestLibrettoAnnualeDettagli() => ConDatabaseServiziIsolato(repository =>
    {
        PreparaRegistro(repository);
        foreach (var id in new[] { 803, 804 })
        {
            var direttore = CreaPersonale(id, id == 803 ? "DirettorePrimo" : "DirettoreSecondo", "Esempio", $"LIB{id}", "");
            direttore.Qualifica = id == 803 ? "Commissario Capo" : "Ispettore Capo Tecnico";
            repository.SavePersonale(direttore, true);
        }
        var servizio = ServizioPeriodo(repository, new DateOnly(2026, 12, 31), "LIB-ANNUALE");
        servizio.ResponsabileServizioPerId = 802;
        foreach (var id in new[] { 801, 803, 804 }) servizio.Partecipanti.Add(new ServizioPartecipante
        { PerId = id, Presente = true, GruppoOperativoId = 1 });
        foreach (var n in new[] { 1, 2 }) servizio.Immersioni.Add(new ServizioImmersione
        {
            NumeroImmersione = n, DirettoreImmersionePerId = n == 1 ? 803 : 804,
            Partecipazioni = [new ServizioPartecipanteImmersione
            { ServizioPartecipanteId = 801, TipologiaImmersioneOperativaId = 1, FasciaProfonditaId = 1,
              CategoriaContabileOreId = 1, ProfonditaMetri = 10, OreImmersione = n == 1 ? .5m : 1m }],
        });
        repository.SaveServizioGiornaliero(servizio);
        var successivo = ServizioPeriodo(repository, new DateOnly(2027, 1, 1), "LIB-ANNO-SUCCESSIVO");
        successivo.Partecipanti = [new ServizioPartecipante { PerId = 801, Presente = true, GruppoOperativoId = 1 }];
        successivo.Immersioni = [new ServizioImmersione { NumeroImmersione = 1, Partecipazioni = [new ServizioPartecipanteImmersione
        { ServizioPartecipanteId = 801, TipologiaImmersioneOperativaId = 1, FasciaProfonditaId = 1, CategoriaContabileOreId = 1, ProfonditaMetri = 10, OreImmersione = 1 }] }];
        repository.SaveServizioGiornaliero(successivo);
        var annuali = repository.GetLibrettoSommozzatore(801, 2026);
        AssertEqual(4, annuali.Count, "Il 31 dicembre e incluso nell'anno");
        AssertEqual(1, repository.GetLibrettoSommozzatore(801, 2027).Count, "Il primo gennaio appartiene solo all'anno successivo");
        var incarichi = annuali.Where(r => r.NumeroOrdineServizio == "LIB-ANNUALE").ToList();
        AssertEqual("Comm.C. DirettorePrimo Esempio", incarichi[0].DirettoreImmersioneDisplay, "Direttore della prima immersione");
        AssertEqual("Isp.C.T. DirettoreSecondo Esempio", incarichi[1].DirettoreImmersioneDisplay, "Direttore della seconda immersione");
        AssertTrue(annuali.Where(r => r.NumeroOrdineServizio == "REG-320").All(r => r.DirettoreImmersioneDisplay == ""), "Direttori assenti senza sostituire il responsabile servizio.");
        var vm = new MainWindowViewModel { LibrettoAnnoSelezionato = 2026 };
        vm.LibrettoOperatore = vm.LibrettoOperatori.Single(p => p.PerId == 801);
        vm.ContabilitaAnnoSelezionato = 2027;
        AssertEqual(4, vm.LibrettoImmersioni.Count, "Anno libretto indipendente dagli altri report");
        vm.LibrettoAnnoSelezionato = 2027;
        vm.AggiornaLibrettoCommand.Execute(null);
        AssertEqual(1, vm.LibrettoImmersioni.Count, "Anno e operatore conservati aggiornando");
        AssertTrue(vm.LibrettoRiepilogo.Contains("Anno 2027") && vm.LibrettoAnniDisponibili.Contains(2026), "Anno selezionato e anni disponibili.");

        var persona = repository.GetPersonaleById(801)!;
        persona.MatricolaPersonale = "MATRICOLA-DA-NON-STAMPARE";
        persona.NumeroBrevettoSmz = "BREVETTO-SMZ-TEST";
        persona.Abilitazioni =
        [
            new() { TipoAbilitazioneId = 8, Tipo = CatalogoAbilitazioni.DaCodice("BLSD"), DataConseguimento = new(2025, 6, 12), DataScadenza = new(2027, 6, 12), Note = "NOTA-ABILITAZIONE" },
            new() { TipoAbilitazioneId = 14, Tipo = CatalogoAbilitazioni.DaCodice("PATENTE_GUIDA"), Livello = "3", DataConseguimento = new(2020, 7, 10) },
            new() { TipoAbilitazioneId = 6, Tipo = CatalogoAbilitazioni.DaCodice("TECNICO_IPERBARICO"), Livello = "Avanzato", ProfonditaMetri = 45 },
            new() { TipoAbilitazioneId = 999, Tipo = new TipoAbilitazione { Descrizione = "Abilitazione storica", Attiva = false } },
        ];
        var output = Path.GetFullPath("artifacts/verifica-libretto-annuale-2026-12-16");
        Directory.CreateDirectory(output);
        var print = new LibrettoSommozzatorePrintService();
        var pages = EsportaPagine(print.BuildPaginator(persona, repository.GetLibrettoSommozzatore(801), 2026), Path.Combine(output, "libretto-annuale"));
        AssertEqual(3, pages.Count, "Frontespizio, abilitazioni e immersioni");
        AssertTrue(pages[0].Contains("Anno 2026") && pages[0].Contains("BREVETTO-SMZ-TEST")
            && !pages[0].Contains("MATRICOLA") && !pages[0].Contains("Matricola") && !pages[0].Contains("Ore") && !pages[0].Contains("ore"), "Frontespizio senza matricola e ore immersione.");
        AssertTrue(!string.Join(" ", pages).Contains("Bozza"), "Rimossi i riferimenti alla bozza.");
        foreach (var valore in new[] { "ABILITAZIONI", "BLS-D", "12/06/2025", "12/06/2027", "NOTA-ABILITAZIONE", "Avanzato", "45 m", "Abilitazione storica" })
            AssertTrue(pages[1].Contains(valore), $"Abilitazioni a pagina 2: {valore}.");
        AssertTrue(pages[2].Contains("DIRETTORE IMMERSIONE") && pages[2].Contains("Comm.C. DirettorePrimo Esempio") && pages[2].Contains("Isp.C.T. DirettoreSecondo Esempio"), "Direttori e sigle stampati nell'elenco immersioni.");
        AssertTrue(!pages[2].Contains("Serv./Imm.") && !pages[2].Contains("01/01/2027"), "Rimosso Serv./Imm. e nessuna immersione di altri anni.");
        var vuoto = new Personale { PerId = 999, Cognome = "Senza", Nome = "Dati" };
        var empty = EsportaPagine(print.BuildPaginator(vuoto, [], 2026), Path.Combine(output, "libretto-vuoto"));
        AssertTrue(empty[1].Contains("Nessuna abilitazione") && empty[2].Contains("Nessuna immersione"), "Sezioni vuote esplicite.");
        persona.Abilitazioni = Enumerable.Range(1, 16).Select(n => new PersonaleAbilitazione
        { TipoAbilitazioneId = n, Tipo = new TipoAbilitazione { Descrizione = $"ABILITAZIONE-{n:00}" }, Note = "Nota della certificazione" }).ToList();
        var many = Enumerable.Range(1, 13).Select(n => new RegistroImmersioneRiga
        {
            PerId = 801, ServizioImmersioneId = n, DataServizio = new(2026, 11, n), Localita = "Localita operativa",
            ScopoImmersione = "Ricognizione e verifica delle procedure operative", Apparato = "A.R.A./ASAS", ProfonditaMetri = 10,
            OreImmersione = .5m, DirettoreImmersioneQualifica = "Ispettore Capo Tecnico", DirettoreImmersioneNominativo = "Direttore Esempio",
        }).ToList();
        var extended = EsportaPagine(print.BuildPaginator(persona, many, 2026), Path.Combine(output, "libretto-continuazioni"));
        AssertEqual(5, extended.Count, "Continuazioni delle abilitazioni e delle immersioni");
        AssertTrue(extended[2].Contains("ABILITAZIONE-16") && extended[4].Contains("13/11/2026") && extended[4].Contains("Pagina 5"), "Ultime righe e numerazione conservate nelle continuazioni.");
        AssertEqual("Agente", repository.GetPersonaleById(801)!.Qualifica, "Dati reali del modello non alterati dalla stampa");
    });
}
