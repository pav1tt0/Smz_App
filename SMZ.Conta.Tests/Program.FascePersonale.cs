using System.Collections.ObjectModel;
using System.ComponentModel;
using System.IO;
using System.IO.Compression;
using System.Reflection;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Documents;
using System.Windows.Media;
using System.Windows.Threading;
using System.Xml.Linq;
using SMZ.Conta.App.Infrastructure;
using SMZ.Conta.App.Models;
using SMZ.Conta.App.Printing;
using SMZ.Conta.App.ViewModels;

namespace SMZ.Conta.Tests;

internal static partial class Program
{
    private static Color ColoreFascia(bool alternata) => (Color)ColorConverter.ConvertFromString(alternata ? "#F8FAFC" : "#FFFFFF");

    private static void TestFascePersonaleSchermate() => ConDatabaseServiziIsolato(repository =>
    {
        var righe = new ObservableCollection<RegistroImmersioneRiga>
        {
            new() { PerId = 101, Cognome = "Omonimo" }, new() { PerId = 101, Cognome = "Omonimo" },
            new() { PerId = 102, Cognome = "Omonimo" }, new() { PerId = 102, Cognome = "Omonimo" },
            new() { PerId = 101, Cognome = "Omonimo", OperatoreEsterno = true },
        };
        var shell = new SMZ.Conta.App.MainWindow(new AccessSession(0, "Collaudo fasce", AccessRole.Administrator, false));
        var grid = new DataGrid { ItemsSource = righe, AutoGenerateColumns = false, IsReadOnly = true,
            EnableRowVirtualization = true, Height = 190 };
        grid.Columns.Add(new DataGridTextColumn { Header = "Nome", Binding = new Binding(nameof(RegistroImmersioneRiga.Nominativo)) });
        PersonaleRowBackgroundBehavior.SetKeyPath(grid, "ChiavePersona");
        var window = new Window { Content = grid, Width = 500, Height = 250, ShowInTaskbar = false,
            ShowActivated = false, Left = -12000, Top = -12000, WindowStartupLocation = WindowStartupLocation.Manual };
        window.Resources.MergedDictionaries.Add(shell.Resources);
        try
        {
            window.Show();
            void Layout() { Application.Current.Dispatcher.Invoke(() => { }, DispatcherPriority.ApplicationIdle); window.UpdateLayout(); }
            DataGridRow Riga(RegistroImmersioneRiga item)
            {
                grid.ScrollIntoView(item); Layout();
                return (DataGridRow)grid.ItemContainerGenerator.ContainerFromItem(item)!;
            }
            void Verifica(RegistroImmersioneRiga item, bool alternata)
            {
                var row = Riga(item);
                AssertTrue(PersonaleRowBackgroundBehavior.GetIsBanded(row), "Fascia non applicata alla riga");
                AssertEqual(alternata, PersonaleRowBackgroundBehavior.GetIsAlternate(row), "Fascia legata all'identita");
                AssertEqual(ColoreFascia(alternata), ((SolidColorBrush)row.Background).Color, "Colore effettivo della riga");
            }
            Layout();
            Verifica(righe[0], false); Verifica(righe[1], false);
            Verifica(righe[2], true); Verifica(righe[3], true);
            Verifica(righe[4], false); // Same PerID as an internal person, but a separate external identity.
            grid.SelectedItem = righe[2]; Layout();
            AssertEqual(DependencyProperty.UnsetValue, Riga(righe[2]).ReadLocalValue(Control.BackgroundProperty),
                "Il comportamento non deve imporre uno sfondo locale sopra la selezione");
            grid.UnselectAll();
            var view = CollectionViewSource.GetDefaultView(righe);
            view.SortDescriptions.Add(new SortDescription(nameof(RegistroImmersioneRiga.PerId), ListSortDirection.Descending));
            Layout(); Verifica(righe[2], false); Verifica(righe[0], true); Verifica(righe[4], false);
            view.Filter = item => ((RegistroImmersioneRiga)item).PerId == 101;
            Layout(); Verifica(righe[0], false); Verifica(righe[1], false); Verifica(righe[4], true);
            view.Filter = null; view.SortDescriptions.Clear();
            for (var n = 0; n < 40; n++)
                for (var j = 0; j < 2; j++) righe.Add(new RegistroImmersioneRiga { PerId = 200 + n, Cognome = "Operatore" });
            Layout();
            Verifica(righe[^1], false); Verifica(righe[^2], false);
            Verifica(righe[0], false); Verifica(righe[2], true);
            window.Content = null; Layout();
            window.Content = grid; Layout(); Verifica(righe[2], true);
        }
        finally { window.Close(); shell.Close(); }
    });

