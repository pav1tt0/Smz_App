using System.IO;
using System.Reflection;
using System.Windows.Documents;
using SMZ.Conta.App.Data;
using SMZ.Conta.App.Models;
using SMZ.Conta.App.Printing;
using SMZ.Conta.App.ViewModels;

namespace SMZ.Conta.Tests;

internal static partial class Program
{
    private static Personale CreaInfermiereCamera(int perId, bool tecnico)
    {
        var persona = CreaSanitario(perId, "COLLAUDO", $"Infermiere {perId}", $"CAMERA{perId}", $"camera{perId}");
        persona.Qualifica = "Ispettore Tecnico";
        persona.RuoloSanitario = "Infermiere";
        if (tecnico)
            persona.Abilitazioni.Add(new PersonaleAbilitazione
            {
                TipoAbilitazioneId = 6, Tipo = CatalogoAbilitazioni.DaCodice("TECNICO_IPERBARICO"),
            });
        return persona;
    }

    private static void TestSanitarioAssistenzaECamera() => ConDatabaseServiziIsolato(repository =>
    {
        repository.SavePersonale(CreaInfermiereCamera(771, true), true);
        repository.SavePersonale(CreaInfermiereCamera(772, false), true);
        repository.SavePersonale(CreaPersonale(773, "COLLAUDO", "Operatore", "CAMERA773", "camera773"), true);
        var vm = new MainWindowViewModel { ServizioData = "10/12/2026" };
        foreach (var persona in vm.ServizioPartecipantiBozza) persona.Presente = true;
        PersonaleListItemViewModel Persona(int id) => vm.OperatoriServizioPresentiDisponibili.Single(item => item.PerId == id);
        vm.ServizioImmersioniBozza[0].AssistenteSanitario = Persona(771);
        vm.ServizioImmersioniBozza[1].AssistenteSanitario = Persona(772);
        var infermiere = vm.ServizioPartecipazioniContabiliUnicheBozza.Single(item => item.PerId == 771);
        AssertTrue(infermiere.SoloCameraIperbarica && !infermiere.IsSoloAssistenza && infermiere.MostraSceltaImmersione,
            "Il tecnico sanitario non puo scegliere la partecipazione C.I.");
        AssertTrue(infermiere.ImmersioniDisponibili.Contains(2) && !infermiere.ImmersioniDisponibili.Contains(1),
            "La partecipazione deve essere distinta dall'incarico.");
        AssertEqual("CI", infermiere.TipologieDisponibili.Single().Codice, "Unico apparato sanitario");
        AssertEqual("CI", infermiere.CategorieDisponibili.Single().Codice, "Unica categoria sanitaria");
        AssertTrue(vm.ServizioPartecipazioniContabiliUnicheBozza.Single(item => item.PerId == 772).IsSoloAssistenza,
            "Sanitario senza abilitazione reso operatore.");
        AssertTrue(LeggiBozzaServizio(vm).Immersioni.All(item => item.Partecipazioni.Count == 0), "Incarico contato come immersione.");

        // Filling a normal operator must not propagate ARA/ORD or activate a sanitary C.I. row.
        var operatore = vm.ServizioPartecipazioniContabiliUnicheBozza.Single(item => item.PerId == 773);
        operatore.NumeroImmersione = 1;
        operatore.TipologiaImmersioneOperativa = vm.TipologieImmersioneOperativeCatalogo.Single(item => item.Codice == "ARA_ASAS");
        operatore.ProfonditaMetri = "10";
        operatore.OreImmersione = "1";
        operatore.CategoriaContabileOre = vm.CategorieContabiliOreCatalogo.Single(item => item.Codice == "ORD");
        AssertTrue(infermiere.TipologiaImmersioneOperativa is null && string.IsNullOrEmpty(infermiere.OreImmersione),
            "Dati dell'operatore propagati al sanitario.");
        infermiere.NumeroImmersione = 2;
        infermiere.TipologiaImmersioneOperativa = infermiere.TipologieDisponibili.Single();
        infermiere.ProfonditaMetri = "10";
        infermiere.OreImmersione = 1.5m.ToString();
        infermiere.CategoriaContabileOre = infermiere.CategorieDisponibili.Single();
        var anteprima = infermiere.ImportoStimato;
        // Refreshing assignments must preserve the entered C.I. details.
        vm.ServizioImmersioniBozza[0].AssistenteBlsd = Persona(772);
        AssertEqual("CI", infermiere.TipologiaImmersioneOperativa?.Codice, "Apparato conservato al cambio incarichi");
        var modello = LeggiBozzaServizio(vm);
        AssertEqual(771, modello.Immersioni.Single(item => item.NumeroImmersione == 1).AssistenteSanitarioPerId, "Infermiere nella prima");
        var seconda = modello.Immersioni.Single(item => item.NumeroImmersione == 2);
        AssertEqual(772, seconda.AssistenteSanitarioPerId, "Sostituto nella seconda");
        AssertEqual(771L, seconda.Partecipazioni.Single().ServizioPartecipanteId, "Partecipazione C.I. distinta");
        var id = repository.SaveServizioGiornaliero(modello);

        var mensile = repository.GetContabilitaGiornateImpiego(2026, 12);
        var ci = mensile.SmzImmersioni.Single(item => item.PerId == 771);
        AssertEqual(1.5m, ci.OreCi, "Ore C.I. nel mensile");
        AssertEqual(0m, ci.OreOrd + ci.OreAdd + ci.OreSper, "Altre categorie non attribuite");
        AssertEqual(6m, ci.Importo, "Tariffa C.I. come operatore SMZ");
        AssertEqual(anteprima, (decimal?)ci.Importo, "Anteprima e mensile coerenti");
        AssertEqual(1, mensile.Sanitari.Single(item => item.PerId == 771).GiornateImpiego, "Giornata assistenza unica");
        AssertEqual(1, repository.GetAssistenzaSmzMensile(2026, 12).Single(item => item.PerId == 771).DateServizio.Count,
            "Assistenza senza duplicazione per immersione");
        var registro = repository.GetRegistroImmersioniMensile(2026, 12);
        var rigaCi = registro.Single(item => item.PerId == 771);
        AssertEqual(2, rigaCi.NumeroImmersione, "Registro: soltanto la seconda immersione");
        AssertEqual("Immersioni in camera iperbarica", rigaCi.CategoriaRegistro, "Categoria registro C.I.");
        AssertEqual(1.5m, repository.GetLibrettoSommozzatore(771).Single().OreImmersione, "Libretto: ore effettive C.I.");
        AssertEqual(1, repository.GetReportPersonaleMensile(2026, 12).Count(item => item.PerId == 771 && item.TipoRiga == "Immersione"),
            "Report con la partecipazione C.I.");
        vm.SelectedServizioSalvato = repository.GetServiziGiornalieriRecenti().Single(item => item.ServizioGiornalieroId == id);
        vm.OpenServizioCommand.Execute(null);
        infermiere = vm.ServizioPartecipazioniContabiliUnicheBozza.Single(item => item.PerId == 771);
        AssertEqual(2, infermiere.NumeroImmersione, "Scelta conservata dopo riapertura");
        AssertEqual("1", infermiere.NumeriImmersioneRuolo, "Assistenza nella prima conservata");
        AssertEqual("CI", infermiere.TipologiaImmersioneOperativa?.Codice, "Apparato C.I. riaperto");
        AssertEqual(1.5m, decimal.Parse(infermiere.OreImmersione), "Ore C.I. riaperte");
        AssertEqual(1, LeggiBozzaServizio(vm).Immersioni.Single(item => item.NumeroImmersione == 2).Partecipazioni.Count, "Risalvataggio senza perdita");
        vm.AggiornaLibrettoCommand.Execute(null);
        vm.LibrettoOperatore = vm.LibrettoOperatori.Single(item => item.PerId == 771);
        AssertEqual(1, vm.LibrettoImmersioni.Count, "Libretto sanitario accessibile");
        AssertTrue(vm.LibrettoOperatori.All(item => item.PerId != 772), "Sanitario senza immersioni nel libretto");
        var personaSalvata = repository.GetPersonaleById(771)!;
        AssertTrue(personaSalvata.IsProfiloSanitario && personaSalvata.IsTecnicoIperbarico && personaSalvata.RuoloSanitario == "Infermiere",
            "Profilo e abilitazione sanitaria alterati.");
        AssertEqual("Ispettore Tecnico", personaSalvata.Qualifica, "Qualifica conservata");

        var print = new ServizioGiornalieroPrintService(repository);
        var document = (FlowDocument)typeof(ServizioGiornalieroPrintService).GetMethod("BuildDocument", BindingFlags.Instance | BindingFlags.NonPublic)!
            .Invoke(print, [repository.GetServizioGiornalieroById(id)!])!;
        AssertTrue(new TextRange(document.ContentStart, document.ContentEnd).Text.Contains("C.I."), "C.I. assente dalla stampa servizio.");
        AssertTrue(new LibrettoSommozzatorePrintService().BuildPaginator(personaSalvata, repository.GetLibrettoSommozzatore(771), 2026).PageCount > 1,
            "Stampa libretto C.I. senza storico.");
        AssertTrue(new RegistroImmersioniMensilePrintService(repository).BuildPaginator(new DateOnly(2026, 12, 1), new DateOnly(2026, 12, 31)).PageCount >= 2,
            "Stampa registro senza entrambe le immersioni.");
        var exchange = new ServizioScambioService(repository);
        var file = Path.Combine(DatabasePaths.AppDataDirectory, "sanitario-camera.smzservice");
        exchange.ExportServizio(id, file);
        var imported = repository.GetServizioGiornalieroById(exchange.ImportServizio(file))!;
        AssertEqual(1.5m, imported.Immersioni.Single(item => item.NumeroImmersione == 2).Partecipazioni.Single().OreImmersione,
            "C.I. conservata nello scambio");
    });

