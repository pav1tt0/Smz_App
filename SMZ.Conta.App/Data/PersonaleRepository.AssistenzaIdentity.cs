using Microsoft.Data.Sqlite;
using SMZ.Conta.App.Models;

namespace SMZ.Conta.App.Data;

public sealed partial class PersonaleRepository
{
    private static string NormalizzaNominativoAssistenza(string nominativo) => string.Join(" ",
        nominativo.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries)).ToUpperInvariant();

    private static Dictionary<string, Personale?> GetSanitariPerNominativo(SqliteConnection connection)
    {
        using var command = connection.CreateCommand();
        command.CommandText =
            """
            SELECT PerId, Cognome, Nome, COALESCE(Qualifica, ''), DataDecorrenzaQualifica
            FROM Personale WHERE ProfiloPersonale = 'Sanitario';
            """;
        using var reader = command.ExecuteReader();
        var persone = new Dictionary<string, Personale?>(StringComparer.Ordinal);
        while (reader.Read())
        {
            var persona = new Personale
            {
                PerId = reader.GetInt32(0), Cognome = reader.GetString(1), Nome = reader.GetString(2),
                Qualifica = reader.GetString(3), DataDecorrenzaQualifica = ParseDbDate(reader, 4),
            };
            foreach (var nome in new[] { $"{persona.Cognome} {persona.Nome}", $"{persona.Nome} {persona.Cognome}" }
                         .Select(NormalizzaNominativoAssistenza).Where(nome => nome.Length > 0).Distinct())
            {
                if (!persone.TryGetValue(nome, out var esistente)) persone.Add(nome, persona);
                // A free-text support cannot distinguish two registered people with the same full name.
                else if (esistente?.PerId != persona.PerId) persone[nome] = null;
            }
        }
        return persone;
    }
}
