using System.IO;
using System.Windows;
using System.Windows.Controls;
using Microsoft.Win32;

namespace SMZ.Conta.App.Views;

public partial class BackupDestinationWindow : Window
{
    private readonly bool _external;
    private bool _refreshing;
    public string SelectedDirectory { get; private set; } = string.Empty;

    public BackupDestinationWindow(bool external, string initialDirectory)
    {
        InitializeComponent();
        _external = external;
        Title = Heading.Text = external ? "Destinazione backup esterno" : "Cartella backup locale";
        Description.Text = external
            ? "Scegli una chiavetta, un disco o una cartella. Se hai appena collegato il dispositivo, premi Aggiorna."
            : "Scegli la cartella per i backup locali, anche automatici. I backup precedenti restano nella loro cartella.";
        FolderInput.Text = initialDirectory;
        RefreshDevices();
    }

    private void RefreshDevices()
    {
        var devices = new List<BackupDeviceOption>();
        foreach (var drive in DriveInfo.GetDrives())
        {
            try
            {
                if (!drive.IsReady || drive.DriveType is not (DriveType.Fixed or DriveType.Removable or DriveType.Network)) continue;
                var label = string.IsNullOrWhiteSpace(drive.VolumeLabel) ? "Disco" : drive.VolumeLabel;
                var type = drive.DriveType == DriveType.Removable ? "USB / rimovibile" : drive.DriveType == DriveType.Network ? "Rete" : "Disco";
                devices.Add(new(drive.RootDirectory.FullName, $"{label} ({drive.Name.TrimEnd('\\')}) · {type}", drive.DriveType));
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException) { }
        }
        _refreshing = true;
        try
        {
            DeviceInput.ItemsSource = devices;
            var root = GetRoot(FolderInput.Text);
            DeviceInput.SelectedItem = string.IsNullOrWhiteSpace(FolderInput.Text)
                ? (_external ? devices.FirstOrDefault(d => d.Type == DriveType.Removable) : devices.FirstOrDefault(d => d.Type == DriveType.Fixed)) ?? devices.FirstOrDefault()
                : devices.FirstOrDefault(d => d.Root.Equals(root, StringComparison.OrdinalIgnoreCase));
        }
        finally { _refreshing = false; }
        if (string.IsNullOrWhiteSpace(FolderInput.Text) && DeviceInput.SelectedItem is BackupDeviceOption selected)
            FolderInput.Text = Path.Combine(selected.Root, "Backup SMZ");
    }

    private static string GetRoot(string path)
    {
        try { return Path.GetPathRoot(path) ?? ""; }
        catch (ArgumentException) { return ""; }
    }

    private void Device_Changed(object sender, SelectionChangedEventArgs e)
    {
        if (_refreshing || FolderInput is null || DeviceInput.SelectedItem is not BackupDeviceOption device) return;
        if (!device.Root.Equals(GetRoot(FolderInput.Text), StringComparison.OrdinalIgnoreCase))
            FolderInput.Text = Path.Combine(device.Root, "Backup SMZ");
        ErrorText.Text = "";
    }

    private void Refresh_Click(object sender, RoutedEventArgs e) => RefreshDevices();

    private void Browse_Click(object sender, RoutedEventArgs e)
    {
        var initial = Directory.Exists(FolderInput.Text) ? FolderInput.Text
            : DeviceInput.SelectedItem is BackupDeviceOption device ? device.Root
            : Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments);
        var dialog = new OpenFolderDialog { Title = "Scegli cartella di backup", InitialDirectory = initial };
        if (dialog.ShowDialog(this) != true) return;
        FolderInput.Text = dialog.FolderName;
        RefreshDevices();
        ErrorText.Text = "";
    }

    private void Confirm_Click(object sender, RoutedEventArgs e)
    {
        try
        {
            var folder = FolderInput.Text.Trim();
            if (string.IsNullOrWhiteSpace(folder) || !Path.IsPathFullyQualified(folder))
                throw new InvalidOperationException("Scegli un dispositivo e una cartella, oppure inserisci un percorso completo.");
            SelectedDirectory = Path.GetFullPath(folder);
            DialogResult = true;
        }
        catch (Exception ex) when (ex is ArgumentException or IOException or InvalidOperationException or NotSupportedException)
        { ErrorText.Text = ex.Message; }
    }

    public sealed record BackupDeviceOption(string Root, string DisplayName, DriveType Type);
}