    private static void TestSanitarioCameraVincoli() => ConDatabaseServiziIsolato(repository =>
    {
        repository.SavePersonale(CreaInfermiereCamera(781, true), true);
        var servizio = new ServizioGiornaliero
        {
            DataServizio = new DateOnly(2026, 12, 10),
            Partecipanti = [new() { PerId = 781, Presente = true, GruppoOperativoId = 3 }],
            Immersioni = [new() { NumeroImmersione = 1, Partecipazioni = [new()
            {
                ServizioPartecipanteId = 781, TipologiaImmersioneOperativaId = 4, CategoriaContabileOreId = 4,
                ProfonditaMetri = 10, FasciaProfonditaId = 1, OreImmersione = 1,
            }] }],
        };
        var partecipazione = servizio.Immersioni[0].Partecipazioni[0];
        partecipazione.TipologiaImmersioneOperativaId = 1;
        AssertThrows(() => repository.SaveServizioGiornaliero(servizio), "Sanitario ammesso in ARA.");
        partecipazione.TipologiaImmersioneOperativaId = 4;
        partecipazione.CategoriaContabileOreId = 1;
        AssertThrows(() => repository.SaveServizioGiornaliero(servizio), "Sanitario ammesso in ORD.");
        partecipazione.CategoriaContabileOreId = 4;
        servizio.Immersioni[0].AssistenteSanitarioPerId = 781;
        AssertThrows(() => repository.SaveServizioGiornaliero(servizio), "Sanitario contemporaneamente assistente e in C.I.");
        servizio.Immersioni[0].AssistenteSanitarioPerId = null;
        servizio.Partecipanti[0].Presente = false;
        AssertThrows(() => repository.SaveServizioGiornaliero(servizio), "Sanitario assente ammesso in C.I.");
        servizio.Partecipanti[0].Presente = true;
        AssertEqual(0, repository.GetServiziGiornalieriRecenti().Count, "Rifiuti senza servizi parziali");
        var id = repository.SaveServizioGiornaliero(servizio);
        var senzaTitolo = repository.GetPersonaleById(781)!;
        senzaTitolo.Abilitazioni.Clear();
        repository.SavePersonale(senzaTitolo, false);
        servizio.ServizioGiornalieroId = id;
        AssertThrows(() => repository.SaveServizioGiornaliero(servizio), "Sanitario senza abilitazione ammesso in C.I.");
        AssertEqual(1, repository.GetLibrettoSommozzatore(781).Count, "Storico conservato dopo rimozione abilitazione");
        AssertEqual(1, repository.GetServizioGiornalieroById(id)!.Immersioni[0].Partecipazioni.Count, "Aggiornamento rifiutato senza perdita dati");
        var vm = new MainWindowViewModel();
        AssertTrue(vm.LibrettoOperatori.Any(item => item.PerId == 781), "Storico non piu accessibile senza abilitazione attuale.");
        vm.SelectedServizioSalvato = repository.GetServiziGiornalieriRecenti().Single();
        vm.OpenServizioCommand.Execute(null);
        var riaperta = vm.ServizioPartecipazioniContabiliUnicheBozza.Single(item => item.PerId == 781);
        AssertEqual("CI", riaperta.TipologiaImmersioneOperativa?.Codice, "C.I. salvata visibile anche senza abilitazione attuale");
        AssertEqual(1m, decimal.Parse(riaperta.OreImmersione), "Ore salvate non eliminate dalla riapertura");
        AssertThrows(() => LeggiBozzaServizio(vm), "Salvataggio consentito dall'editor senza abilitazione attuale.");
    });
}
