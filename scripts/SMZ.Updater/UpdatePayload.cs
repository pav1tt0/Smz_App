using System.IO;
using System.IO.Compression;
using System.Security.Cryptography;
using System.Text.Json;

namespace SMZ.Updater;

public sealed record PayloadFile(string Path, string SHA256);
public sealed record PayloadManifest(string Package, string PackageKind, string Configuration,
    string Runtime, bool DatabaseIncluded, bool RequiresSelectedDatabase, List<PayloadFile> Files);

public static class UpdatePayload
{
    public static readonly string[] AllowedFiles =
        ["SMZ.App.exe", "Avvia-SMZ.ps1", "AVVIA-SMZ.cmd", "LEGGIMI-PRIMA.txt", "MANUALE_UTENTE_SMZ.md"];
    public static readonly JsonSerializerOptions JsonOptions = new() { WriteIndented = true };

    public static PayloadManifest Extract(Stream source, string destination)
    {
        if (Directory.Exists(destination) && Directory.EnumerateFileSystemEntries(destination).Any())
            throw new InvalidOperationException("La cartella di preparazione non è vuota.");
        using var archive = new ZipArchive(source, ZipArchiveMode.Read, leaveOpen: true);
        if (archive.Entries.Count != AllowedFiles.Length + 1)
            throw new InvalidOperationException("Il contenuto dell'aggiornamento non è quello previsto.");
        var names = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        foreach (var entry in archive.Entries)
        {
            if ((!AllowedFiles.Contains(entry.FullName, StringComparer.OrdinalIgnoreCase) && entry.FullName != "manifest.json")
                || !names.Add(entry.FullName) || entry.Length <= 0 || entry.Length > 512L * 1024 * 1024)
                throw new InvalidOperationException("Il pacchetto contiene un elemento non valido.");
        }
        var manifestEntry = archive.GetEntry("manifest.json")
            ?? throw new InvalidOperationException("Manifest dell'aggiornamento mancante.");
        if (manifestEntry.Length > 65536) throw new InvalidOperationException("Manifest troppo grande.");
        PayloadManifest manifest;
        using (var stream = manifestEntry.Open())
        using (var reader = new StreamReader(stream))
            manifest = JsonSerializer.Deserialize<PayloadManifest>(reader.ReadToEnd())
                ?? throw new InvalidOperationException("Manifest non leggibile.");
        if (manifest.PackageKind != "ProgramUpdate" || manifest.Configuration != "Release" || manifest.Runtime != "win-x64"
            || manifest.DatabaseIncluded || !manifest.RequiresSelectedDatabase || string.IsNullOrWhiteSpace(manifest.Package)
            || manifest.Files is null || manifest.Files.Count != AllowedFiles.Length)
            throw new InvalidOperationException("L'aggiornamento non è una versione operativa senza database.");
        var declared = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        Directory.CreateDirectory(destination);
        foreach (var file in manifest.Files)
        {
            if (!AllowedFiles.Contains(file.Path, StringComparer.Ordinal) || !declared.Add(file.Path)
                || file.SHA256 is null || file.SHA256.Length != 64 || !file.SHA256.All(Uri.IsHexDigit))
                throw new InvalidOperationException("Elenco dei file dell'aggiornamento non valido.");
            var entry = archive.GetEntry(file.Path) ?? throw new InvalidOperationException("File dell'aggiornamento mancante.");
            var path = System.IO.Path.Combine(destination, file.Path);
            using (var input = entry.Open())
            using (var output = new FileStream(path, FileMode.CreateNew, FileAccess.Write, FileShare.None))
            {
                var buffer = new byte[81920];
                long written = 0;
                int read;
                while ((read = input.Read(buffer)) != 0)
                {
                    written += read;
                    if (written > entry.Length) throw new InvalidOperationException("File espanso oltre la dimensione dichiarata.");
                    output.Write(buffer, 0, read);
                }
                if (written != entry.Length) throw new InvalidOperationException("File dell'aggiornamento incompleto.");
                output.Flush(flushToDisk: true);
            }
            if (!Hash(path).Equals(file.SHA256, StringComparison.OrdinalIgnoreCase))
                throw new InvalidOperationException($"File danneggiato: {file.Path}. L'installazione non è stata modificata.");
        }
        return manifest;
    }

    public static string Hash(string path)
    {
        using var input = File.OpenRead(path);
        return Convert.ToHexString(SHA256.HashData(input));
    }
}
