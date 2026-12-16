using SMZ.Conta.App.Models;

namespace SMZ.Conta.App.Data;

public sealed partial class PersonaleRepository
{
    public List<RegistroImmersioneRiga> GetLibrettoSommozzatore(int perId, int? anno = null)
    {
        if (anno is < 1 or > 9999) throw new ArgumentOutOfRangeException(nameof(anno));
        var inizio = anno is { } year ? new DateOnly(year, 1, 1) : DateOnly.MinValue;
        var fine = anno is { } selectedYear ? new DateOnly(selectedYear, 12, 31) : DateOnly.MaxValue;
        using var connection = OpenConnection();
        var righe = GetRegistroImmersioniMensile(connection, inizio, fine, perId)
            .OrderBy(item => item.DataServizio).ThenBy(item => item.ServizioGiornalieroId)
            .ThenBy(item => item.NumeroImmersione).ThenBy(item => item.Apparato).ToList();
        using var command = connection.CreateCommand();
        command.CommandText = """
            SELECT DISTINCT si.ServizioImmersioneId,
                   COALESCE(d.Qualifica, ''), COALESCE(d.Cognome, ''), COALESCE(d.Nome, '')
            FROM ServizioImmersioni si
            INNER JOIN ServiziGiornalieri s ON s.ServizioGiornalieroId = si.ServizioGiornalieroId
            INNER JOIN ServizioPartecipantiImmersioni spi ON spi.ServizioImmersioneId = si.ServizioImmersioneId
            INNER JOIN ServizioPartecipanti sp ON sp.ServizioPartecipanteId = spi.ServizioPartecipanteId
            LEFT JOIN Personale d ON d.PerId = si.DirettoreImmersionePerId
            WHERE sp.PerId = $perId AND s.DataServizio >= $inizio AND s.DataServizio <= $fine;
            """;
        command.Parameters.AddWithValue("$perId", perId);
        command.Parameters.AddWithValue("$inizio", inizio.ToString("yyyy-MM-dd"));
        command.Parameters.AddWithValue("$fine", fine.ToString("yyyy-MM-dd"));
        var direttori = new Dictionary<long, (string Qualifica, string Nominativo)>();
        using (var reader = command.ExecuteReader())
            while (reader.Read())
                direttori[reader.GetInt64(0)] = (reader.GetString(1), $"{reader.GetString(2)} {reader.GetString(3)}".Trim());
        foreach (var riga in righe)
            if (direttori.TryGetValue(riga.ServizioImmersioneId, out var direttore))
            {
                riga.DirettoreImmersioneQualifica = direttore.Qualifica;
                riga.DirettoreImmersioneNominativo = direttore.Nominativo;
            }
        return righe;
    }
}
