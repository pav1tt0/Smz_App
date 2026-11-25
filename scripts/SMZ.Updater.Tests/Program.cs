using System.Diagnostics;
using System.IO.Compression;
using System.Text;
using System.Text.Json;
using Microsoft.Data.Sqlite;
using SMZ.Updater;

if (args is ["--hold", var ready])
{
    File.WriteAllText(ready, "ready");
    Thread.Sleep(60000);
    return 0;
}
if (args is ["--apply-fixture", var install, var payloadPath, var report])
{
    using var payload = File.OpenRead(payloadPath);
    var result = new UpdateEngine(Console.WriteLine).Apply(install, payload);
    File.WriteAllText(report, JsonSerializer.Serialize(result, UpdatePayload.JsonOptions));
    return 0;
}
var root = Path.GetFullPath(args.FirstOrDefault() ?? Path.Combine(".codex-build", "collaudo-updater-" + Guid.NewGuid().ToString("N")));
if (Directory.Exists(root) && Directory.EnumerateFileSystemEntries(root).Any()) throw new Exception("Usare una cartella di test vuota.");
Directory.CreateDirectory(root);
var checks = new List<string>();
var failures = new List<string>();
void Check(string name, Action test)
{
    try { test(); checks.Add(name); Console.WriteLine("OK " + name); }
    catch (Exception ex) { failures.Add(name + ": " + ex); Console.WriteLine("ERRORE " + name + ": " + ex.Message); }
}
void Assert(bool condition, string message = "Condizione non verificata") { if (!condition) throw new Exception(message); }
void Reject(Action action)
{
    try { action(); } catch { return; }
    throw new Exception("L'operazione doveva essere rifiutata.");
}
SqliteConnection Open(string path)
{
    var connection = new SqliteConnection(new SqliteConnectionStringBuilder { DataSource = path, Pooling = false }.ToString());
    connection.Open(); return connection;
}
string DatabaseValue(string path)
{
    using var connection = Open(path);
    using var command = connection.CreateCommand();
    command.CommandText = "SELECT Nome || '|' || PasswordHash FROM Personale JOIN UtentiAccesso USING(PerId) WHERE PerId=87654;";
    return command.ExecuteScalar()!.ToString()!;
}
(string Install, string Data) Fixture(string name)
{
    var directory = Path.Combine(root, name);
    var install = Path.Combine(directory, "Programmi con spazi", "SMZ");
    var data = Path.Combine(directory, "Dati personalizzati", "Archivio reale simulato");
    Directory.CreateDirectory(install); Directory.CreateDirectory(data);
    foreach (var file in UpdatePayload.AllowedFiles) File.WriteAllText(Path.Combine(install, file), "PRECEDENTE:" + file);
    File.WriteAllText(Path.Combine(install, "personalizzazione.txt"), "Da conservare");
    File.WriteAllText(Path.Combine(install, "installazione.json"), JsonSerializer.Serialize(new
    {
        PackageKind = "Operational", DataDirectory = data, DatabasePath = Path.Combine(data, "smz-conta.db"),
        Package = "Pacchetto precedente", ImpostazioneFutura = "Da conservare byte per byte",
    }));
    Directory.CreateDirectory(Path.Combine(data, "Export"));
    Directory.CreateDirectory(Path.Combine(data, "Backups", "Local"));
    File.WriteAllText(Path.Combine(data, "Export", "documento.txt"), "Export fittizio");
    File.WriteAllText(Path.Combine(data, "Backups", "Local", "precedente.smzbak"), "Non cancellare backup precedenti");
    File.WriteAllText(Path.Combine(data, "backup-settings.json"), "{\"ExternalBackupDirectory\":\"Z:\\\\Backup\"}");
    File.WriteAllText(Path.Combine(data, "display-settings.json"), "{\"ZoomPercent\":120}");
    using var connection = Open(Path.Combine(data, "smz-conta.db"));
    using var command = connection.CreateCommand();
    command.CommandText = """
        CREATE TABLE Personale (PerId INTEGER PRIMARY KEY, Cognome TEXT, Nome TEXT, CodiceFiscale TEXT);
        CREATE TABLE TipiAbilitazione (TipoAbilitazioneId INTEGER PRIMARY KEY, Codice TEXT, Descrizione TEXT);
        CREATE TABLE ServiziGiornalieri (ServizioGiornalieroId INTEGER PRIMARY KEY, DataServizio TEXT);
        CREATE TABLE ServizioPartecipanti (ServizioPartecipanteId INTEGER PRIMARY KEY, ServizioGiornalieroId INTEGER, PerId INTEGER);
        CREATE TABLE UtentiAccesso (PerId INTEGER PRIMARY KEY, PasswordHash TEXT, Ruolo TEXT);
        INSERT INTO Personale VALUES (87654, 'COLLAUDO', 'Fittizio', 'SOLO-TEST');
        INSERT INTO UtentiAccesso VALUES (87654, 'HASH-FITTIZIO-DA-CONSERVARE', 'Amministratore');
        INSERT INTO TipiAbilitazione VALUES (1, 'CUSTOM', 'Abilitazione personalizzata');
        INSERT INTO ServiziGiornalieri VALUES (1, '2026-11-18');
        INSERT INTO ServizioPartecipanti VALUES (1, 1, 87654);
        """;
    command.ExecuteNonQuery();
    return (install, data);
}
MemoryStream Payload(Action<Dictionary<string, byte[]>>? change = null, Action<JsonObjectProxy>? changeManifest = null)
{
    var files = UpdatePayload.AllowedFiles.ToDictionary(name => name, name => Encoding.UTF8.GetBytes("NUOVO:" + name));
    var fileList = files.Select(pair => new PayloadFile(pair.Key, Convert.ToHexString(System.Security.Cryptography.SHA256.HashData(pair.Value)))).ToList();
    var manifest = new JsonObjectProxy { Value = new PayloadManifest("Collaudo-2026-11-18", "ProgramUpdate", "Release", "win-x64", false, true, fileList) };
    changeManifest?.Invoke(manifest);
    // Include a UTF-8 BOM, as Windows PowerShell does, to exercise the real packaging format.
    files.Add("manifest.json", Encoding.UTF8.GetPreamble().Concat(Encoding.UTF8.GetBytes(JsonSerializer.Serialize(manifest.Value))).ToArray());
    change?.Invoke(files);
    var stream = new MemoryStream();
    using (var zip = new ZipArchive(stream, ZipArchiveMode.Create, leaveOpen: true))
        foreach (var file in files)
        {
            using var output = zip.CreateEntry(file.Key).Open();
            output.Write(file.Value);
        }
    stream.Position = 0; return stream;
}
UpdateResult Apply((string Install, string Data) f, Action<string>? checkpoint = null)
{
    using var payload = Payload();
    return new UpdateEngine(checkpoint: checkpoint).Apply(f.Install, payload);
}

