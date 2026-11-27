using System.Collections.ObjectModel;
using SMZ.Conta.App.Models;

namespace SMZ.Conta.App.ViewModels;

public sealed partial class MainWindowViewModel
{
    private int _reportPersonaleVistaSelezionata;
    public ObservableCollection<ReportPersonaleRiepilogo> ReportPersonaleRiepilogoItems { get; } = [];

    public int ReportPersonaleVistaSelezionata
    {
        get => _reportPersonaleVistaSelezionata;
        set
        {
            if (value is >= 0 and <= 1 && SetProperty(ref _reportPersonaleVistaSelezionata, value))
            {
                OnPropertyChanged(nameof(ReportPersonaleVistaTitolo));
                OnPropertyChanged(nameof(IsRiepilogoReportPersonale));
                OnPropertyChanged(nameof(IsDettaglioReportPersonale));
            }
        }
    }

    public string ReportPersonaleVistaTitolo => ReportPersonaleVistaSelezionata == 0 ? "Riepilogo per operatore" : "Dettaglio attività";
    public bool IsRiepilogoReportPersonale => ReportPersonaleVistaSelezionata == 0;
    public bool IsDettaglioReportPersonale => ReportPersonaleVistaSelezionata == 1;

    public int ReportPersonaleTotaleGiornate => ReportPersonaleItems.Select(riga => riga.DataServizio).Distinct().Count();
    public int ReportPersonaleTotaleServizi => ReportPersonaleItems.Select(riga => riga.ServizioGiornalieroId).Distinct().Count();
    public int ReportPersonaleTotalePartecipazioni => ReportPersonaleRiepilogoItems.Sum(persona => persona.Immersioni);
}
