using System.Text.Json;

namespace SMZ.Conta.App.Models;

internal static class PrecedenzePersonale
{
    private sealed record Gruppo(string Qualifica, DateOnly DataDecorrenzaQualifica, int[] PerIdInOrdine);

    // Precedenze concordate solo per persone con identica qualifica e decorrenza.
    // Il catalogo e incluso nel programma e non modifica i dati anagrafici.
    private static readonly Gruppo[] Gruppi = Carica();

    public static int GetOrdine(string qualificaNormalizzata, DateOnly? decorrenza, int? perId)
    {
        if (perId is not > 0 || decorrenza is null)
            return int.MaxValue;

        foreach (var gruppo in Gruppi)
        {
            if (gruppo.DataDecorrenzaQualifica != decorrenza
                || !string.Equals(gruppo.Qualifica, qualificaNormalizzata, StringComparison.OrdinalIgnoreCase))
                continue;

            var posizione = Array.IndexOf(gruppo.PerIdInOrdine, perId.Value);
            if (posizione >= 0)
                return posizione;
        }

        return int.MaxValue;
    }

    private static Gruppo[] Carica()
    {
        using var stream = typeof(PrecedenzePersonale).Assembly
            .GetManifestResourceStream("SMZ.PrecedenzePersonale.json")
            ?? throw new InvalidOperationException("Catalogo precedenze personale non disponibile.");
        return JsonSerializer.Deserialize<Gruppo[]>(stream)
            ?? throw new InvalidOperationException("Catalogo precedenze personale non valido.");
    }
}