Check("Aggiornamento completo senza modificare DB, account, impostazioni o file personalizzati", () =>
{
    var f = Fixture("Completo");
    var db = Path.Combine(f.Data, "smz-conta.db");
    var before = UpdatePayload.Hash(db);
    var settings = UpdatePayload.Hash(Path.Combine(f.Install, "installazione.json"));
    var result = Apply(f);
    Assert(File.ReadAllText(Path.Combine(f.Install, "SMZ.App.exe")) == "NUOVO:SMZ.App.exe");
    Assert(UpdatePayload.Hash(db) == before);
    Assert(DatabaseValue(db) == "Fittizio|HASH-FITTIZIO-DA-CONSERVARE");
    Assert(UpdatePayload.Hash(Path.Combine(f.Install, "installazione.json")) == settings);
    Assert(File.ReadAllText(Path.Combine(f.Install, "personalizzazione.txt")) == "Da conservare");
    Assert(File.Exists(Path.Combine(f.Data, "Backups", "Local", "precedente.smzbak")));
    Assert(File.ReadAllText(Path.Combine(result.PreviousProgramDirectory, "SMZ.App.exe")) == "PRECEDENTE:SMZ.App.exe");
    Assert(!File.Exists(Path.Combine(f.Install, UpdateEngine.MarkerName)));
    var backupRoot = Path.GetDirectoryName(result.SafetyBackupPath)!;
    Assert(File.Exists(Path.Combine(backupRoot, "Dati-e-impostazioni", "display-settings.json")));
    Assert(File.Exists(Path.Combine(backupRoot, "Dati-e-impostazioni", "backup-settings.json")));
    Assert(File.Exists(Path.Combine(backupRoot, "installazione.json")));
    var extracted = Path.Combine(backupRoot, "Ripristino-verificato");
    Directory.CreateDirectory(extracted);
    using (var archive = ZipFile.OpenRead(result.SafetyBackupPath)) archive.ExtractToDirectory(extracted);
    UpdateEngine.ValidateDatabase(Path.Combine(extracted, "smz-conta.db"));
    Assert(DatabaseValue(Path.Combine(extracted, "smz-conta.db")) == DatabaseValue(db));
    Assert(File.ReadAllText(Path.Combine(extracted, "Export", "documento.txt")) == "Export fittizio");
    Assert(File.Exists(result.ReportPath));
});
Check("Secondo aggiornamento conserva entrambe le copie di sicurezza", () =>
{
    var f = Fixture("Ripetuto");
    var first = Apply(f); var second = Apply(f);
    Assert(first.SafetyBackupPath != second.SafetyBackupPath);
    Assert(File.Exists(first.SafetyBackupPath) && File.Exists(second.SafetyBackupPath));
});
Check("Backup include dati SQLite presenti soltanto nel WAL", () =>
{
    var f = Fixture("WAL");
    using var writer = Open(Path.Combine(f.Data, "smz-conta.db"));
    using var command = writer.CreateCommand();
    command.CommandText = "PRAGMA journal_mode=WAL; PRAGMA wal_autocheckpoint=0; UPDATE Personale SET Nome='Ultimo dato nel WAL' WHERE PerId=87654;";
    command.ExecuteNonQuery();
    Assert(File.Exists(Path.Combine(f.Data, "smz-conta.db-wal")));
    var result = Apply(f);
    using var zip = ZipFile.OpenRead(result.SafetyBackupPath);
    var copy = Path.Combine(Path.GetDirectoryName(result.SafetyBackupPath)!, "WAL-verificato.db");
    zip.GetEntry("smz-conta.db")!.ExtractToFile(copy);
    Assert(DatabaseValue(copy).StartsWith("Ultimo dato nel WAL|"));
    Assert(DatabaseValue(Path.Combine(f.Data, "smz-conta.db")).StartsWith("Ultimo dato nel WAL|"));
});
foreach (var point in new[] { "payload-verified", "backup-verified", "old-program-moved", "new-program-installed" })
    Check("Errore simulato: " + point, () =>
    {
        var f = Fixture("Errore-" + point);
        var dbHash = UpdatePayload.Hash(Path.Combine(f.Data, "smz-conta.db"));
        Reject(() => Apply(f, phase => { if (phase == point) throw new IOException("Errore simulato"); }));
        Assert(File.ReadAllText(Path.Combine(f.Install, "SMZ.App.exe")) == "PRECEDENTE:SMZ.App.exe");
        Assert(UpdatePayload.Hash(Path.Combine(f.Data, "smz-conta.db")) == dbHash);
        Assert(!File.Exists(Path.Combine(f.Install, UpdateEngine.MarkerName)));
    });