    private static void TestFascePersonaleProspetti() => ConDatabaseServiziIsolato(repository =>
    {
        bool[] bande = [false, false, true, true, false, false];
        void VerificaTabella(Table table, string contesto)
        {
            var dataRows = table.RowGroups[0].Rows.Cast<TableRow>().Skip(1).Take(6).ToArray();
            AssertEqual(6, dataRows.Length, contesto + ": sei righe dati");
            for (var i = 0; i < dataRows.Length; i++)
                AssertTrue(dataRows[i].Cells.Cast<TableCell>().All(c => ((SolidColorBrush)c.Background).Color == ColoreFascia(bande[i])),
                    contesto + ": colore uniforme in tutte le celle della riga " + i);
        }
        var servizio = new ServizioGiornaliero();
        var persone = new Dictionary<int, Personale>();
        var vm = new MainWindowViewModel();
        vm.ContabilitaSmzItems.Clear();
        for (var id = 101; id <= 103; id++)
        {
            persone[id] = new Personale { PerId = id, Cognome = "Omonimo", Nome = "Operatore", Qualifica = "Agente" };
            servizio.Partecipanti.Add(new ServizioPartecipante { PerId = id, ServizioPartecipanteId = id, Presente = true });
            for (var j = 0; j < 2; j++) vm.ContabilitaSmzItems.Add(new ContabilitaSmzSummary
            {
                PerId = id, Cognome = "Omonimo", Nome = "Operatore", Qualifica = "Agente",
                Apparato = j == 0 ? "A.R.A." : "A.R.O.", OreOrd = 1, Importo = 4, Tariffa = 4,
            });
        }
        for (var n = 1; n <= 2; n++) servizio.Immersioni.Add(new ServizioImmersione
        {
            NumeroImmersione = n, Partecipazioni = persone.Keys.Select(id => new ServizioPartecipanteImmersione
            { ServizioPartecipanteId = id, OreImmersione = 1 }).ToList(),
        });
        var registro = (Table)typeof(RegistroImmersioniMensilePrintService).GetMethod("BuildPersonaleTable", BindingFlags.Instance | BindingFlags.NonPublic)!
            .Invoke(new RegistroImmersioniMensilePrintService(repository), [servizio, persone, repository.GetCataloghiServizio()])!;
        VerificaTabella(registro, "Registro, anche con dipendenti omonimi");
        var contabile = (Table)typeof(MainWindowViewModel).GetMethod("BuildContabilitaPrintTable", BindingFlags.Instance | BindingFlags.NonPublic)!.Invoke(vm, null)!;
        VerificaTabella(contabile, "Contabilita");
        AssertEqual(24m, vm.ContabilitaSmzItems.Sum(r => r.Importo), "Valori contabili conservati");
        AssertTrue(((SolidColorBrush)contabile.RowGroups[0].Rows.Last().Cells[0].Background).Color != ColoreFascia(true), "Totale generale con colore distinto");

        XNamespace s = "http://schemas.openxmlformats.org/spreadsheetml/2006/main";
        var xml = (string)typeof(MainWindowViewModel).GetMethod("BuildContabilitaWorksheetXml", BindingFlags.Instance | BindingFlags.NonPublic)!.Invoke(vm, null)!;
        var rows = XDocument.Parse(xml).Descendants(s + "row").Where(r => r.Elements(s + "c").Count() == 12
            && new[] { "5", "9", "11", "13" }.Contains((string?)r.Elements(s + "c").First().Attribute("s"))).ToArray();
        AssertEqual("5,9,11,13,5,9", string.Join(",", rows.Select(r => (string?)r.Elements(s + "c").First().Attribute("s"))), "Excel: fascia per dipendente e bordo finale conservato");
        var styles = XDocument.Parse((string)typeof(MainWindowViewModel).GetMethod("BuildXlsxStyles", BindingFlags.Static | BindingFlags.NonPublic)!.Invoke(null, null)!);
        AssertEqual(15, styles.Root!.Element(s + "cellXfs")!.Elements().Count(), "Stili Excel validi");

        var model = MonthlyFacsimile.FuoriSede("Dicembre 2026", Enumerable.Range(0, 6).Select(i => new IndennitaFuoriSedeSummary
        { PerId = 101 + i / 2, Cognome = "Omonimo", Nome = "Operatore", Qualifica = "Agente", DateServizio = [new DateOnly(2026, 12, 11)] }));
        AssertTrue(model.RigheAlternate.SequenceEqual(bande), "Word: identita conservata anche dopo la conversione in testo");
        using var archive = new ZipArchive(new MemoryStream(model.Docx), ZipArchiveMode.Read);
        using var stream = archive.GetEntry("word/document.xml")!.Open();
        XNamespace w = "http://schemas.openxmlformats.org/wordprocessingml/2006/main";
        var wordRows = XDocument.Load(stream).Descendants(w + "tbl").First().Elements(w + "tr").Skip(1).ToArray();
        for (var i = 0; i < wordRows.Length; i++)
            AssertTrue(wordRows[i].Elements(w + "tc").All(c => (string?)c.Element(w + "tcPr")!.Element(w + "shd")!.Attribute(w + "fill") == (bande[i] ? "F8FAFC" : "FFFFFF")), "Word: sfondo di tutte le celle");
        var doc = MonthlyFacsimilePrintService.Build(model);
        var printRows = doc.Pages.SelectMany(p => DiscendentiCalendario<Grid>(p.GetPageRoot(false)))
            .Where(g => g.ColumnDefinitions.Count == 4 && g.Background is SolidColorBrush).ToArray();
        AssertEqual(6, printRows.Length, "Righe della stampa del riepilogo");
        for (var i = 0; i < printRows.Length; i++) AssertEqual(ColoreFascia(bande[i]), ((SolidColorBrush)printRows[i].Background).Color, "Stampa coerente con Word");
    });
}
