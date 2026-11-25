using Microsoft.Data.Sqlite;

namespace SMZ.Conta.App.Data;

public static partial class DatabaseInitializer
{
    private static void MigraRuoliAccesso(SqliteConnection connection, SqliteTransaction transaction)
    {
        using var command = connection.CreateCommand();
        command.Transaction = transaction;
        command.CommandText = "SELECT sql FROM sqlite_schema WHERE type = 'table' AND name = 'UtentiAccesso';";
        var schema = command.ExecuteScalar() as string ?? throw new InvalidOperationException("Tabella utenti non disponibile.");
        if (schema.Contains("'Avanzato'", StringComparison.Ordinal)) return;

        // Rebuild only the role constraint, preserving account IDs, passwords and access metadata.
        command.CommandText = """
            CREATE TABLE UtentiAccesso_NuoviRuoli (
                PerId INTEGER PRIMARY KEY,
                PasswordHash TEXT NOT NULL,
                PasswordSalt TEXT NOT NULL,
                Iterazioni INTEGER NOT NULL,
                Ruolo TEXT NOT NULL CHECK (Ruolo IN ('Base', 'Avanzato', 'Amministratore')),
                Attivo INTEGER NOT NULL DEFAULT 1,
                CambioPasswordRichiesto INTEGER NOT NULL DEFAULT 1,
                UltimoAccesso TEXT NULL,
                CreatoIl TEXT NOT NULL,
                AggiornatoIl TEXT NOT NULL
            );
            INSERT INTO UtentiAccesso_NuoviRuoli
                (PerId, PasswordHash, PasswordSalt, Iterazioni, Ruolo, Attivo,
                 CambioPasswordRichiesto, UltimoAccesso, CreatoIl, AggiornatoIl)
            SELECT PerId, PasswordHash, PasswordSalt, Iterazioni, Ruolo, Attivo,
                   CambioPasswordRichiesto, UltimoAccesso, CreatoIl, AggiornatoIl
            FROM UtentiAccesso;
            DROP TABLE UtentiAccesso;
            ALTER TABLE UtentiAccesso_NuoviRuoli RENAME TO UtentiAccesso;
            CREATE INDEX IX_UtentiAccesso_Ruolo_Attivo ON UtentiAccesso (Ruolo, Attivo);
            """;
        command.ExecuteNonQuery();
    }
}