foreach (var crash in new[] { "prima-spostamento", "dopo-spostamento", "dopo-installazione", "completato-con-marcatore" })
    Check("Recupero interruzione: " + crash, () =>
    {
        var f = Fixture("Arresto-" + crash);
        var work = Path.Combine(UpdateEngine.BackupRoot(f.Install), "20261118-simulazione");
        Directory.CreateDirectory(work);
        var status = crash == "completato-con-marcatore" ? "Completed" : "Updating";
        File.WriteAllText(Path.Combine(work, "stato.json"), JsonSerializer.Serialize(new UpdateJournal(f.Install, status, "Test")));
        if (crash != "prima-spostamento") Directory.Move(f.Install, Path.Combine(work, "Programma-precedente"));
        if (crash is "dopo-installazione" or "completato-con-marcatore")
        {
            Directory.CreateDirectory(f.Install);
            File.WriteAllText(Path.Combine(f.Install, "SMZ.App.exe"), "NUOVO");
            File.WriteAllText(Path.Combine(f.Install, UpdateEngine.MarkerName), Path.GetFileName(work));
        }
        new UpdateEngine().RecoverInterrupted(f.Install);
        Assert(File.Exists(Path.Combine(f.Install, "SMZ.App.exe")));
        Assert(File.ReadAllText(Path.Combine(f.Install, "SMZ.App.exe")) == (status == "Completed" ? "NUOVO" : "PRECEDENTE:SMZ.App.exe"));
        Assert(!File.Exists(Path.Combine(f.Install, UpdateEngine.MarkerName)));
    });
