namespace SMZ.Conta.App.Models;

public sealed record AssistenzaSmzRiepilogo(string Qualifica, string Nominativo, IReadOnlyList<DateOnly> DateServizio)
{
    public int? PerId { get; init; }

    public DateOnly? DataDecorrenzaQualifica { get; init; }

    public string QualificaDisplay => QualificaFormatter.AbbreviaPerVisualizzazione(Qualifica);

    public int GiornateImpiego => DateServizio.Distinct().Count();

    public string DateServizioDescrizione => string.Join(", ", DateServizio.Distinct().Order().Select(data => data.ToString("dd/MM/yyyy")));
}
