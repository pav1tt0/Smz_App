using Microsoft.Data.Sqlite;
using SMZ.Conta.App.Models;

namespace SMZ.Conta.App.Data;

public sealed partial class PersonaleRepository
{
    private static List<ReportPersonaleMensileRiga> GetReportPersonaleEsterniServizi(
        SqliteConnection connection, DateOnly inizio, DateOnly fine)
    {
        using var command = connection.CreateCommand();
        command.CommandText =
            """
            SELECT s.ServizioGiornalieroId, s.DataServizio, COALESCE(s.NumeroOrdineServizio, ''),
                   soe.PerId, COALESCE(soe.Qualifica, ''), soe.Nominativo, COALESCE(soe.Reparto, ''),
                   COALESCE(go.Descrizione, ''), COALESCE(lo.Descrizione, ''), COALESCE(sc.Descrizione, '')
            FROM ServizioOperatoriSubEsterni soe
            INNER JOIN ServiziGiornalieri s ON s.ServizioGiornalieroId = soe.ServizioGiornalieroId
            LEFT JOIN GruppiOperativi go ON go.GruppoOperativoId = soe.GruppoOperativoId
            LEFT JOIN LocalitaOperative lo ON lo.LocalitaOperativaId = s.LocalitaOperativaId
            LEFT JOIN ScopiImmersione sc ON sc.ScopoImmersioneId = s.ScopoImmersioneId
            WHERE s.DataServizio >= $inizio AND s.DataServizio <= $fine
              AND NOT EXISTS (SELECT 1 FROM ServizioOperatoriSubEsterniImmersioni sei
                              WHERE sei.ServizioOperatoreSubEsternoId = soe.ServizioOperatoreSubEsternoId);
            """;
        command.Parameters.AddWithValue("$inizio", inizio.ToString("yyyy-MM-dd"));
        command.Parameters.AddWithValue("$fine", fine.ToString("yyyy-MM-dd"));
        using var reader = command.ExecuteReader();
        var righe = new List<ReportPersonaleMensileRiga>();
        while (reader.Read())
            righe.Add(new ReportPersonaleMensileRiga
            {
                ServizioGiornalieroId = reader.GetInt64(0), DataServizio = DateOnly.Parse(reader.GetString(1)),
                NumeroOrdineServizio = reader.GetString(2), PerId = reader.GetInt32(3), Qualifica = reader.GetString(4),
                Nominativo = reader.GetString(5), Reparto = reader.GetString(6), GruppoRuolo = reader.GetString(7),
                Localita = reader.GetString(8), ScopoImmersione = reader.GetString(9),
                TipoRiga = "Servizio", OriginePersona = OriginePersonaReport.Esterno,
            });
        return righe;
    }
}
