namespace SMZ.Conta.App.Models;

public enum OriginePersonaReport { Interno, Esterno, Supporto }

public readonly record struct ChiavePersonaReport(OriginePersonaReport Origine, int? PerId, string Nominativo, string Reparto);

public readonly record struct ChiaveImmersioneReport(long ServizioId, long? ImmersioneId, int? Numero);

public sealed class ReportPersonaleMensileRiga
{
    public OriginePersonaReport OriginePersona { get; set; }

    public string Reparto { get; set; } = string.Empty;

    public long? ServizioImmersioneId { get; set; }

    public DateOnly? DataDecorrenzaQualifica { get; set; }

    public long ServizioGiornalieroId { get; set; }

    public DateOnly DataServizio { get; set; }

    public string NumeroOrdineServizio { get; set; } = string.Empty;

    public int? PerId { get; set; }

    public string Qualifica { get; set; } = string.Empty;

    public string Nominativo { get; set; } = string.Empty;

    public string TipoRiga { get; set; } = string.Empty;

    public string GruppoRuolo { get; set; } = string.Empty;

    public string Localita { get; set; } = string.Empty;

    public string ScopoImmersione { get; set; } = string.Empty;

    public int? NumeroImmersione { get; set; }

    public string Apparato { get; set; } = string.Empty;

    public int? ProfonditaMetri { get; set; }

    public decimal OreImmersione { get; set; }

    public bool IsImmersione => string.Equals(TipoRiga, "Immersione", StringComparison.OrdinalIgnoreCase);

    public ChiaveImmersioneReport ChiaveImmersione => new(ServizioGiornalieroId, ServizioImmersioneId, NumeroImmersione);

    public ChiavePersonaReport ChiavePersona
    {
        get
        {
            var identificato = OriginePersona != OriginePersonaReport.Supporto && PerId is > 0;
            return new(OriginePersona, identificato ? PerId : null,
                identificato ? "" : NormalizzaIdentita(Nominativo),
                !identificato && OriginePersona == OriginePersonaReport.Esterno ? NormalizzaIdentita(Reparto) : "");
        }
    }

    public string TipoPersonaleDescrizione => OriginePersona == OriginePersonaReport.Esterno && !string.IsNullOrWhiteSpace(Reparto)
        ? $"Esterno | {Reparto}" : OriginePersona.ToString();

    private static string NormalizzaIdentita(string value) => string.Join(" ", value.Split((char[]?)null,
        StringSplitOptions.RemoveEmptyEntries)).ToUpperInvariant();

    public string DataServizioDescrizione => DataServizio.ToString("dd/MM/yyyy");

    public string PerIdDisplay => PerId?.ToString() ?? string.Empty;

    public string QualificaDisplay => QualificaFormatter.AbbreviaPerVisualizzazione(Qualifica);

    public string NumeroImmersioneDisplay => NumeroImmersione?.ToString() ?? string.Empty;

    public string ProfonditaDisplay => ProfonditaMetri is null ? string.Empty : $"{ProfonditaMetri} m";

    public string OreImmersioneDisplay => OreImmersione == 0 ? string.Empty : OreImmersione.ToString("0.##");
}
