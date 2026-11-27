using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using SMZ.Conta.App.Controls;
using SMZ.Conta.App.Models;
using SMZ.Conta.App.ViewModels;
using SMZ.Conta.App.Views;

namespace SMZ.Conta.Tests;

internal static partial class Program
{
    private static void TestPeriodiAltriReport() => ConDatabaseServiziIsolato(repository =>
    {
        var ispettore = CreaPersonale(1501, "Zeta", "IspettoreProva", "REPORT1501", "");
        ispettore.Qualifica = "Ispettore";
        var agente = CreaPersonale(1502, "Alfa", "AgenteProva", "REPORT1502", "");
        agente.Qualifica = "Agente";
        repository.SavePersonale(ispettore, true);
        repository.SavePersonale(agente, true);
        DateOnly[] date = [new(2024, 2, 29), new(2025, 12, 30), new(2025, 12, 31), new(2026, 1, 1),
            new(2026, 1, 2), new(2026, 11, 4), new(2026, 11, 18)];
        foreach (var giorno in date)
        {
            var servizio = ServizioPeriodo(repository, giorno, giorno.ToString("yyyyMMdd"));
            servizio.Partecipanti =
            [
                new() { PerId = agente.PerId, Presente = true, GruppoOperativoId = 1 },
                new() { PerId = ispettore.PerId, Presente = true, GruppoOperativoId = 1 },
            ];
            repository.SaveServizioGiornaliero(servizio);
        }
        var vm = new MainWindowViewModel();
        AssertEqual(DateTime.Today.Year, vm.ReportPersonaleAnnoSelezionato, "Anno iniziale del report");
        AssertEqual(date.Count(d => d.Year == DateTime.Today.Year && d.Month == DateTime.Today.Month) * 2,
            vm.ReportPersonaleItems.Count, "Report del mese corrente caricato all'apertura");
        var annoContabile = vm.ContabilitaAnnoSelezionato;
        var meseContabile = vm.ContabilitaMeseSelezionato;
        vm.ReportPersonaleAnnoSelezionato = 2025;
        vm.ReportPersonaleMeseSelezionato = vm.ReportPersonaleMesiDisponibili.Single(m => m.NumeroMese == 12);
        AssertEqual(4, vm.ReportPersonaleItems.Count, "Selezione mese e anno del report");
        AssertEqual(annoContabile, vm.ContabilitaAnnoSelezionato, "Anno contabile indipendente dal report");
        AssertEqual(meseContabile, vm.ContabilitaMeseSelezionato, "Mese contabile indipendente dal report");
        vm.ContabilitaAnnoSelezionato = 2024;
        vm.ContabilitaMeseSelezionato = vm.ContabilitaMesiDisponibili.Single(m => m.NumeroMese == 2);
        AssertEqual(4, vm.ReportPersonaleItems.Count, "Cambio contabile senza cambiare il periodo dei report");
        AssertTrue(vm.ReportPersonalePeriodoTitolo.Contains("2025"), "Titolo riferito all'anno del report");

        vm.ReportPersonalePeriodoModalita = 2;
        AssertEqual("01/12/2025", vm.ReportPersonaleDataDal, "Primo intervallo inizializzato dal mese selezionato");
        vm.ReportPersonaleDataDal = "31/12/2025";
        vm.ReportPersonaleDataAl = "01/01/2026";
        AssertEqual(4, vm.ReportPersonaleItems.Count, "Intervallo inclusivo fra due anni");
        AssertTrue(vm.ReportPersonaleItems.All(r => r.DataServizio == date[2] || r.DataServizio == date[3]), "Solo date dell'intervallo");
        AssertEqual("1501,1501,1502,1502", string.Join(",", vm.ReportPersonaleItems.Select(r => r.PerId)), "Ordine per qualifica conservato");
        vm.ReportPersonaleDataAl = "";
        AssertEqual(0, vm.ReportPersonaleItems.Count, "Date incomplete senza risultati residui");
        AssertEqual(0, vm.ReportPersonaleTotalePersone, "Totali azzerati con periodo incompleto");
        AssertTrue(vm.ReportPersonaleStato.Contains("entrambe"), "Messaggio per date incomplete");
        vm.ReportPersonaleDataAl = "30/12/2025";
        AssertTrue(vm.ReportPersonaleStato.Contains("precedere") && vm.ReportPersonaleItems.Count == 0, "Intervallo invertito segnalato");
        vm.ReportPersonalePeriodoModalita = 1;
        vm.ReportPersonaleGiorno = "29/02/2024";
        AssertEqual(2, vm.ReportPersonaleItems.Count, "Giorno preciso anche bisestile, ignorando intervallo nascosto");
        vm.ReportPersonaleGiorno = "31/02/2024";
        AssertTrue(vm.ReportPersonaleItems.Count == 0 && vm.ReportPersonaleStato.Contains("data valida"), "Giorno inesistente segnalato");
        vm.ReportPersonaleAnnoSelezionato = 2026;
        vm.ReportPersonalePeriodoModalita = 3;
        AssertEqual(8, vm.ReportPersonaleItems.Count, "Anno intero ignora giorno e intervallo non validi");
        vm.ReportPersonaleFiltroNominativo = "IspettoreProva";
        AssertEqual(4, vm.ReportPersonaleItems.Count, "Filtro nome combinato con anno intero");
        vm.ReportPersonalePeriodoModalita = 0;
        vm.ReportPersonaleMeseSelezionato = vm.ReportPersonaleMesiDisponibili.Single(m => m.NumeroMese == 11);
        AssertEqual(2, vm.ReportPersonaleItems.Count, "Filtro nome conservato cambiando periodo");
        vm.ReportPersonalePeriodoModalita = 2;
        AssertEqual("31/12/2025", vm.ReportPersonaleDataDal, "Intervallo conservato cambiando modalita");
        vm.ResetPeriodoReportPersonaleCommand.Execute(null);
        AssertEqual(0, vm.ReportPersonalePeriodoModalita, "Reimposta torna alla modalita Mese");
        AssertEqual(DateTime.Today.Year, vm.ReportPersonaleAnnoSelezionato, "Reimposta torna all'anno corrente");
        AssertEqual(DateTime.Today.Month, vm.ReportPersonaleMeseSelezionato!.NumeroMese, "Reimposta torna al mese corrente");
        AssertEqual("IspettoreProva", vm.ReportPersonaleFiltroNominativo, "Reimposta periodo conserva il nominativo");
        vm.ClearReportPersonaleFiltersCommand.Execute(null);
        AssertEqual(2024, vm.ContabilitaAnnoSelezionato, "Reimposta non altera la contabilita");

        VerificaSchermataAltriReport(vm);
    });

