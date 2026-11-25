using Microsoft.Data.Sqlite;
using SMZ.Conta.App.Models;

namespace SMZ.Conta.App.Data;

/// <summary>Corrects an identity without deleting or recreating any operational record.</summary>
public sealed class PersonaleIdentityService
{
    public static void ValidateNames(string cognome, string nome)
    {
        if (string.IsNullOrWhiteSpace(cognome) || string.IsNullOrWhiteSpace(nome))
            throw new InvalidOperationException("Cognome e nome sono obbligatori.");
        if (cognome.Any(char.IsDigit) || nome.Any(char.IsDigit))
            throw new InvalidOperationException("Cognome e nome non devono contenere numeri. Inserisci il PerID nel campo dedicato.");
    }

    public string Correct(AccessSession session, int oldPerId, int newPerId, string cognome, string nome)
    {
        ValidateNames(cognome, nome);
        if (oldPerId <= 0 || newPerId <= 0)
            throw new InvalidOperationException("Inserisci un PerID numerico maggiore di zero.");
        cognome = cognome.Trim();
        nome = nome.Trim();
        using var connection = new SqliteConnection(DatabasePaths.ConnectionString);
        connection.Open();
        // Validate before writing a backup, then recheck under the write lock.
        Validate(connection, null);
        var backup = new BackupService().CreateLocalBackup("correzione-perid");
        using var transaction = connection.BeginTransaction();
        Validate(connection, transaction);
        Execute("PRAGMA defer_foreign_keys = ON;");

        // Monthly SMZ snapshots also contain external operators. Their PerID is not
        // a reference to Personale: distinguish them by the stored identity.
        Execute("""
            UPDATE ElaborazioneMensileRighe
            SET PerId = $new, Cognome = $cognome, Nome = $nome,
                Nominativo = CASE WHEN Nominativo IS NULL THEN NULL
                                 WHEN TRIM(Nominativo) = '' THEN Nominativo
                                 ELSE $cognome || ' ' || $nome END
            WHERE PerId = $old AND (TipoRiga = 'SANITARIO' OR
                (TipoRiga = 'SMZ' AND Cognome = (SELECT Cognome FROM Personale WHERE PerId = $old)
                                  AND Nome = (SELECT Nome FROM Personale WHERE PerId = $old)));
            """);
        Execute("UPDATE Personale SET PerId = $new, Cognome = $cognome, Nome = $nome WHERE PerId = $old;");
        foreach (var (table, column) in new[]
        {
            ("PersonaleAbilitazioni", "PerId"), ("VisiteMediche", "PerId"),
            ("PersonaleAttagliamento", "PerId"), ("ServizioPartecipanti", "PerId"),
            ("ServiziGiornalieri", "ResponsabileServizioPerId"),
            ("ServizioImmersioni", "DirettoreImmersionePerId"),
            ("ServizioImmersioni", "OperatoreSoccorsoPerId"),
            ("ServizioImmersioni", "AssistenteBlsdPerId"),
            ("ServizioImmersioni", "AssistenteSanitarioPerId"), ("UtentiAccesso", "PerId"),
        })
            Execute($"UPDATE {table} SET {column} = $new WHERE {column} = $old;");

        // Archived personnel are independent historical copies with PerIdOriginale.
        // Foreign key checks cover both fresh databases and migrated installations.
        using (var check = connection.CreateCommand())
        {
            check.Transaction = transaction;
            check.CommandText = "PRAGMA foreign_key_check;";
            using var reader = check.ExecuteReader();
            if (reader.Read()) throw new InvalidOperationException("Collegamenti non validi: correzione annullata.");
        }
        transaction.Commit();
        return backup.BackupPath;

        void Execute(string sql)
        {
            using var command = connection.CreateCommand();
            command.Transaction = transaction;
            command.CommandText = sql;
            command.Parameters.AddWithValue("$old", oldPerId);
            command.Parameters.AddWithValue("$new", newPerId);
            command.Parameters.AddWithValue("$cognome", cognome);
            command.Parameters.AddWithValue("$nome", nome);
            command.ExecuteNonQuery();
        }

        void Validate(SqliteConnection db, SqliteTransaction? tx)
        {
            if (!session.IsAdministrator) throw new InvalidOperationException("Correzione riservata all'admin.");
            using var command = db.CreateCommand();
            command.Transaction = tx;
            command.Parameters.AddWithValue("$admin", session.PerId);
            command.Parameters.AddWithValue("$old", oldPerId);
            command.Parameters.AddWithValue("$new", newPerId);
#if DEBUG
            var developmentSession = session.PerId == 0;
#else
            const bool developmentSession = false;
#endif
            command.CommandText = "SELECT COUNT(*) FROM UtentiAccesso WHERE PerId = $admin AND Ruolo = 'Amministratore' AND Attivo = 1;";
            if (!developmentSession && Convert.ToInt32(command.ExecuteScalar()) != 1)
                throw new InvalidOperationException("Accedi con un account admin attivo per correggere il PerID.");
            command.CommandText = "SELECT COUNT(*) FROM Personale WHERE PerId = $old;";
            if (Convert.ToInt32(command.ExecuteScalar()) != 1) throw new InvalidOperationException("Scheda personale non trovata.");
            command.CommandText = "SELECT COUNT(*) FROM Personale WHERE PerId = $new AND PerId <> $old UNION ALL SELECT COUNT(*) FROM UtentiAccesso WHERE PerId = $new AND PerId <> $old;";
            using (var reader = command.ExecuteReader())
                while (reader.Read())
                    if (reader.GetInt32(0) != 0) throw new InvalidOperationException("Il nuovo PerID è già assegnato a una scheda o a un account. Scegli un numero diverso.");
            // Legacy snapshots lack an internal/external discriminator. Stop on
            // ambiguous identities rather than silently moving somebody else's data.
            command.CommandText = """
                SELECT COUNT(*) FROM ElaborazioneMensileRighe r, Personale p
                WHERE p.PerId = $old AND r.PerId = $old AND r.TipoRiga = 'SMZ'
                  AND ((r.Cognome = p.Cognome AND r.Nome = p.Nome AND EXISTS (
                        SELECT 1 FROM ServizioOperatoriSubEsterni e WHERE e.PerId = $old
                        AND e.Nominativo = r.Cognome AND e.Reparto = r.Nome))
                    OR ((COALESCE(r.Cognome, '') <> p.Cognome OR COALESCE(r.Nome, '') <> p.Nome)
                        AND NOT EXISTS (SELECT 1 FROM ServizioOperatoriSubEsterni e WHERE e.PerId = $old
                                        AND e.Nominativo = r.Cognome AND e.Reparto = r.Nome)));
                """;
            if (Convert.ToInt32(command.ExecuteScalar()) != 0)
                throw new InvalidOperationException("Una chiusura mensile contiene un nominativo ambiguo per questo PerID. Verifica e rigenera la chiusura dalla pagina Contabilità prima di riprovare.");
        }
    }
}
