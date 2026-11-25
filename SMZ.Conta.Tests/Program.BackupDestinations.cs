using System.IO;
using System.IO.Compression;
using System.Reflection;
using System.Text.Json;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Threading;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using SMZ.Conta.App.Data;
using SMZ.Conta.App.Views;

namespace SMZ.Conta.Tests;

internal static partial class Program
{
    private static void TestDestinazioniBackup() => ConDatabaseServiziIsolato(repository =>
    {
        repository.SavePersonale(CreaPersonale(997, "Backup", "Percorso", "BACKUP997", ""), true);
        var service = new BackupService();
        var originalExternal = Path.Combine(DatabasePaths.AppDataDirectory, "esterno-precedente");
        File.WriteAllText(DatabasePaths.BackupSettingsPath, JsonSerializer.Serialize(new { ExternalBackupDirectory = originalExternal }));
        AssertEqual(DatabasePaths.LocalBackupDirectory, service.LocalBackupDirectory, "Impostazioni legacy mantengono la cartella locale originale");
        var originalBackup = service.CreateLocalBackup("prima-cambio-percorso");
        var custom = Path.Combine(DatabasePaths.AppDataDirectory, "cartella-locale-scelta");
        var configured = service.ConfigureLocalBackupDirectory(custom);
        AssertEqual(custom, Path.GetDirectoryName(configured.BackupPath), "Primo backup nella cartella scelta");
        AssertTrue(File.Exists(originalBackup.BackupPath), "Backup precedenti conservati");
        AssertEqual(originalExternal, new BackupService().LoadSettings().ExternalBackupDirectory, "Cambio locale conserva la destinazione esterna");
        var reopened = new BackupService();
        AssertEqual(custom, reopened.LocalBackupDirectory, "Destinazione locale persistente dopo riapertura");
        AssertEqual(configured.BackupPath, reopened.GetLatestLocalBackup()!.BackupPath, "Stato ultimo backup legge la cartella scelta");
        AssertTrue(!reopened.NeedsAutomaticLocalBackup(), "Backup iniziale soddisfa il controllo giornaliero");
        File.SetLastWriteTime(configured.BackupPath, DateTime.Today.AddDays(-1));
        AssertTrue(reopened.NeedsAutomaticLocalBackup(), "Controllo automatico usa la nuova cartella");
        var automatic = reopened.CreateLocalBackup("startup-auto");
        AssertEqual(custom, Path.GetDirectoryName(automatic.BackupPath), "Backup automatici nella destinazione persistita");

        var external = Path.Combine(DatabasePaths.AppDataDirectory, "dispositivo-esterno-scelto");
        var externalBackup = reopened.ConfigureExternalBackupDirectory(external);
        AssertEqual(external, new BackupService().LoadSettings().ExternalBackupDirectory, "Destinazione esterna persistita");
        AssertEqual(custom, new BackupService().LocalBackupDirectory, "Cambio esterno conserva la cartella locale");
        foreach (var (backup, scope) in new[] { (automatic.BackupPath, "Local"), (externalBackup.BackupPath, "External") })
        {
            using var archive = ZipFile.OpenRead(backup);
            using var manifest = archive.GetEntry("manifest.json")!.Open();
            using var json = JsonDocument.Parse(manifest);
            AssertEqual(scope, json.RootElement.GetProperty("Scope").GetString(), "Tipo di backup conservato");
            AssertTrue(archive.GetEntry("smz-conta.db") is not null, "Database presente nel backup della nuova destinazione");
        }
        var settings = File.ReadAllText(DatabasePaths.BackupSettingsPath);
        var blocked = Path.Combine(DatabasePaths.AppDataDirectory, "file-al-posto-di-cartella");
        File.WriteAllText(blocked, "ostacolo per la verifica");
        AssertThrows(() => reopened.ConfigureLocalBackupDirectory(blocked), "Destinazione non scrivibile accettata");
        AssertEqual(settings, File.ReadAllText(DatabasePaths.BackupSettingsPath), "Configurazione precedente conservata se il primo backup fallisce");
        AssertThrows(() => reopened.ConfigureExternalBackupDirectory(custom), "Locale ed esterno configurati nella stessa cartella");
        AssertThrows(() => reopened.ConfigureLocalBackupDirectory(Path.Combine(DatabasePaths.ExportDirectory, "backup")), "Backup ricorsivo dentro Export consentito");
        AssertEqual(settings, File.ReadAllText(DatabasePaths.BackupSettingsPath), "Scelte non valide non modificano le destinazioni");
        var attributes = File.GetAttributes(DatabasePaths.BackupSettingsPath);
        try
        {
            File.SetAttributes(DatabasePaths.BackupSettingsPath, attributes | FileAttributes.ReadOnly);
            AssertThrows(() => reopened.ConfigureLocalBackupDirectory(Path.Combine(DatabasePaths.AppDataDirectory, "cartella-nuova-non-confermata")),
                "Salvataggio impostazioni non consentito ignorato");
            AssertEqual(settings, File.ReadAllText(DatabasePaths.BackupSettingsPath), "Errore di scrittura conserva integralmente le impostazioni precedenti");
        }
        finally { File.SetAttributes(DatabasePaths.BackupSettingsPath, attributes); }

        repository.SavePersonale(CreaPersonale(998, "Dopo", "Backup", "BACKUP998", ""), true);
        var restored = reopened.RestoreBackup(configured.BackupPath);
        AssertEqual(custom, Path.GetDirectoryName(restored.SafetyBackupPath), "Backup di sicurezza del ripristino nella cartella locale scelta");
        AssertTrue(repository.GetPersonaleById(997) is not null && repository.GetPersonaleById(998) is null, "Ripristino dai backup della nuova destinazione");
        AssertTrue(File.Exists(originalBackup.BackupPath), "Il ripristino non elimina i backup della cartella precedente");
    });

