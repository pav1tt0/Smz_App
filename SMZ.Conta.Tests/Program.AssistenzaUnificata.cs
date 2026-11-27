using System.IO;
using System.IO.Compression;
using System.Reflection;
using System.Text.Json;
using System.Windows.Documents;
using System.Xml.Linq;
using SMZ.Conta.App.Models;
using SMZ.Conta.App.Printing;
using SMZ.Conta.App.ViewModels;

namespace SMZ.Conta.Tests;

internal static partial class Program
{
    private static void TestAssistenzaUnificataSenzaDuplicati() => ConDatabaseServiziIsolato(repository =>
    {
        var persona = CreaPersonale(234473, "Turturiello", "Cecilia", "ASSIST234473", "");
        persona.ProfiloPersonale = ProfiliPersonaleCatalogo.Sanitario;
        persona.Qualifica = "Ispettore Capo Tecnico";
        persona.RuoloSanitario = "Infermiere";
        persona.DataDecorrenzaQualifica = new DateOnly(2018, 1, 1);
        repository.SavePersonale(persona, true);
        var numero = 0;
        foreach (var (data, sanitario, supporto, nome, presente) in new (DateOnly, bool, bool, string, bool)[]
        {
            (new(2026, 11, 16), true, true, "TURTURIELLO Cecilia", true),
            (new(2026, 11, 18), true, true, "TURTURIELLO Cecilia", true),
            (new(2026, 11, 18), true, true, " Turturiello   CECILIA ", true),
            (new(2026, 11, 20), false, true, "Cecilia Turturiello", true),
            (new(2026, 11, 22), true, false, "", true),
            (new(2026, 11, 24), true, true, "Turturiello Cecilia", false),
            (new(2026, 10, 31), true, true, "Turturiello Cecilia", true),
            (new(2026, 12, 1), true, true, "Turturiello Cecilia", true),
        })
        {
            var servizio = ServizioPeriodo(repository, data, $"ASSIST-{++numero}");
            if (sanitario) servizio.Partecipanti.Add(new() { PerId = persona.PerId, Presente = presente, GruppoOperativoId = 3 });
            if (supporto) servizio.SupportiOccasionali.Add(new() { Nominativo = nome, Qualifica = "Isp.C.Tec.", Ruolo = "INF. Fps", Presente = presente });
            if (numero == 1) servizio.SupportiOccasionali.Add(new() { Nominativo = "Supporto Distinto", Qualifica = "Agente", Presente = true });
            repository.SaveServizioGiornaliero(servizio);
        }
        repository.SaveElaborazioneMensile(2026, 11, repository.GetContabilitaGiornateImpiego(2026, 11));
        var chiusuraPrima = JsonSerializer.Serialize(repository.GetElaborazioneMensileSnapshot(2026, 11));
        var vm = new MainWindowViewModel { ContabilitaAnnoSelezionato = 2026, ReportPersonaleAnnoSelezionato = 2026 };
        vm.ContabilitaMeseSelezionato = vm.ContabilitaMesiDisponibili.Single(m => m.NumeroMese == 11);
        vm.ReportPersonaleMeseSelezionato = vm.ReportPersonaleMesiDisponibili.Single(m => m.NumeroMese == 11);
        var riga = vm.AssistenzaMensileItems.Single(r => r.PerId == persona.PerId);
        AssertEqual(2, vm.AssistenzaMensileItems.Count, "Un solo sanitario piu il supporto distinto");
        AssertEqual("Turturiello Cecilia", riga.Nominativo, "Nome dall'anagrafica anche con maiuscole, spazi e ordine inverso");
        AssertEqual("Ispettore Capo Tecnico", riga.Qualifica, "Qualifica canonica al posto della vecchia sigla del supporto");
        AssertEqual(persona.DataDecorrenzaQualifica, riga.DataDecorrenzaQualifica, "Decorrenza conservata");
        AssertEqual(4, riga.GiornateImpiego, "Unione delle date senza sommare i conteggi delle due fonti");
        AssertEqual("16/11/2026, 18/11/2026, 20/11/2026, 22/11/2026", riga.DateServizioDescrizione,
            "Giornate esclusive di ciascuna fonte conservate, assenti e altri mesi esclusi");
        AssertTrue(vm.AssistenzaMensileStato.Contains("2 nominativi") && vm.AssistenzaMensileStato.Contains("5 giornate"), "Totali della tabella basati sull'elenco unificato");

        var model = MonthlyFacsimile.Assistenza("Novembre 2026", vm.AssistenzaMensileItems);
        AssertEqual(1, model.Rows.Count(r => r[1] == persona.NominativoCompleto), "Una riga nella stampa e nel modello Word");
        using (var zip = new ZipArchive(new MemoryStream(model.Docx), ZipArchiveMode.Read))
        {
            XNamespace w = "http://schemas.openxmlformats.org/wordprocessingml/2006/main";
            var xml = XDocument.Load(zip.GetEntry("word/document.xml")!.Open());
            AssertEqual(1, xml.Descendants(w + "tc").Count(c => string.Concat(c.Descendants(w + "t").Select(t => t.Value)) == persona.NominativoCompleto), "Nominativo una volta nel Word esportato");
        }
        var output = Path.GetFullPath("artifacts/assistenza-unificata-2026-11-27");
        Directory.CreateDirectory(output);
        var documento = (FixedDocument)typeof(MainWindowViewModel).GetMethod("BuildAssistenzaMensilePrintDocument", BindingFlags.Instance | BindingFlags.NonPublic)!.Invoke(vm, null)!;
        var text = string.Join(" ", EsportaPagine(documento.DocumentPaginator, Path.Combine(output, "assistenza-unica")));
        AssertEqual(1, text.Split(persona.NominativoCompleto, StringSplitOptions.None).Length - 1, "Nominativo una volta nella stampa A4");
        AssertTrue(text.Contains("20/11/2026") && text.Contains("22/11/2026"), "Date esclusive di entrambe le fonti presenti in stampa");

        AssertEqual(2, vm.ReportPersonaleTotalePersone, "Anche Altri report riconosce la stessa persona");
        var riepilogo = vm.ReportPersonaleRiepilogoItems.Single(r => r.Nominativo == persona.NominativoCompleto);
        AssertEqual(4, riepilogo.Giornate, "Giornate non doppie nel riepilogo per operatore");
        AssertEqual(5, riepilogo.Servizi, "Servizi distinti, compresi i due nella stessa data");
        AssertEqual(5, vm.ReportPersonaleItems.Count(r => r.PerId == persona.PerId), "Un impiego per servizio anche nel dettaglio");
        vm.ReportPersonaleFiltroNominativo = persona.PerId.ToString();
        AssertEqual(1, vm.ReportPersonaleTotalePersone, "La ricerca PerID comprende anche le presenze storiche tra i supporti");
        AssertEqual(chiusuraPrima, JsonSerializer.Serialize(repository.GetElaborazioneMensileSnapshot(2026, 11)), "Le registrazioni e la chiusura contabile restano conservate");
    });

    private static void TestAssistenzaOmonimiDistinti() => ConDatabaseServiziIsolato(repository =>
    {
        foreach (var id in new[] { 1701, 1702 })
        {
            var persona = CreaPersonale(id, "Omonimo", "Prova", $"ASSIST{id}", "");
            persona.ProfiloPersonale = ProfiliPersonaleCatalogo.Sanitario;
            repository.SavePersonale(persona, true);
        }
        var servizio = ServizioPeriodo(repository, new DateOnly(2026, 11, 16), "OMONIMI");
        servizio.Partecipanti = [new() { PerId = 1701, Presente = true, GruppoOperativoId = 3 }, new() { PerId = 1702, Presente = true, GruppoOperativoId = 3 }];
        servizio.SupportiOccasionali = [new() { Nominativo = "Omonimo Prova", Presente = true }];
        repository.SaveServizioGiornaliero(servizio);
        var righe = repository.GetAssistenzaSmzMensile(2026, 11);
        AssertEqual(3, righe.Count, "Due anagrafiche con PerID diversi non si fondono in base al solo nome");
        AssertEqual(2, righe.Count(r => r.PerId.HasValue), "Anagrafiche omonime entrambe conservate");
    });
}