Check("Recupero rifiuta una cartella diversa da quella installata dall'aggiornamento", () =>
{
    var f = Fixture("Conflitto-recupero");
    var work = Path.Combine(UpdateEngine.BackupRoot(f.Install), "sospeso");
    Directory.CreateDirectory(work);
    File.WriteAllText(Path.Combine(work, "stato.json"), JsonSerializer.Serialize(new UpdateJournal(f.Install, "Updating", "Test")));
    Directory.CreateDirectory(Path.Combine(work, "Programma-precedente"));
    File.WriteAllText(Path.Combine(work, "Programma-precedente", "SMZ.App.exe"), "VECCHIO");
    Reject(() => new UpdateEngine().RecoverInterrupted(f.Install));
    Assert(File.ReadAllText(Path.Combine(f.Install, "SMZ.App.exe")) == "PRECEDENTE:SMZ.App.exe");
});
Check("Database mancante non viene creato", () =>
{
    var f = Fixture("DB-mancante");
    File.Move(Path.Combine(f.Data, "smz-conta.db"), Path.Combine(f.Data, "conservato.db"));
    Reject(() => Apply(f));
    Assert(!File.Exists(Path.Combine(f.Data, "smz-conta.db")));
});
Check("Database corrotto rifiutato prima di sostituire il programma", () =>
{
    var f = Fixture("DB-corrotto");
    File.WriteAllText(Path.Combine(f.Data, "smz-conta.db"), "NON SQLITE");
    Reject(() => Apply(f));
    Assert(File.ReadAllText(Path.Combine(f.Install, "SMZ.App.exe")) == "PRECEDENTE:SMZ.App.exe");
});
Check("Installazione di test rifiutata", () =>
{
    var f = Fixture("Profilo-test");
    var path = Path.Combine(f.Install, "installazione.json");
    File.WriteAllText(path, File.ReadAllText(path).Replace("Operational", "Test"));
    Reject(() => Apply(f));
});
Check("Configurazione con database discordante rifiutata", () =>
{
    var f = Fixture("Percorsi-discordanti");
    File.WriteAllText(Path.Combine(f.Install, "installazione.json"), JsonSerializer.Serialize(new
        { PackageKind = "Operational", DataDirectory = f.Data, DatabasePath = Path.Combine(f.Data, "altro.db") }));
    Reject(() => Apply(f));
});
Check("Dati dentro il programma rifiutati senza sostituirli", () =>
{
    var f = Fixture("Dati-nel-programma");
    File.WriteAllText(Path.Combine(f.Install, "installazione.json"), JsonSerializer.Serialize(new { PackageKind = "Operational", DataDirectory = f.Install }));
    Reject(() => Apply(f));
});
Check("Dati coincidenti con l'area backup rifiutati senza ricorsione", () =>
{
    var f = Fixture("Dati-nel-backup");
    var newData = UpdateEngine.BackupRoot(f.Install);
    Directory.Move(f.Data, newData);
    File.WriteAllText(Path.Combine(f.Install, "installazione.json"), JsonSerializer.Serialize(new { PackageKind = "Operational", DataDirectory = newData }));
    Reject(() => Apply(f));
});
Check("Configurazione modificata durante la preparazione rilevata", () =>
{
    var f = Fixture("Configurazione-concorrente");
    Reject(() => Apply(f, phase =>
    {
        if (phase == "backup-verified") File.AppendAllText(Path.Combine(f.Install, "installazione.json"), " ");
    }));
    Assert(File.ReadAllText(Path.Combine(f.Install, "SMZ.App.exe")) == "PRECEDENTE:SMZ.App.exe");
});
foreach (var kind in new[] { "file-alterato", "percorso-esterno", "database-incluso", "file-mancante", "versione-non-operativa" })
    Check("Pacchetto rifiutato: " + kind, () =>
    {
        var f = Fixture("Payload-" + kind);
        using var payload = Payload(files =>
        {
            if (kind == "file-alterato") files["SMZ.App.exe"] = Encoding.UTF8.GetBytes("ALTERATO");
            if (kind == "percorso-esterno") { files.Remove("MANUALE_UTENTE_SMZ.md"); files.Add("../fuori.txt", [1]); }
            if (kind == "database-incluso") { files.Remove("MANUALE_UTENTE_SMZ.md"); files.Add("smz-conta.db", [1]); }
            if (kind == "file-mancante") files.Remove("SMZ.App.exe");
        }, manifest => { if (kind == "versione-non-operativa") manifest.Value = manifest.Value with { DatabaseIncluded = true }; });
        Reject(() => new UpdateEngine().Apply(f.Install, payload));
        Assert(File.ReadAllText(Path.Combine(f.Install, "SMZ.App.exe")) == "PRECEDENTE:SMZ.App.exe");
    });