    private static void TestSceltaDispositivoBackup() => ConDatabaseServiziIsolato(_ =>
    {
        var service = new BackupService();
        var before = File.Exists(DatabasePaths.BackupSettingsPath) ? File.ReadAllText(DatabasePaths.BackupSettingsPath) : "";
        var window = new BackupDestinationWindow(true, "")
        { ShowInTaskbar = false, Left = -12000, Top = -12000, WindowStartupLocation = WindowStartupLocation.Manual };
        var devices = (ComboBox)window.FindName("DeviceInput");
        var folder = (TextBox)window.FindName("FolderInput");
        AssertTrue(devices.Items.Count > 0, "Dischi disponibili mostrati nel selettore");
        AssertTrue(devices.Items.Cast<BackupDestinationWindow.BackupDeviceOption>().All(d => d.DisplayName.Contains(d.Root.TrimEnd('\\'))), "Nome e lettera unita visibili");
        foreach (var device in devices.Items.Cast<BackupDestinationWindow.BackupDeviceOption>())
        {
            devices.SelectedItem = device;
            AssertEqual(device.Root, Path.GetPathRoot(folder.Text), "Cambiare dispositivo aggiorna il percorso proposto");
        }
        var selected = Path.Combine(DatabasePaths.AppDataDirectory, "destinazione-dal-dialogo");
        window.Dispatcher.BeginInvoke(() =>
        {
            window.UpdateLayout();
            var image = new RenderTargetBitmap((int)Math.Ceiling(window.ActualWidth), (int)Math.Ceiling(window.ActualHeight), 96, 96, PixelFormats.Pbgra32);
            image.Render(window);
            var encoder = new PngBitmapEncoder();
            encoder.Frames.Add(BitmapFrame.Create(image));
            var output = Path.GetFullPath("artifacts/backup-destinazioni-2026-11-25");
            Directory.CreateDirectory(output);
            using (var file = File.Create(Path.Combine(output, "scelta-dispositivo.png"))) encoder.Save(file);
            folder.Text = selected;
            typeof(BackupDestinationWindow).GetMethod("Confirm_Click", BindingFlags.Instance | BindingFlags.NonPublic)!
                .Invoke(window, [window, new RoutedEventArgs()]);
        }, DispatcherPriority.ApplicationIdle);
        AssertTrue(window.ShowDialog() == true, "Conferma del selettore di destinazione");
        AssertEqual(selected, window.SelectedDirectory, "Percorso scelto restituito al gestionale");
        AssertTrue(!Directory.Exists(selected), "Il dialogo da solo non crea backup o cartelle");
        AssertEqual(before, File.Exists(DatabasePaths.BackupSettingsPath) ? File.ReadAllText(DatabasePaths.BackupSettingsPath) : "", "Scegliere nel dialogo non altera anticipatamente le impostazioni");
        var local = new BackupDestinationWindow(false, service.LocalBackupDirectory);
        AssertEqual(service.LocalBackupDirectory, ((TextBox)local.FindName("FolderInput")).Text, "Cartella locale proposta senza modifiche");
        local.Close();
    });
}
