using Microsoft.Data.Sqlite;
using SMZ.Conta.App.Models;

namespace SMZ.Conta.App.Data;

public sealed partial class PersonaleRepository
{
    // Applied before any service is written, including imported packages.
    private static void ValidaImmersioniSanitari(SqliteConnection connection, SqliteTransaction transaction, ServizioGiornaliero servizio)
    {
        foreach (var immersione in servizio.Immersioni)
        foreach (var partecipazione in immersione.Partecipazioni)
        {
            // SaveServizioGiornaliero receives PerID in ServizioPartecipanteId before mapping to database IDs.
            var perId = partecipazione.ServizioPartecipanteId;
            using var command = connection.CreateCommand();
            command.Transaction = transaction;
            command.CommandText = """
                SELECT p.ProfiloPersonale, TRIM(p.Cognome || ' ' || p.Nome),
                       EXISTS (SELECT 1 FROM PersonaleAbilitazioni pa
                               INNER JOIN TipiAbilitazione ta ON ta.TipoAbilitazioneId = pa.TipoAbilitazioneId
                               WHERE pa.PerId = p.PerId AND ta.Codice = 'TECNICO_IPERBARICO'),
                       (SELECT Codice FROM TipologieImmersioneOperative WHERE TipologiaImmersioneOperativaId = $apparato),
                       (SELECT Codice FROM CategorieContabiliOre WHERE CategoriaContabileOreId = $categoria)
                FROM Personale p WHERE p.PerId = $perId;
                """;
            command.Parameters.AddWithValue("$perId", perId);
            command.Parameters.AddWithValue("$apparato", (object?)partecipazione.TipologiaImmersioneOperativaId ?? DBNull.Value);
            command.Parameters.AddWithValue("$categoria", (object?)partecipazione.CategoriaContabileOreId ?? DBNull.Value);
            using var reader = command.ExecuteReader();
            if (!reader.Read() || !ProfiliPersonaleCatalogo.IsSanitario(reader.GetString(0))) continue;

            var haIncarico = immersione.DirettoreImmersionePerId == perId
                || immersione.OperatoreSoccorsoPerId == perId || immersione.AssistenteBlsdPerId == perId
                || immersione.AssistenteSanitarioPerId == perId;
            if (!servizio.Partecipanti.Any(item => item.PerId == perId && item.Presente))
                throw new InvalidOperationException($"{reader.GetString(1)}: il sanitario non risulta presente nel servizio.");
            RegoleImmersioneSanitario.Valida(reader.GetBoolean(2),
                reader.IsDBNull(3) ? null : reader.GetString(3), reader.IsDBNull(4) ? null : reader.GetString(4),
                haIncarico, reader.GetString(1));
        }
    }
}