Check("Blocco se SMZ è aperto senza chiuderlo forzatamente", () =>
{
    var apphost = Path.Combine(AppContext.BaseDirectory, "SMZ.Updater.Tests.exe");
    var helper = Path.Combine(AppContext.BaseDirectory, "SMZ.App.exe");
    File.Copy(apphost, helper, true);
    var readyPath = Path.Combine(root, "processo-pronto.txt");
    var info = new ProcessStartInfo(helper) { UseShellExecute = false, CreateNoWindow = true, WindowStyle = ProcessWindowStyle.Hidden };
    info.ArgumentList.Add("--hold"); info.ArgumentList.Add(readyPath);
    using var process = Process.Start(info)!;
    try
    {
        for (var retry = 0; retry < 100 && !File.Exists(readyPath); retry++) Thread.Sleep(50);
        Assert(File.Exists(readyPath), "Processo fittizio non avviato");
        Reject(UpdateEngine.EnsureClosed);
        Assert(!process.HasExited, "Il processo non doveva essere chiuso dall'updater");
    }
    finally { if (!process.HasExited) { process.Kill(); process.WaitForExit(); } }
});
File.WriteAllText(Path.Combine(root, "esito-collaudo.json"), JsonSerializer.Serialize(new { Checks = checks, Failures = failures }, UpdatePayload.JsonOptions));
Console.WriteLine($"Risultati: {checks.Count} superati, {failures.Count} errori. {root}");
return failures.Count == 0 ? 0 : 1;

sealed class JsonObjectProxy { public required PayloadManifest Value { get; set; } }
