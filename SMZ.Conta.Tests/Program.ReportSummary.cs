using System.IO;
using System.Text.Json;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using SMZ.Conta.App.Models;
using SMZ.Conta.App.ViewModels;
using SMZ.Conta.App.Views;

namespace SMZ.Conta.Tests;

internal static partial class Program
{
    private static void TestRiepilogoAltriReport() => ConDatabaseServiziIsolato(repository =>
    {
        var ispettore = CreaPersonale(1601, "Zeta", "Uno", "RIEP1601", "");
        ispettore.Qualifica = "Ispettore";
        var agente = CreaPersonale(1602, "Alfa", "Due", "RIEP1602", "");
        agente.Qualifica = "Agente";
        var medico = CreaPersonale(1603, "Medico", "Tre", "RIEP1603", "");
        medico.Qualifica = "Medico";
        medico.ProfiloPersonale = ProfiliPersonaleCatalogo.Sanitario;
        medico.RuoloSanitario = "Medico";
        foreach (var anagrafica in new[] { ispettore, agente, medico }) repository.SavePersonale(anagrafica, true);
        var primo = ServizioPeriodo(repository, new DateOnly(2026, 11, 4), "RIEP-A");
        primo.Partecipanti = [Presenza(1601), Presenza(1602), Presenza(1603)];
        primo.OperatoriSubEsterni = [Esterno(1601, "Zeta Uno"), Esterno(1604, "Esterno SenzaImmersione")];
        primo.SupportiOccasionali = [Supporto("Zeta Uno")];
        primo.Immersioni =
        [
            new() { NumeroImmersione = 1, Partecipazioni = [Partecipazione(1601, 1m), Partecipazione(1602, 1m)],
                PartecipazioniEsterne = [new() { ServizioOperatoreSubEsternoId = 1601, TipologiaImmersioneOperativaId = 1,
                    FasciaProfonditaId = 1, CategoriaContabileOreId = 1, ProfonditaMetri = 10, OreImmersione = .5m }] },
            new() { NumeroImmersione = 2, Partecipazioni = [Partecipazione(1601, .75m)] },
        ];
        repository.SaveServizioGiornaliero(primo);
        var secondo = ServizioPeriodo(repository, new DateOnly(2026, 11, 4), "RIEP-B");
        secondo.Partecipanti = [Presenza(1601), new() { PerId = 1603, Presente = false, GruppoOperativoId = 3 }];
        secondo.OperatoriSubEsterni = [Esterno(1601, "Zeta Uno")];
        secondo.SupportiOccasionali = [Supporto(" ZETA UNO ")];
        secondo.Immersioni = [new() { NumeroImmersione = 1, Partecipazioni = [Partecipazione(1601, .25m)] }];
        repository.SaveServizioGiornaliero(secondo);
        var terzo = ServizioPeriodo(repository, new DateOnly(2026, 11, 18), "RIEP-C");
        terzo.Partecipanti = [Presenza(1601)];
        terzo.SupportiOccasionali = [Supporto("Zeta Uno")];
        repository.SaveServizioGiornaliero(terzo);
        repository.SaveElaborazioneMensile(2026, 11, repository.GetContabilitaGiornateImpiego(2026, 11));
        var chiusuraPrima = JsonSerializer.Serialize(repository.GetElaborazioneMensileSnapshot(2026, 11));

        var vm = new MainWindowViewModel { ReportPersonaleAnnoSelezionato = 2026 };
        vm.ReportPersonaleMeseSelezionato = vm.ReportPersonaleMesiDisponibili.Single(m => m.NumeroMese == 11);
        AssertEqual(12, vm.ReportPersonaleItems.Count, "Dettaglio con immersioni, sanitari, supporti ed esterni senza immersione");
        AssertEqual(6, vm.ReportPersonaleTotalePersone, "Interni, esterni e supporti distinti anche con stesso nome e PerID");
        AssertEqual(3, vm.ReportPersonaleTotaleServizi, "Servizi distinti senza moltiplicare per gli operatori");
        AssertEqual(2, vm.ReportPersonaleTotaleGiornate, "Due servizi nello stesso giorno valgono una giornata operativa");
        AssertEqual(3, vm.ReportPersonaleTotaleImmersioni, "Immersioni condivise e stesso numero in servizi diversi");
        AssertEqual(5, vm.ReportPersonaleTotalePartecipazioni, "Partecipazioni distinte dalle immersioni effettive");
        AssertEqual(3.5m, vm.ReportPersonaleTotaleOre, "Somma delle ore individuali");
        var persona = vm.ReportPersonaleRiepilogoItems[0];
        AssertEqual("Zeta Uno", persona.Nominativo, "Riepilogo ordinato per qualifica");
        AssertEqual("Interno", persona.TipoPersonaleDescrizione, "Origine riconoscibile nel riepilogo");
        AssertEqual("04/11/2026, 18/11/2026", persona.DateServizioDescrizione, "Date distinte in ordine");
        AssertEqual(2, persona.Giornate, "Giornate del singolo operatore");
        AssertEqual(3, persona.Servizi, "Servizi del singolo operatore");
        AssertEqual(3, persona.Immersioni, "Immersioni del singolo operatore");
        AssertEqual(2m, persona.OreOperatori, "Ore effettive del singolo operatore");
        AssertTrue(vm.ReportPersonaleRiepilogoItems.Any(p => p.Nominativo == "Esterno SenzaImmersione" && p.Immersioni == 0 && p.Servizi == 1), "Esterno senza immersione incluso negli impieghi");
        AssertEqual(vm.ReportPersonaleTotaleOre, vm.ReportPersonaleRiepilogoItems.Sum(p => p.OreOperatori), "Coerenza ore tra riepilogo e dettaglio");

        vm.ReportPersonaleFiltroNominativo = "1601";
        AssertEqual(2, vm.ReportPersonaleTotalePersone, "Ricerca PerID conserva due identita distinte");
        vm.ReportPersonaleFiltroNominativo = "Zeta Uno";
        AssertEqual(3, vm.ReportPersonaleTotalePersone, "Ricerca nome comprende interno, esterno e supporto");
        AssertEqual(4, vm.ReportPersonaleTotalePartecipazioni, "Conteggio filtrato delle partecipazioni");
        AssertEqual(3, vm.ReportPersonaleTotaleImmersioni, "Conteggio filtrato delle immersioni condivise");
        AssertEqual(2.5m, vm.ReportPersonaleTotaleOre, "Ore filtrate");
        vm.ReportPersonaleFiltroNominativo = "Alfa Due";
        AssertEqual(1, vm.ReportPersonaleRiepilogoItems.Count, "Riepilogo filtrato");
        AssertEqual(1, vm.ReportPersonaleTotaleImmersioni, "Solo le immersioni della persona filtrata");
        vm.ClearReportPersonaleFiltersCommand.Execute(null);
        vm.ReportPersonalePeriodoModalita = 1;
        vm.ReportPersonaleGiorno = "04/11/2026";
        AssertEqual(1, vm.ReportPersonaleTotaleGiornate, "Totali ricalcolati sul giorno scelto");
        AssertEqual(2, vm.ReportPersonaleTotaleServizi, "Due servizi nella stessa data");
        vm.ReportPersonaleGiorno = "data errata";
        AssertTrue(vm.ReportPersonaleRiepilogoItems.Count == 0 && vm.ReportPersonaleTotaleImmersioni == 0
            && vm.ReportPersonaleTotalePartecipazioni == 0 && vm.ReportPersonaleTotaleOre == 0, "Periodo errato azzera entrambe le viste e i totali");
        vm.ReportPersonalePeriodoModalita = 0;

        var fasi = ReportPersonaleRiepilogo.Crea([
            new() { PerId = 1, Nominativo = "Esempio", Qualifica = "Ispettore", TipoRiga = "Immersione", ServizioGiornalieroId = 1,
                ServizioImmersioneId = 1, NumeroImmersione = 1, DataServizio = new(2026, 11, 4), Apparato = "ARA", OreImmersione = 1 },
            new() { PerId = 1, Nominativo = "Esempio", Qualifica = "Ispettore", TipoRiga = "Immersione", ServizioGiornalieroId = 1,
                ServizioImmersioneId = 1, NumeroImmersione = 1, DataServizio = new(2026, 11, 4), Apparato = "ARO", OreImmersione = .5m },
        ]).Single();
        AssertTrue(fasi.Immersioni == 1 && fasi.Giornate == 1 && fasi.OreOperatori == 1.5m, "Piu fasi nella stessa immersione: una partecipazione, somma delle ore");
        VerificaVisteRiepilogoReport(vm);
        AssertEqual(chiusuraPrima, JsonSerializer.Serialize(repository.GetElaborazioneMensileSnapshot(2026, 11)), "Consultazione senza modificare la chiusura contabile");

        static ServizioPartecipante Presenza(int id) => new() { PerId = id, Presente = true, GruppoOperativoId = 1 };
        static ServizioSupportoOccasionale Supporto(string nome) => new() { Nominativo = nome, Qualifica = "Agente", Presente = true };
        static ServizioOperatoreSubEsterno Esterno(int id, string nome) => new()
        { ServizioOperatoreSubEsternoId = id, PerId = id, Nominativo = nome, Qualifica = "Agente Scelto", Reparto = "Reparto Prova", GruppoOperativoId = 1 };
        static ServizioPartecipanteImmersione Partecipazione(int id, decimal ore) => new()
        { ServizioPartecipanteId = id, TipologiaImmersioneOperativaId = 1, FasciaProfonditaId = 1, CategoriaContabileOreId = 1, ProfonditaMetri = 10, OreImmersione = ore };
    });

