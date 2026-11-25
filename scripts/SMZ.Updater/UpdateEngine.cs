using System.Diagnostics;
using System.IO;
using System.IO.Compression;
using System.Text.Json;
using Microsoft.Data.Sqlite;

namespace SMZ.Updater;

public sealed record Installation(string ProgramDirectory, string DataDirectory, string SettingsSHA256);
public sealed record UpdateResult(string Package, string ProgramDirectory, string DataDirectory,
    string SafetyBackupPath, string PreviousProgramDirectory, string ReportPath);
public sealed record UpdateJournal(string Installation, string Status, string Package);

public sealed class UpdateEngine
{
    public const string MarkerName = ".smz-aggiornamento-in-corso";
    private readonly Action<string> _progress;
    private readonly Action<string>? _checkpoint;

    public UpdateEngine(Action<string>? progress = null, Action<string>? checkpoint = null)
    {
        _progress = progress ?? (_ => { });
        _checkpoint = checkpoint;
    }

    public static Installation Inspect(string directory)
    {
        directory = Normalize(directory);
        EnsureNoLinks(directory);
        if (!File.Exists(Path.Combine(directory, "SMZ.App.exe")))
            throw new InvalidOperationException("Programma SMZ installato non trovato. L'aggiornamento non crea una nuova installazione.");
        var settingsPath = Path.Combine(directory, "installazione.json");
        EnsureNoLinks(settingsPath);
        using var settings = JsonDocument.Parse(File.ReadAllText(settingsPath));
        if (settings.RootElement.GetProperty("PackageKind").GetString() != "Operational")
            throw new InvalidOperationException("È richiesta un'installazione SMZ per dati reali.");
        var data = settings.RootElement.GetProperty("DataDirectory").GetString();
        if (string.IsNullOrWhiteSpace(data) || !Path.IsPathFullyQualified(data))
            throw new InvalidOperationException("Percorso dei dati installati non valido.");
        data = Normalize(data);
        EnsureNoLinks(data);
        if (IsWithin(data, directory) || IsWithin(directory, data))
            throw new InvalidOperationException("Programma e dati devono essere in cartelle separate. Nessun file è stato modificato.");
        var db = Path.Combine(data, "smz-conta.db");
        EnsureNoLinks(db);
        if (!File.Exists(db)) throw new InvalidOperationException("Database configurato non disponibile. Nessun database vuoto verrà creato.");
        if (settings.RootElement.TryGetProperty("DatabasePath", out var configured)
            && configured.GetString() is { Length: > 0 } path && !Normalize(path).Equals(db, StringComparison.OrdinalIgnoreCase))
            throw new InvalidOperationException("I percorsi del database nella configurazione non corrispondono.");
        return new(directory, data, UpdatePayload.Hash(settingsPath));
    }

