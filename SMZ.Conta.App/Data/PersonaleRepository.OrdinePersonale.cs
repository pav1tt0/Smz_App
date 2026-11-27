using Microsoft.Data.Sqlite;
using SMZ.Conta.App.Models;

namespace SMZ.Conta.App.Data;

public sealed partial class PersonaleRepository
{
    private static void CompletaDecorrenzeSnapshot(SqliteConnection connection, ContabilitaGiornateImpiegoSnapshot snapshot)
    {
        // Ordering metadata only: never recalculate or write a saved accounting closure.
        using var command = connection.CreateCommand();
        command.CommandText = "SELECT PerId, COALESCE(Qualifica, ''), DataDecorrenzaQualifica FROM Personale;";
        using var reader = command.ExecuteReader();
        var decorrenze = new Dictionary<int, (string Qualifica, DateOnly? Data)>();
        while (reader.Read()) decorrenze[reader.GetInt32(0)] = (reader.GetString(1), ParseDbDate(reader, 2));

        DateOnly? Decorrenza(int perId, string qualifica) =>
            decorrenze.TryGetValue(perId, out var persona)
            && string.Equals(persona.Qualifica.Trim(), qualifica.Trim(), StringComparison.OrdinalIgnoreCase)
                ? persona.Data : null;

        foreach (var row in snapshot.SmzImmersioni) row.DataDecorrenzaQualifica = Decorrenza(row.PerId, row.Qualifica);
        foreach (var row in snapshot.Sanitari) row.DataDecorrenzaQualifica = Decorrenza(row.PerId, row.Qualifica);
    }
}
