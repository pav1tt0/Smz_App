using SMZ.Conta.App.Models;

namespace SMZ.Conta.App.Data;

public sealed partial class PersonaleRepository
{
    public List<AssistenzaSmzRiepilogo> GetAssistenzaSmzMensile(int anno, int mese)
    {
        using var connection = OpenConnection();
        var sanitari = GetSanitariPerNominativo(connection);
        using var command = connection.CreateCommand();
        // Like the off-site report, list the actual service dates independently of accounting closures.
        command.CommandText =
            """
            SELECT COALESCE(p.Qualifica, '') AS Qualifica,
                   TRIM(p.Cognome || ' ' || p.Nome) AS Nominativo,
                   GROUP_CONCAT(DISTINCT s.DataServizio) AS DateServizio,
                   p.DataDecorrenzaQualifica,
                   p.PerId
            FROM ServizioPartecipanti sp
            INNER JOIN ServiziGiornalieri s ON s.ServizioGiornalieroId = sp.ServizioGiornalieroId
            INNER JOIN Personale p ON p.PerId = sp.PerId
            WHERE sp.Presente = 1
              AND p.ProfiloPersonale = 'Sanitario'
              AND s.DataServizio >= $inizio AND s.DataServizio < $fine
            GROUP BY p.PerId, p.Qualifica, p.Cognome, p.Nome

            UNION ALL

            SELECT MAX(COALESCE(TRIM(so.Qualifica), '')) AS Qualifica,
                   TRIM(so.Nominativo) AS Nominativo,
                   GROUP_CONCAT(DISTINCT s.DataServizio) AS DateServizio,
                   NULL AS DataDecorrenzaQualifica,
                   NULL AS PerId
            FROM ServizioSupportiOccasionali so
            INNER JOIN ServiziGiornalieri s ON s.ServizioGiornalieroId = so.ServizioGiornalieroId
            WHERE so.Presente = 1
              AND TRIM(COALESCE(so.Nominativo, '')) <> ''
              AND s.DataServizio >= $inizio AND s.DataServizio < $fine
            GROUP BY UPPER(TRIM(so.Nominativo));
            """;
        var inizio = new DateOnly(anno, mese, 1);
        command.Parameters.AddWithValue("$inizio", inizio.ToString("yyyy-MM-dd"));
        command.Parameters.AddWithValue("$fine", inizio.AddMonths(1).ToString("yyyy-MM-dd"));

        using var reader = command.ExecuteReader();
        var rows = new List<AssistenzaSmzRiepilogo>();
        while (reader.Read())
        {
            var row = new AssistenzaSmzRiepilogo(reader.GetString(0), reader.GetString(1),
                reader.GetString(2).Split(',').Select(DateOnly.Parse).Distinct().Order().ToArray())
            {
                DataDecorrenzaQualifica = ParseDbDate(reader, 3),
                PerId = reader.IsDBNull(4) ? null : reader.GetInt32(4),
            };
            if (row.PerId is null && sanitari.GetValueOrDefault(NormalizzaNominativoAssistenza(row.Nominativo)) is { } persona)
                row = row with { PerId = persona.PerId, Nominativo = persona.NominativoCompleto,
                    Qualifica = persona.Qualifica, DataDecorrenzaQualifica = persona.DataDecorrenzaQualifica };
            rows.Add(row);
        }

        return rows.GroupBy(row => (row.PerId, Nome: row.PerId is null ? NormalizzaNominativoAssistenza(row.Nominativo) : ""))
            .Select(gruppo => gruppo.First() with
            {
                DateServizio = gruppo.SelectMany(row => row.DateServizio).Distinct().Order().ToArray(),
            })
            .OrdinaPerQualifica(row => row.Qualifica, row => row.Nominativo, row => row.DataDecorrenzaQualifica, perId: row => row.PerId).ToList();
    }
}
