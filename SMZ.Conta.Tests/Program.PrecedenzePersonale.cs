using System.Reflection;
using System.Windows.Documents;
using SMZ.Conta.App.Data;
using SMZ.Conta.App.Models;
using SMZ.Conta.App.Printing;
using SMZ.Conta.App.ViewModels;

namespace SMZ.Conta.Tests;

internal static partial class Program
{
    private static void TestPrecedenzePersonaleParita()
    {
        Personale[] persone =
        [
            new() { PerId = 98771, Cognome = "Alfa" },
            new() { PerId = 99832, Cognome = "Zeta" },
            new() { PerId = 91868, Cognome = "Beta" },
            new() { PerId = 900001, Cognome = "Alfa" },
            new() { PerId = 900002, Cognome = "Alfa" },
        ];
        foreach (var p in persone)
        {
            p.Qualifica = "V. Sov.";
            p.DataDecorrenzaQualifica = new DateOnly(2022, 1, 1);
        }
        string Ordine() => string.Join(",", persone.OrdinaPerQualifica(p => p.Qualifica,
            p => p.NominativoCompleto, p => p.DataDecorrenzaQualifica, perId: p => p.PerId).Select(p => p.PerId));

        AssertEqual("99832,98771,91868,900001,900002", Ordine(),
            "Precedenza legata ai PerID anche con cognomi diversi e qualifica abbreviata; alfabetico per gli altri");
        persone[3].DataDecorrenzaQualifica = new DateOnly(2021, 1, 1);
        persone[4].Qualifica = "Ispettore";
        AssertEqual("900002,900001,99832,98771,91868", Ordine(), "Qualifica e decorrenza prevalgono sulla precedenza");

        foreach (var p in persone) { p.Qualifica = "Vice Sovrintendente"; p.DataDecorrenzaQualifica = new DateOnly(2023, 1, 1); }
        AssertEqual("98771,900001,900002,91868,99832", Ordine(), "La precedenza non si trasferisce a una nuova decorrenza");
        foreach (var p in persone) { p.Qualifica = "Sovrintendente"; p.DataDecorrenzaQualifica = new DateOnly(2022, 1, 1); }
        AssertEqual("98771,900001,900002,91868,99832", Ordine(), "La precedenza non si trasferisce a una nuova qualifica");
        foreach (var p in persone) { p.Qualifica = "Vice Sovrintendente"; p.DataDecorrenzaQualifica = null; }
        AssertEqual("98771,900001,900002,91868,99832", Ordine(), "Data mancante senza precedenza inventata");
    }

