using System.IO;
using System.IO.Compression;
using System.Reflection;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Documents;
using System.Windows.Media;
using System.Xml.Linq;
using SMZ.Conta.App.Models;
using SMZ.Conta.App.Printing;
using SMZ.Conta.App.ViewModels;

namespace SMZ.Conta.Tests;

internal static partial class Program
{
    private static void TestContabilitaWord() => ConDatabaseServiziIsolato(repository =>
    {
        PreparaRegistro(repository);
        var vm = new MainWindowViewModel { ContabilitaAnnoSelezionato = 2026 };
        vm.ContabilitaMeseSelezionato = vm.ContabilitaMesiDisponibili.Single(m => m.NumeroMese == 11);
        var output = Path.GetFullPath("artifacts/verifica-word-qualifiche-2026-12-16");
        Directory.CreateDirectory(output);
        var flags = BindingFlags.Instance | BindingFlags.NonPublic;
        XNamespace w = "http://schemas.openxmlformats.org/wordprocessingml/2006/main";
        XDocument Verifica(string name)
        {
            var before = vm.ContabilitaSmzItems.Sum(r => r.Importo);
            var document = (FlowDocument)typeof(MainWindowViewModel).GetMethod("BuildContabilitaPrintDocument", flags)!.Invoke(vm, null)!;
            var path = Path.Combine(output, name + ".docx");
            typeof(MainWindowViewModel).GetMethod("WriteContabilitaDocx", flags)!.Invoke(vm, [path]);
            using var archive = ZipFile.OpenRead(path);
            AssertTrue(archive.GetEntry("[Content_Types].xml") is not null && archive.GetEntry("_rels/.rels") is not null, "Pacchetto DOCX completo.");
            var xml = XDocument.Load(archive.GetEntry("word/document.xml")!.Open());
            var wordRows = xml.Descendants(w + "tbl").Single().Elements(w + "tr").ToList();
            var printRows = document.Blocks.OfType<Table>().Single().RowGroups[0].Rows.Cast<TableRow>().ToList();
            AssertEqual(printRows.Count, wordRows.Count, "Stesse righe della stampa, compresi i totali");
            for (var rowIndex = 0; rowIndex < printRows.Count; rowIndex++)
            {
                var cells = wordRows[rowIndex].Elements(w + "tc").ToArray();
                AssertEqual(12, cells.Length, "Dodici colonne contabili");
                for (var column = 0; column < cells.Length; column++)
                {
                    var source = printRows[rowIndex].Cells[column];
                    AssertEqual(new TextRange(source.ContentStart, source.ContentEnd).Text.TrimEnd('\r', '\n'),
                        string.Concat(cells[column].Descendants(w + "t").Select(t => t.Value)), "Stessi valori, qualifiche e totali fra stampa e Word");
                    var color = ((SolidColorBrush)source.Background).Color;
                    AssertEqual($"{color.R:X2}{color.G:X2}{color.B:X2}", (string)cells[column].Element(w + "tcPr")!.Element(w + "shd")!.Attribute(w + "fill")!, "Fasce per dipendente e colori dei totali conservati");
                }
            }
            AssertTrue(wordRows[0].Descendants(w + "tblHeader").Any() && wordRows.All(r => r.Descendants(w + "cantSplit").Any()), "Intestazioni ripetibili e righe non spezzate.");
            AssertEqual("11906", (string)xml.Descendants(w + "pgSz").Single().Attribute(w + "w")!, "Formato A4 verticale");
            AssertTrue(xml.Descendants(w + "spacing").SelectMany(e => e.Attributes())
                .Where(a => a.Name.LocalName is "before" or "after" or "line").All(a => int.TryParse(a.Value, out var value) && value >= 0), "Margini automatici WPF convertiti in spaziature Word valide.");
            var text = string.Concat(xml.Descendants(w + "t").Select(t => t.Value));
            AssertTrue(text.Contains("Novembre 2026") && text.Contains("OGGETTO") && text.Contains("IL DIRETTORE") && text.Contains("TOTALE GENERALE"), "Periodo, intestazione, firme e totali nel Word.");
            AssertEqual(before, vm.ContabilitaSmzItems.Sum(r => r.Importo), "Esportazione senza modifiche agli importi");
            return xml;
        }
        var live = Verifica("contabilita-mese-aperto");
        AssertTrue(live.Descendants(w + "t").Any(t => t.Value == "Isp.") && live.Descendants(w + "t").Any(t => t.Value == "Agt."), "Qualifiche abbreviate nel nuovo Word.");
        repository.SaveElaborazioneMensile(2026, 11, repository.GetContabilitaGiornateImpiego(2026, 11));
        vm.ReloadContabilitaCommand.Execute(null);
        Verifica("contabilita-mese-chiuso");
        vm.ContabilitaSmzFiltroNominativo = "Alfa";
        var filtered = Verifica("contabilita-filtrata");
        var filteredText = string.Concat(filtered.Descendants(w + "t").Select(t => t.Value));
        AssertTrue(filteredText.Contains("Alfa Agente") && !filteredText.Contains("Zeta Ispettore"), "Word coerente con i filtri correnti.");
        vm.ContabilitaSmzFiltroNominativo = "NESSUN-RISULTATO";
        AssertEqual(2, Verifica("contabilita-vuota").Descendants(w + "tr").Count(), "Elenco vuoto con intestazione e totale");
        vm.ContabilitaSmzItems.Add(new ContabilitaSmzSummary
        { PerId = 999, Cognome = "D'Amico & <Prova>", Nome = "Esempio", Qualifica = "Ispettore Capo Tecnico", Apparato = "C.I.", OreCi = 1.5m, Tariffa = 4m, Importo = 6m });
        AssertTrue(Verifica("contabilita-caratteri-speciali").Descendants(w + "t").Any(t => t.Value == "D'Amico & <Prova> Esempio"), "Testi XML speciali conservati nel Word.");
        AssertTrue(typeof(MainWindowViewModel).GetProperty("ExportContabilitaCsvCommand") is null, "Comando CSV rimosso.");
        var baseVm = new MainWindowViewModel(new AccessSession(0, "Base", AccessRole.Base, false));
        AssertTrue(!baseVm.ExportContabilitaDocxCommand.CanExecute(null) && vm.ExportContabilitaDocxCommand.CanExecute(null), "Permessi del nuovo export Word.");
    });