    private static void VerificaSchermataAltriReport(MainWindowViewModel vm)
    {
        var output = Path.GetFullPath("artifacts/altri-report-periodi-2026-11-27");
        Directory.CreateDirectory(output);
        var shell = new SMZ.Conta.App.MainWindow(new AccessSession(0, "Verifica report", AccessRole.Administrator, false));
        try
        {
            foreach (var width in new[] { 900, 1200 })
            {
                var view = new ReportsView { DataContext = vm, Resources = shell.Resources };
                view.Measure(new Size(width, 850));
                view.Arrange(new Rect(0, 0, width, 850));
                view.UpdateLayout();
                var tabs = Discendenti(view).OfType<TabControl>().Single();
                tabs.SelectedItem = tabs.Items.OfType<TabItem>().Single(t => (string)t.Header == "Altri report");
                foreach (var mode in new[] { 0, 1, 2, 3 })
                {
                    vm.ReportPersonalePeriodoModalita = mode;
                    if (mode == 1) vm.ReportPersonaleGiorno = "29/02/2024";
                    if (mode == 2)
                    {
                        vm.ReportPersonaleDataDal = "31/12/2025";
                        vm.ReportPersonaleDataAl = "01/01/2026";
                    }
                    view.Measure(new Size(width, 850));
                    view.Arrange(new Rect(0, 0, width, 850));
                    view.UpdateLayout();
                    var filter = (ReportPeriodFilter)view.FindName("AltriReportPeriodFilter");
                    AssertEqual(mode, ((ComboBox)filter.FindName("ModeSelector")).SelectedIndex, "Modalita report collegata al selettore");
                    string[] fields = ["MonthFields", "DayField", "RangeFields", "YearField"];
                    for (var i = 0; i < fields.Length; i++)
                        AssertEqual(mode == i ? Visibility.Visible : Visibility.Collapsed, ((FrameworkElement)filter.FindName(fields[i])).Visibility, "Solo i campi della modalita attiva sono visibili");
                    var bounds = filter.TransformToAncestor(view).TransformBounds(new Rect(filter.RenderSize));
                    AssertTrue(bounds.Width > 200 && bounds.Height > 30 && bounds.Top > 0 && bounds.Bottom < 500
                        && bounds.Left >= 0 && bounds.Right <= width + 1, "Periodo interamente visibile nella pagina report");
                    var bitmap = new RenderTargetBitmap(width, 850, 96, 96, PixelFormats.Pbgra32);
                    bitmap.Render(view);
                    var encoder = new PngBitmapEncoder();
                    encoder.Frames.Add(BitmapFrame.Create(bitmap));
                    using var file = File.Create(Path.Combine(output, $"modalita-{mode}-{width}.png"));
                    encoder.Save(file);
                }
            }
        }
        finally { shell.Close(); }
    }
}
