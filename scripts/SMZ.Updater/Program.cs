using System.Diagnostics;
using System.IO;
using System.Reflection;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using Microsoft.Win32;

namespace SMZ.Updater;

public static class Program
{
    public static Stream OpenPayload() => Assembly.GetExecutingAssembly().GetManifestResourceStream("SMZ.UpdatePayload.zip")
        ?? throw new InvalidOperationException("Il file di aggiornamento è incompleto. Usare l'eseguibile distribuito.");

    [STAThread]
    public static int Main(string[] args)
    {
        if (args is ["--verify-payload", var output])
        {
            try
            {
                using var payload = OpenPayload();
                var result = UpdatePayload.Extract(payload, Path.GetFullPath(output));
                File.WriteAllText(Path.Combine(output, "verifica.json"), System.Text.Json.JsonSerializer.Serialize(result));
                return 0;
            }
            catch { return 1; }
        }
        if (args.Length != 0) return 2;
        if (!Environment.Is64BitOperatingSystem)
        {
            MessageBox.Show("Questo aggiornamento richiede Windows a 64 bit.", "Aggiornamento SMZ");
            return 1;
        }
        var app = new Application();
        app.Run(new UpdateWindow());
        return 0;
    }
}

public sealed class UpdateWindow : Window
{
    private readonly TextBlock _status = new() { TextWrapping = TextWrapping.Wrap, FontSize = 16, Margin = new Thickness(0, 20, 0, 20) };
    private readonly Button _action = new() { Content = "Riprova", MinWidth = 130, Padding = new Thickness(18, 10, 18, 10), Visibility = Visibility.Collapsed };
    private readonly ProgressBar _progress = new() { Height = 6, IsIndeterminate = true };
    private bool _busy;
    private string? _installation;
    private UpdateResult? _result;

    public UpdateWindow()
    {
        Title = "Aggiornamento SMZ";
        Width = 640; Height = 430; MinWidth = 480; MinHeight = 350;
        WindowStartupLocation = WindowStartupLocation.CenterScreen;
        Background = new SolidColorBrush(Color.FromRgb(245, 248, 252));
        var panel = new StackPanel { Margin = new Thickness(28) };
        panel.Children.Add(new TextBlock { Text = "Aggiornamento SMZ", FontSize = 26, FontWeight = FontWeights.SemiBold });
        panel.Children.Add(new TextBlock { Text = "Copia di sicurezza e aggiornamento del programma", FontSize = 15, Margin = new Thickness(0, 8, 0, 8), TextWrapping = TextWrapping.Wrap });
        panel.Children.Add(_status); panel.Children.Add(_progress); panel.Children.Add(_action);
        Content = new ScrollViewer { Content = panel, VerticalScrollBarVisibility = ScrollBarVisibility.Auto };
        Loaded += async (_, _) => await RunUpdate();
        _action.Click += async (_, _) =>
        {
            if (_result is null) await RunUpdate();
            else
            {
                try
                {
                    var start = new ProcessStartInfo(Path.Combine(_result.ProgramDirectory, "SMZ.App.exe"))
                    { UseShellExecute = false, WorkingDirectory = _result.ProgramDirectory };
                    start.Environment["SMZ_CONTA_APPDATA"] = _result.DataDirectory;
                    Process.Start(start);
                    Close();
                }
                catch (Exception ex) { MessageBox.Show(this, ex.Message, "Avvio SMZ"); }
            }
        };
        Closing += (_, e) => { if (_busy) e.Cancel = true; };
    }

    private async Task RunUpdate()
    {
        if (_busy) return;
        try
        {
            _busy = true;
            _action.Visibility = Visibility.Collapsed;
            _progress.Visibility = Visibility.Visible;
            _status.Text = "Ricerca dell'installazione esistente…";
            _installation ??= Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Programs", "SMZ");
            if (!File.Exists(Path.Combine(_installation, "installazione.json")) && !Directory.Exists(UpdateEngine.BackupRoot(_installation)))
            {
                var dialog = new OpenFileDialog { Title = "Seleziona SMZ.App.exe nella cartella del programma installato", Filter = "Programma SMZ|SMZ.App.exe", CheckFileExists = true };
                if (dialog.ShowDialog(this) != true) { _status.Text = "Nessun aggiornamento eseguito."; return; }
                _installation = Path.GetDirectoryName(dialog.FileName)!;
            }
            var progress = new Progress<string>(message => _status.Text = message);
            _result = await Task.Run(() =>
            {
                using var payload = Program.OpenPayload();
                return new UpdateEngine(message => ((IProgress<string>)progress).Report(message)).Apply(_installation, payload);
            });
            _status.Text = "Aggiornamento completato.\n\nDatabase, account, password, impostazioni e collegamenti conservati.\n\n" +
                "Copia di sicurezza e programma precedente:\n" + Path.GetDirectoryName(_result.SafetyBackupPath);
            _action.Content = "Avvia SMZ";
        }
        catch (Exception ex)
        {
            _status.Text = ex.Message;
            _action.Content = "Riprova";
        }
        finally
        {
            _busy = false;
            _progress.Visibility = Visibility.Collapsed;
            _action.Visibility = Visibility.Visible;
        }
    }
}