    private static void TestPrecedenzePersonaleServizi() => ConDatabaseServiziIsolato(repository =>
    {
        (int Id, string Cognome, string Nome)[] dati =
        [
            (98771, "Deferrari", "Luca"), (91868, "Smeraldi", "Nicola"), (99832, "Giambalvo", "Mario"),
        ];
        foreach (var d in dati)
        {
            var persona = CreaPersonale(d.Id, d.Cognome, d.Nome, $"PARITA{d.Id}", "");
            persona.Qualifica = "Vice Sovrintendente";
            persona.DataDecorrenzaQualifica = new DateOnly(2022, 1, 1);
            repository.SavePersonale(persona, true);
        }
        const string atteso = "99832,98771,91868";
        string[] nomi = ["Giambalvo Mario", "Deferrari Luca", "Smeraldi Nicola"];
        AssertEqual(atteso, string.Join(",", repository.SearchPersonale("", null, null).Select(p => p.PerId)), "Precedenza anagrafica");
        var access = new AccessService();
        access.CreateFirstAdministrator(99832, "PrecedenzaAdmin!2026");
        foreach (var id in new[] { 98771, 91868 }) access.CreateUser(99832, id, AccessRole.Advanced, "PrecedenzaUtente!2026");
        AssertEqual(atteso, string.Join(",", access.GetUsers().Select(p => p.PerId)), "Precedenza elenco utenti");

        var vm = new MainWindowViewModel { ServizioData = "11/12/2026", ServizioFuoriSede = true };
        AssertEqual(atteso, string.Join(",", vm.ServizioPartecipantiBozza.Select(p => p.PerId)), "Precedenza personale servizio");
        AssertEqual(atteso, string.Join(",", vm.OperatoriServizioDisponibili.Where(p => p.PerId > 0).Select(p => p.PerId)), "Precedenza selettori incarichi");
        foreach (var p in vm.ServizioPartecipantiBozza) p.Presente = true;
        AssertEqual(atteso, string.Join(",", vm.ServizioPartecipazioniContabiliUnicheBozza.Select(p => p.PerId)), "Precedenza partecipazioni");
        foreach (var r in vm.ServizioPartecipazioniContabiliUnicheBozza)
        {
            r.NumeroImmersione = 1;
            r.TipologiaImmersioneOperativa = vm.TipologieImmersioneOperativeCatalogo.Single(t => t.Codice == "ARA_ASAS");
            r.ProfonditaMetri = "10";
            r.OreImmersione = "1";
            r.CategoriaContabileOre = vm.CategorieContabiliOreCatalogo.Single(c => c.Codice == "ORD");
        }
        var idServizio = repository.SaveServizioGiornaliero(LeggiBozzaServizio(vm));
        var servizio = repository.GetServizioGiornalieroById(idServizio)!;
        AssertEqual(atteso, string.Join(",", servizio.Partecipanti.Select(p => p.PerId)), "Precedenza alla riapertura");
        AssertEqual(atteso, string.Join(",", repository.GetContabilitaGiornateImpiego(2026, 12).SmzImmersioni.Select(p => p.PerId)), "Precedenza contabilita");
        AssertEqual(atteso, string.Join(",", repository.GetRegistroImmersioniMensile(2026, 12).Select(p => p.PerId)), "Precedenza registro");
        AssertEqual(atteso, string.Join(",", repository.GetIndennitaFuoriSedeMensile(2026, 12).Select(p => p.PerId)), "Precedenza fuori sede");
        var report = repository.GetReportPersonaleMensile(2026, 12);
        AssertEqual(atteso, string.Join(",", report.Select(p => p.PerId).Distinct()), "Precedenza report");
        AssertEqual(atteso, string.Join(",", ReportPersonaleRiepilogo.Crea(report.AsEnumerable().Reverse()).Select(p => p.PerId)), "Precedenza riepilogo report");

        var documento = (FlowDocument)typeof(ServizioGiornalieroPrintService).GetMethod("BuildDocument", BindingFlags.Instance | BindingFlags.NonPublic)!
            .Invoke(new ServizioGiornalieroPrintService(repository), [servizio])!;
        VerificaOrdineNomi(new TextRange(documento.ContentStart, documento.ContentEnd).Text, nomi);
        // Reverse the input to verify that the register print applies its own shared ordering.
        servizio.Partecipanti.Reverse();
        var persone = dati.ToDictionary(d => d.Id, d => repository.GetPersonaleById(d.Id)!);
        var tabella = (Table)typeof(RegistroImmersioniMensilePrintService).GetMethod("BuildPersonaleTable", BindingFlags.Instance | BindingFlags.NonPublic)!
            .Invoke(new RegistroImmersioniMensilePrintService(repository), [servizio, persone, repository.GetCataloghiServizio()])!;
        var registro = new FlowDocument(tabella);
        VerificaOrdineNomi(new TextRange(registro.ContentStart, registro.ContentEnd).Text, nomi);

        var snapshot = repository.GetContabilitaGiornateImpiego(2026, 12);
        var importi = snapshot.SmzImmersioni.ToDictionary(p => p.PerId, p => p.Importo);
        repository.SaveElaborazioneMensile(2026, 12, snapshot);
        vm.ContabilitaAnnoSelezionato = 2026;
        vm.ContabilitaMeseSelezionato = vm.ContabilitaMesiDisponibili.Single(m => m.NumeroMese == 12);
        vm.ReloadContabilitaCommand.Execute(null);
        AssertEqual(atteso, string.Join(",", vm.ContabilitaSmzItems.Select(p => p.PerId)), "Precedenza dopo chiusura mensile");
        var stampa = (FlowDocument)typeof(MainWindowViewModel).GetMethod("BuildContabilitaPrintDocument", BindingFlags.Instance | BindingFlags.NonPublic)!.Invoke(vm, null)!;
        VerificaOrdineNomi(new TextRange(stampa.ContentStart, stampa.ContentEnd).Text, nomi);
        var xlsx = (string)typeof(MainWindowViewModel).GetMethod("BuildContabilitaWorksheetXml", BindingFlags.Instance | BindingFlags.NonPublic)!.Invoke(vm, null)!;
        VerificaOrdineNomi(xlsx, nomi);
        var word = MonthlyFacsimile.FuoriSede("Dicembre 2026", vm.IndennitaFuoriSedeItems.Reverse());
        AssertEqual(string.Join(",", nomi), string.Join(",", word.Rows.Select(r => r[1])), "Precedenza facsimile Word");
        AssertTrue(repository.GetElaborazioneMensileSnapshot(2026, 12)!.SmzImmersioni.All(p => p.Importo == importi[p.PerId]), "Importi della chiusura invariati");
        AssertTrue(persone.Values.All(p => p.DataDecorrenzaQualifica == new DateOnly(2022, 1, 1)), "Date anagrafiche invariate");
    });
}
