using System.Globalization;
using SMZ.Conta.App.Infrastructure;

namespace SMZ.Conta.App.ViewModels;

public sealed partial class MainWindowViewModel
{
    private int _reportPersonalePeriodoModalita;
    private int _reportPersonaleAnnoSelezionato = DateTime.Today.Year;
    private string _reportPersonaleGiorno = DateTime.Today.ToString("dd/MM/yyyy");
    private string _reportPersonaleDataDal = string.Empty;
    private string _reportPersonaleDataAl = string.Empty;

    // Only the visible mode constrains the report. Other selections remain available when switching back.
    public int ReportPersonalePeriodoModalita
    {
        get => _reportPersonalePeriodoModalita;
        set
        {
            if (value is < 0 or > 3 || value == _reportPersonalePeriodoModalita) return;
            var precedenteValido = TryGetPeriodoReportPersonale(out var inizio, out var fine, out _);
            SetProperty(ref _reportPersonalePeriodoModalita, value);
            if (value == 2 && precedenteValido
                && string.IsNullOrWhiteSpace(_reportPersonaleDataDal) && string.IsNullOrWhiteSpace(_reportPersonaleDataAl))
            {
                _reportPersonaleDataDal = inizio.ToString("dd/MM/yyyy");
                _reportPersonaleDataAl = fine.ToString("dd/MM/yyyy");
                OnPropertyChanged(nameof(ReportPersonaleDataDal));
                OnPropertyChanged(nameof(ReportPersonaleDataAl));
            }
            AggiornaPeriodoReportPersonale();
        }
    }

    public int ReportPersonaleAnnoSelezionato
    {
        get => _reportPersonaleAnnoSelezionato;
        set
        {
            if (value is >= 1 and <= 9999 && SetProperty(ref _reportPersonaleAnnoSelezionato, value))
                AggiornaPeriodoReportPersonale();
        }
    }

    public string ReportPersonaleGiorno
    {
        get => _reportPersonaleGiorno;
        set { if (SetProperty(ref _reportPersonaleGiorno, value ?? string.Empty)) AggiornaPeriodoReportPersonale(); }
    }

    public string ReportPersonaleDataDal
    {
        get => _reportPersonaleDataDal;
        set { if (SetProperty(ref _reportPersonaleDataDal, value ?? string.Empty)) AggiornaPeriodoReportPersonale(); }
    }

    public string ReportPersonaleDataAl
    {
        get => _reportPersonaleDataAl;
        set { if (SetProperty(ref _reportPersonaleDataAl, value ?? string.Empty)) AggiornaPeriodoReportPersonale(); }
    }

    public string ReportPersonalePeriodoTitolo
    {
        get
        {
            if (!TryGetPeriodoReportPersonale(out var inizio, out var fine, out _)) return "Report personale — completa il periodo";
            return ReportPersonalePeriodoModalita switch
            {
                1 => $"Report personale del {inizio:dd/MM/yyyy}",
                2 => $"Report personale dal {inizio:dd/MM/yyyy} al {fine:dd/MM/yyyy}",
                3 => $"Report personale anno {inizio.Year}",
                _ => $"Report personale {inizio.ToString("MMMM yyyy", CultureInfo.GetCultureInfo("it-IT"))}",
            };
        }
    }

    public RelayCommand ResetPeriodoReportPersonaleCommand => new(() =>
    {
        var oggi = DateTime.Today;
        _reportPersonalePeriodoModalita = 0;
        _reportPersonaleAnnoSelezionato = oggi.Year;
        _reportPersonaleMeseSelezionato = ReportPersonaleMesiDisponibili.Single(item => item.NumeroMese == oggi.Month);
        _reportPersonaleGiorno = oggi.ToString("dd/MM/yyyy");
        _reportPersonaleDataDal = _reportPersonaleDataAl = string.Empty;
        foreach (var property in new[] { nameof(ReportPersonalePeriodoModalita), nameof(ReportPersonaleAnnoSelezionato),
                     nameof(ReportPersonaleMeseSelezionato), nameof(ReportPersonaleGiorno), nameof(ReportPersonaleDataDal), nameof(ReportPersonaleDataAl) })
            OnPropertyChanged(property);
        AggiornaPeriodoReportPersonale();
    });

    private void AggiornaPeriodoReportPersonale()
    {
        if (_contabilitaSelezionePronta) CaricaReportPersonaleMensile();
    }

    private bool TryGetPeriodoReportPersonale(out DateOnly inizio, out DateOnly fine, out string errore)
    {
        if (ReportPersonalePeriodoModalita == 2)
            return TryGetIntervallo(ReportPersonaleDataDal, ReportPersonaleDataAl, out inizio, out fine, out errore);
        if (ReportPersonalePeriodoModalita == 1)
        {
            var giorno = TryParseDate(ReportPersonaleGiorno);
            inizio = fine = giorno ?? default;
            errore = giorno is null ? "Seleziona una data valida (gg/mm/aaaa)." : string.Empty;
            return giorno is not null;
        }
        var mese = ReportPersonaleMeseSelezionato?.NumeroMese ?? DateTime.Today.Month;
        inizio = new DateOnly(ReportPersonaleAnnoSelezionato, ReportPersonalePeriodoModalita == 3 ? 1 : mese, 1);
        fine = ReportPersonalePeriodoModalita == 3
            ? new DateOnly(ReportPersonaleAnnoSelezionato, 12, 31)
            : new DateOnly(inizio.Year, inizio.Month, DateTime.DaysInMonth(inizio.Year, inizio.Month));
        errore = string.Empty;
        return true;
    }
}