    public UpdateResult Apply(string directory, Stream payload)
    {
        directory = Normalize(directory);
        EnsureNoLinks(directory);
        var backupRoot = BackupRoot(directory);
        EnsureNoLinks(backupRoot);
        using var mutex = new Mutex(false, @"Local\SMZ-Update-" + Convert.ToHexString(
            System.Security.Cryptography.SHA256.HashData(System.Text.Encoding.UTF8.GetBytes(directory.ToUpperInvariant()))));
        var held = false;
        try
        {
            try { held = mutex.WaitOne(0); } catch (AbandonedMutexException) { held = true; }
            if (!held) throw new InvalidOperationException("Un altro aggiornamento di SMZ è già in corso.");
            EnsureClosed();
            RecoverInterrupted(directory);
            var installation = Inspect(directory);
            if (File.Exists(Path.Combine(directory, MarkerName)))
                throw new IOException("Esiste un aggiornamento in sospeso non riconosciuto. Conservare le copie e verificare l'installazione.");
            if (IsWithin(backupRoot, installation.DataDirectory) || IsWithin(installation.DataDirectory, backupRoot))
                throw new IOException("La cartella dei dati coincide con l'area di aggiornamento. Nessun dato è stato modificato.");
            if (IsWithin(AppContext.BaseDirectory, directory))
                throw new InvalidOperationException("Sposta Aggiorna-SMZ.exe sul Desktop o in Download e avvialo da lì.");
            var work = Path.Combine(backupRoot, DateTime.Now.ToString("yyyyMMdd-HHmmss") + "-" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(work);
            var extracted = Path.Combine(work, "Pacchetto-verificato");
            _progress("Controllo dei file dell'aggiornamento…");
            var manifest = UpdatePayload.Extract(payload, extracted);
            _checkpoint?.Invoke("payload-verified");
            var stage = Path.Combine(work, "Programma-nuovo");
            var previous = Path.Combine(work, "Programma-precedente");
            _progress("Preparazione del programma e conservazione delle impostazioni…");
            CopyTree(directory, stage);
            foreach (var file in manifest.Files)
                File.Copy(Path.Combine(extracted, file.Path), Path.Combine(stage, file.Path), overwrite: true);
            if (UpdatePayload.Hash(Path.Combine(stage, "installazione.json")) != installation.SettingsSHA256)
                throw new InvalidOperationException("Le impostazioni dell'installazione sono cambiate durante la preparazione.");
            foreach (var file in manifest.Files)
                if (!UpdatePayload.Hash(Path.Combine(stage, file.Path)).Equals(file.SHA256, StringComparison.OrdinalIgnoreCase))
                    throw new IOException("Copia del programma incompleta.");
            File.WriteAllText(Path.Combine(stage, MarkerName), Path.GetFileName(work));
            _progress("Copia di sicurezza del database, degli export e delle impostazioni…");
            var safety = BackupData(installation, work);
            _checkpoint?.Invoke("backup-verified");
            EnsureClosed();
            if (Inspect(directory) != installation)
                throw new InvalidOperationException("La configurazione è cambiata. Ripetere l'aggiornamento.");
            WriteJournal(work, new(directory, "Updating", manifest.Package));
            try
            {
                _progress("Sostituzione del programma…");
                Directory.Move(directory, previous);
                _checkpoint?.Invoke("old-program-moved");
                EnsureClosed();
                Directory.Move(stage, directory);
                _checkpoint?.Invoke("new-program-installed");
                if (Inspect(directory) != installation) throw new IOException("Verifica finale della configurazione non riuscita.");
                foreach (var file in manifest.Files)
                    if (!UpdatePayload.Hash(Path.Combine(directory, file.Path)).Equals(file.SHA256, StringComparison.OrdinalIgnoreCase))
                        throw new IOException("Verifica finale del programma non riuscita.");
                var result = new UpdateResult(manifest.Package, directory, installation.DataDirectory,
                    safety, previous, Path.Combine(work, "esito-aggiornamento.json"));
                WriteJson(result.ReportPath, result);
                WriteJournal(work, new(directory, "Completed", manifest.Package));
                RemoveMarker(directory, work);
                _progress("Aggiornamento completato. Database e impostazioni conservati.");
                return result;
            }
            catch (Exception updateError)
            {
                var currentState = JsonSerializer.Deserialize<UpdateJournal>(File.ReadAllText(Path.Combine(work, "stato.json")));
                if (currentState?.Status == "Completed")
                    throw new IOException($"Il programma è aggiornato, ma la chiusura dell'operazione richiede di riaprire l'aggiornamento. Copie: {work}", updateError);
                try
                {
                    RecoverOne(directory, work);
                }
                catch (Exception recoveryError)
                {
                    throw new IOException($"Aggiornamento interrotto. Conserva la cartella di sicurezza {work}. " +
                        "Non avviare SMZ; riapri questo aggiornamento per tentare il recupero.", new AggregateException(updateError, recoveryError));
                }
                throw new IOException($"Aggiornamento non completato: {updateError.Message}\n" +
                    $"Il programma precedente è stato ripristinato. Copie di sicurezza: {work}", updateError);
            }
        }
        finally { if (held) mutex.ReleaseMutex(); }
    }

    public void RecoverInterrupted(string directory)
    {
        directory = Normalize(directory);
        var root = BackupRoot(directory);
        EnsureNoLinks(root);
        if (!Directory.Exists(root)) return;
        foreach (var work in Directory.EnumerateDirectories(root).OrderBy(path => path, StringComparer.Ordinal))
        {
            EnsureNoLinks(work);
            var journalPath = Path.Combine(work, "stato.json");
            if (!File.Exists(journalPath)) continue;
            EnsureNoLinks(journalPath);
            var journal = JsonSerializer.Deserialize<UpdateJournal>(File.ReadAllText(journalPath))
                ?? throw new IOException("Registro di aggiornamento non leggibile.");
            if (!journal.Installation.Equals(directory, StringComparison.OrdinalIgnoreCase))
                throw new IOException("Il registro di aggiornamento indica una diversa installazione.");
            if (journal.Status == "Updating")
            {
                _progress("Recupero di un aggiornamento interrotto…");
                EnsureClosed();
                RecoverOne(directory, work);
            }
            else if (journal.Status == "Completed") RemoveMarker(directory, work);
            else if (journal.Status != "RolledBack") throw new IOException("Stato di aggiornamento non riconosciuto.");
        }
    }

    private static void RecoverOne(string directory, string work)
    {
        EnsureNoLinks(directory);
        var old = Path.Combine(work, "Programma-precedente");
        EnsureNoLinks(old);
        var journal = JsonSerializer.Deserialize<UpdateJournal>(File.ReadAllText(Path.Combine(work, "stato.json")))
            ?? throw new IOException("Registro di recupero mancante.");
        if (journal.Status == "Completed")
        {
            RemoveMarker(directory, work);
            return;
        }
        if (Directory.Exists(old))
        {
            if (Directory.Exists(directory))
            {
                var marker = Path.Combine(directory, MarkerName);
                EnsureNoLinks(marker);
                if (!File.Exists(marker) || File.ReadAllText(marker) != Path.GetFileName(work))
                    throw new IOException("La cartella attuale non corrisponde all'aggiornamento interrotto; non verrà sostituita.");
                var failed = Path.Combine(work, "Programma-interrotto");
                if (Directory.Exists(failed)) throw new IOException("Una precedente copia di recupero richiede verifica.");
                Directory.Move(directory, failed);
            }
            Directory.Move(old, directory);
        }
        if (!File.Exists(Path.Combine(directory, "SMZ.App.exe")))
            throw new IOException("Programma precedente non disponibile per il recupero.");
        WriteJournal(work, journal with { Status = "RolledBack" });
    }

    private static void RemoveMarker(string directory, string work)
    {
        var marker = Path.Combine(directory, MarkerName);
        EnsureNoLinks(marker);
        if (File.Exists(marker) && File.ReadAllText(marker) == Path.GetFileName(work)) File.Delete(marker);
    }

    private static string BackupData(Installation installation, string work)
    {
        var sourcePath = Path.Combine(installation.DataDirectory, "smz-conta.db");
        var databaseCopy = Path.Combine(work, "smz-conta.db");
        using (var source = OpenDatabase(sourcePath, SqliteOpenMode.ReadOnly))
        using (var target = OpenDatabase(databaseCopy, SqliteOpenMode.ReadWriteCreate)) source.BackupDatabase(target);
        ValidateDatabase(databaseCopy);
        var extras = Path.Combine(work, "Dati-e-impostazioni");
        CopyTree(installation.DataDirectory, extras, file =>
        {
            var relative = Path.GetRelativePath(installation.DataDirectory, file);
            return !relative.Equals("smz-conta.db", StringComparison.OrdinalIgnoreCase)
                && !relative.Equals("smz-conta.db-wal", StringComparison.OrdinalIgnoreCase)
                && !relative.Equals("smz-conta.db-shm", StringComparison.OrdinalIgnoreCase)
                && !relative.Split(Path.DirectorySeparatorChar)[0].Equals("Backups", StringComparison.OrdinalIgnoreCase);
        }, skipBackups: true);
        File.Copy(Path.Combine(installation.ProgramDirectory, "installazione.json"), Path.Combine(work, "installazione.json"));
        var export = Path.Combine(extras, "Export");
        var exports = Directory.Exists(export) ? Directory.GetFiles(export, "*", SearchOption.AllDirectories) : [];
        var dbHash = UpdatePayload.Hash(databaseCopy);
        var manifest = new
        {
            BackupFormatVersion = 2, CreatedAtLocal = DateTime.Now, Scope = "Local", Reason = "prima-aggiornamento",
            SourceDatabasePath = sourcePath, MachineName = Environment.MachineName, AppVersion = "SMZ-Updater-1",
            IncludesExport = exports.Length > 0, DatabaseSizeBytes = new FileInfo(databaseCopy).Length, DatabaseSha256 = dbHash,
        };
        var backup = Path.Combine(work, "prima-aggiornamento.smzbak");
        using (var archive = ZipFile.Open(backup, ZipArchiveMode.Create))
        {
            archive.CreateEntryFromFile(databaseCopy, "smz-conta.db", CompressionLevel.Optimal);
            foreach (var file in exports)
                archive.CreateEntryFromFile(file, "Export/" + Path.GetRelativePath(export, file).Replace('\\', '/'), CompressionLevel.Optimal);
            using var writer = new StreamWriter(archive.CreateEntry("manifest.json").Open());
            writer.Write(JsonSerializer.Serialize(manifest, UpdatePayload.JsonOptions));
        }
        // Verify the bytes actually stored in the archive, not only the source file.
        using (var archive = ZipFile.OpenRead(backup))
        {
            using var input = archive.GetEntry("smz-conta.db")!.Open();
            var hash = Convert.ToHexString(System.Security.Cryptography.SHA256.HashData(input));
            if (hash != dbHash) throw new IOException("Verifica della copia di sicurezza non riuscita.");
            foreach (var file in exports)
            {
                using var stream = archive.GetEntry("Export/" + Path.GetRelativePath(export, file).Replace('\\', '/'))!.Open();
                if (Convert.ToHexString(System.Security.Cryptography.SHA256.HashData(stream)) != UpdatePayload.Hash(file))
                    throw new IOException("Verifica dell'export nella copia di sicurezza non riuscita.");
            }
        }
        return backup;
    }

    public static void ValidateDatabase(string path)
    {
        using var connection = OpenDatabase(path, SqliteOpenMode.ReadOnly);
        using var command = connection.CreateCommand();
        command.CommandText = "PRAGMA query_only=ON; PRAGMA trusted_schema=OFF;";
        command.ExecuteNonQuery();
        command.CommandText = "PRAGMA integrity_check;";
        using (var reader = command.ExecuteReader())
            while (reader.Read())
                if (!reader.GetString(0).Equals("ok", StringComparison.OrdinalIgnoreCase))
                    throw new IOException("La copia del database non supera il controllo di integrità.");
        command.CommandText = "PRAGMA foreign_key_check;";
        using (var reader = command.ExecuteReader())
            if (reader.Read()) throw new IOException("Il database contiene relazioni non valide.");
        command.CommandText = "SELECT COUNT(*) FROM sqlite_schema WHERE type IN ('trigger','view') AND name NOT LIKE 'sqlite_%';";
        if (Convert.ToInt64(command.ExecuteScalar()) != 0) throw new IOException("Il database contiene oggetti non previsti.");
        var required = new Dictionary<string, string[]>
        {
            ["Personale"] = ["PerId", "Cognome", "Nome", "CodiceFiscale"],
            ["TipiAbilitazione"] = ["TipoAbilitazioneId", "Codice", "Descrizione"],
            ["ServiziGiornalieri"] = ["ServizioGiornalieroId", "DataServizio"],
            ["ServizioPartecipanti"] = ["ServizioPartecipanteId", "ServizioGiornalieroId", "PerId"],
        };
        foreach (var (table, columns) in required)
        {
            command.CommandText = $"PRAGMA table_info(\"{table}\");";
            using var reader = command.ExecuteReader();
            var found = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            while (reader.Read()) found.Add(reader.GetString(1));
            if (columns.Any(column => !found.Contains(column))) throw new IOException("Database non riconosciuto come archivio SMZ.");
        }
    }

    private static SqliteConnection OpenDatabase(string path, SqliteOpenMode mode)
    {
        var connection = new SqliteConnection(new SqliteConnectionStringBuilder
        { DataSource = path, Mode = mode, Pooling = false, DefaultTimeout = 10 }.ToString());
        try { connection.Open(); return connection; } catch { connection.Dispose(); throw; }
    }

    public static void EnsureClosed()
    {
        foreach (var process in Process.GetProcessesByName("SMZ.App"))
        {
            using (process)
                if (!process.HasExited) throw new InvalidOperationException("Chiudi SMZ dopo aver salvato il lavoro, poi premi Riprova. Nessun processo verrà chiuso forzatamente.");
        }
    }

    private static void CopyTree(string source, string destination, Func<string, bool>? include = null, bool skipBackups = false)
    {
        EnsureNoLinks(source);
        Directory.CreateDirectory(destination);
        foreach (var file in Directory.EnumerateFiles(source))
        {
            EnsureNoLinks(file);
            if (include is not null && !include(file)) continue;
            var target = Path.Combine(destination, Path.GetFileName(file));
            File.Copy(file, target, overwrite: false);
            if (UpdatePayload.Hash(file) != UpdatePayload.Hash(target)) throw new IOException("Copia di sicurezza incompleta.");
        }
        foreach (var child in Directory.EnumerateDirectories(source))
        {
            if (skipBackups && Path.GetFileName(child).Equals("Backups", StringComparison.OrdinalIgnoreCase)) continue;
            CopyTree(child, Path.Combine(destination, Path.GetFileName(child)), include);
        }
    }

    public static string BackupRoot(string directory) => Path.Combine(
        Path.GetDirectoryName(Normalize(directory)) ?? throw new IOException("Cartella del programma non valida."),
        Path.GetFileName(Normalize(directory)) + "-Aggiornamenti");

    public static string Normalize(string path) => Path.TrimEndingDirectorySeparator(Path.GetFullPath(path));
    private static bool IsWithin(string path, string root) => Normalize(path).Equals(Normalize(root), StringComparison.OrdinalIgnoreCase)
        || Normalize(path).StartsWith(Normalize(root) + Path.DirectorySeparatorChar, StringComparison.OrdinalIgnoreCase);

    private static void EnsureNoLinks(string path)
    {
        var current = Normalize(path);
        while (!string.IsNullOrEmpty(current))
        {
            if ((Directory.Exists(current) || File.Exists(current)) && (File.GetAttributes(current) & FileAttributes.ReparsePoint) != 0)
                throw new IOException("È presente un collegamento di cartella o file non supportato. Nessun dato verrà sostituito.");
            current = Path.GetDirectoryName(current);
        }
    }

    private static void WriteJournal(string work, UpdateJournal state) => WriteJson(Path.Combine(work, "stato.json"), state);
    private static void WriteJson<T>(string path, T value)
    {
        var temporary = path + ".nuovo";
        using (var stream = new FileStream(temporary, FileMode.Create, FileAccess.Write, FileShare.None))
        {
            JsonSerializer.Serialize(stream, value, UpdatePayload.JsonOptions);
            stream.Flush(flushToDisk: true);
        }
        File.Move(temporary, path, overwrite: true);
    }
}