    private static void VerificaVisteRiepilogoReport(MainWindowViewModel vm)
    {
        var output = Path.GetFullPath("artifacts/altri-report-riepiloghi-2026-11-27");
        Directory.CreateDirectory(output);
        var shell = new SMZ.Conta.App.MainWindow(new AccessSession(0, "Verifica riepilogo", AccessRole.Administrator, false));
        try
        {
            foreach (var width in new[] { 900, 1200 })
            {
                var view = new ReportsView { DataContext = vm, Resources = shell.Resources };
                Layout();
                var tabs = Discendenti(view).OfType<TabControl>().Single();
                tabs.SelectedItem = tabs.Items.OfType<TabItem>().Single(t => (string)t.Header == "Altri report");
                foreach (var mode in new[] { 0, 1 })
                {
                    var selector = (ComboBox)view.FindName("AltriReportVistaSelector");
                    selector.SelectedIndex = mode;
                    Layout();
                    AssertEqual(mode, vm.ReportPersonaleVistaSelezionata, "Selettore collegato alla visualizzazione");
                    var riepilogo = (DataGrid)view.FindName("AltriReportRiepilogoGrid");
                    var dettaglio = (DataGrid)view.FindName("AltriReportDettaglioGrid");
                    AssertEqual(mode == 0 ? Visibility.Visible : Visibility.Collapsed, riepilogo.Visibility, "Visibilita riepilogo");
                    AssertEqual(mode == 1 ? Visibility.Visible : Visibility.Collapsed, dettaglio.Visibility, "Visibilita dettaglio");
                    var grid = mode == 0 ? riepilogo : dettaglio;
                    var bounds = grid.TransformToAncestor(view).TransformBounds(new Rect(grid.RenderSize));
                    AssertTrue(bounds.Height > 90 && bounds.Width > 500 && bounds.Bottom <= 851, "Tabella consultabile senza uscire dalla pagina");
                    var parent = (Grid)grid.Parent;
                    var localBounds = grid.TransformToAncestor(parent).TransformBounds(new Rect(grid.RenderSize));
                    AssertTrue(localBounds.Bottom <= parent.ActualHeight + 1, "Tabella e barra di scorrimento entro il riquadro");
                    if (width == 900)
                        AssertEqual(Visibility.Visible, Discendenti(grid).OfType<ScrollViewer>().First().ComputedHorizontalScrollBarVisibility,
                            "Scorrimento orizzontale disponibile per raggiungere tutte le colonne");
                    AssertEqual(3, vm.ReportPersonaleTotaleImmersioni, "Cambio vista conserva filtri e conteggi");
                    var bitmap = new RenderTargetBitmap(width, 850, 96, 96, PixelFormats.Pbgra32);
                    bitmap.Render(view);
                    var encoder = new PngBitmapEncoder();
                    encoder.Frames.Add(BitmapFrame.Create(bitmap));
                    using var file = File.Create(Path.Combine(output, $"vista-{mode}-{width}.png"));
                    encoder.Save(file);
                }
                void Layout()
                {
                    view.Measure(new Size(width, 850));
                    view.Arrange(new Rect(0, 0, width, 850));
                    view.UpdateLayout();
                }
            }
        }
        finally { shell.Close(); }
    }
}
