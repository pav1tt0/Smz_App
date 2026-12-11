using System.Globalization;

namespace SMZ.Conta.App.Models;

public sealed class ReportPersonaleRiepilogo
{
    public int? PerId { get; init; }
    public ChiavePersonaReport? ChiavePersona { get; init; }
    public required string Qualifica { get; init; }
    public DateOnly? DataDecorrenzaQualifica { get; init; }
    public required string Nominativo { get; init; }
    public required string TipoPersonaleDescrizione { get; init; }
    public required IReadOnlyList<DateOnly> DateServizio { get; init; }
    public int Servizi { get; init; }
    public int Immersioni { get; init; }
    public decimal OreOperatori { get; init; }

    public string QualificaDisplay => QualificaFormatter.AbbreviaPerVisualizzazione(Qualifica);
    public string DateServizioDescrizione => string.Join(", ", DateServizio.Select(data => data.ToString("dd/MM/yyyy")));
    public int Giornate => DateServizio.Count;
    public string OreOperatoriDisplay => OreOperatori.ToString("0.##", CultureInfo.CurrentCulture);

    public static IReadOnlyList<ReportPersonaleRiepilogo> Crea(IEnumerable<ReportPersonaleMensileRiga> righe) => righe
        .GroupBy(riga => riga.ChiavePersona)
        .Select(gruppo =>
        {
            var persona = gruppo.OrderByDescending(riga => riga.DataServizio)
                .ThenByDescending(riga => riga.ServizioGiornalieroId).First();
            return new ReportPersonaleRiepilogo
            {
                PerId = persona.OriginePersona == OriginePersonaReport.Interno ? persona.PerId : null,
                ChiavePersona = persona.ChiavePersona,
                Qualifica = persona.Qualifica, DataDecorrenzaQualifica = persona.DataDecorrenzaQualifica,
                Nominativo = persona.Nominativo, TipoPersonaleDescrizione = persona.TipoPersonaleDescrizione,
                DateServizio = gruppo.Select(riga => riga.DataServizio).Distinct().Order().ToArray(),
                Servizi = gruppo.Select(riga => riga.ServizioGiornalieroId).Distinct().Count(),
                Immersioni = gruppo.Where(riga => riga.IsImmersione).Select(riga => riga.ChiaveImmersione).Distinct().Count(),
                OreOperatori = gruppo.Sum(riga => riga.OreImmersione),
            };
        })
        .OrdinaPerQualifica(persona => persona.Qualifica, persona => persona.Nominativo,
            persona => persona.DataDecorrenzaQualifica, perId: persona => persona.PerId)
        .ThenBy(persona => persona.TipoPersonaleDescrizione, StringComparer.CurrentCultureIgnoreCase).ToArray();
}