    private static void TestQualificheAbbreviateStampe() => ConDatabaseServiziIsolato(repository =>
    {
        var servizio = PreparaRegistro(repository);
        servizio.Immersioni[0].DirettoreImmersionePerId = 802;
        servizio.OperatoriSubEsterni = [new ServizioOperatoreSubEsterno { PerId = 900, Nominativo = "Esterno sigle", Qualifica = "Vice Sovrintendente", Reparto = "Altro nucleo", GruppoOperativoId = 1 }];
        servizio.SupportiOccasionali = [new ServizioSupportoOccasionale { Nominativo = "Supporto sigle", Qualifica = "Infermiere", Presente = true }];
        var flags = BindingFlags.Instance | BindingFlags.NonPublic;
        var doc = (FlowDocument)typeof(ServizioGiornalieroPrintService).GetMethod("BuildDocument", flags)!.Invoke(new ServizioGiornalieroPrintService(repository), [servizio])!;
        var text = new TextRange(doc.ContentStart, doc.ContentEnd).Text;
        AssertTrue(text.Contains("Isp. Zeta Ispettore") && text.Contains("Agt. Alfa Agente") && text.Contains("V.Sov. Esterno sigle") && text.Contains("INF. Supporto sigle"), "Sigle in servizio, responsabile, esterni e supporti.");
        var persone = servizio.Partecipanti.ToDictionary(p => p.PerId, p => repository.GetPersonaleById(p.PerId)!);
        var registro = new RegistroImmersioniMensilePrintService(repository);
        var table = (Table)typeof(RegistroImmersioniMensilePrintService).GetMethod("BuildPersonaleTable", flags)!.Invoke(registro, [servizio, persone, repository.GetCataloghiServizio()])!;
        AssertEqual("Isp.", new TextRange(table.RowGroups[0].Rows[1].Cells[0].ContentStart, table.RowGroups[0].Rows[1].Cells[0].ContentEnd).Text.Trim(), "Sigle nella tabella registro");
        var header = (Table)typeof(RegistroImmersioniMensilePrintService).GetMethod("BuildServizioHeaderTable", flags)!.Invoke(registro, [servizio, persone, repository.GetCataloghiServizio()])!;
        var headerDocument = new FlowDocument(header);
        AssertTrue(new TextRange(headerDocument.ContentStart, headerDocument.ContentEnd).Text.Contains("Isp. Zeta Ispettore"), "Sigla negli incarichi delle immersioni.");
        var output = Path.GetFullPath("artifacts/verifica-word-qualifiche-2026-12-16");
        Directory.CreateDirectory(output);
        var booklet = new LibrettoSommozzatorePrintService().BuildPaginator(persone[802], repository.GetLibrettoSommozzatore(802), 2026);
        AssertTrue(EsportaPagine(booklet, Path.Combine(output, "libretto-sigle"))[0].Contains("Isp."), "Sigla nel libretto stampato.");
        foreach (var model in new[]
        {
            MonthlyFacsimile.Assistenza("Novembre 2026", [new("Ispettore Capo Tecnico", "Esempio Tecnico", [new(2026, 11, 16)])]),
            MonthlyFacsimile.FuoriSede("Novembre 2026", [new IndennitaFuoriSedeSummary { PerId = 900, Qualifica = "Ispettore Capo Tecnico", Cognome = "Esempio", Nome = "Tecnico", DateServizio = [new(2026, 11, 16)] }]),
        })
        {
            AssertEqual("Isp.C.T.", model.Rows[0][0], "Sigla nei riepiloghi mensili e Word");
            var pages = EsportaPagine(MonthlyFacsimilePrintService.Build(model).DocumentPaginator, Path.Combine(output, model.IsAssistenza ? "assistenza-sigle" : "fuori-sede-sigle"));
            AssertTrue(pages[0].Contains("Isp.C.T."), "Sigla nella stampa dei riepiloghi mensili.");
        }
        AssertEqual("Ispettore", repository.GetPersonaleById(802)!.Qualifica, "Qualifica estesa conservata nei dati");
    });
}
