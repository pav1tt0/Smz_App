using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Globalization;
using System.IO;
using System.Reflection;
using System.Text;
using System.Text.RegularExpressions;
using System.Windows;
using Microsoft.Win32;
using SMZ.Conta.App.Data;
using SMZ.Conta.App.Infrastructure;
using SMZ.Conta.App.Models;
using SMZ.Conta.App.Printing;
using SMZ.Conta.App.Views;

namespace SMZ.Conta.App.ViewModels;

public sealed partial class MainWindowViewModel : ObservableObject
{
    public event EventHandler? ReauthenticationRequired;

    private void CreaBackupLocaleManuale()
    {
        try
        {
            var result = _backupService.CreateLocalBackup("manual");
            AggiornaStatoBackup();
            Stato = $"Backup locale creato: {Path.GetFileName(result.BackupPath)}";
            MessageBox.Show(
                $"Backup locale creato in:\n{result.BackupPath}",
                "Backup locale",
                MessageBoxButton.OK,
                MessageBoxImage.Information);
        }
        catch (Exception ex)
        {
            MessageBox.Show(ex.Message, "Backup locale", MessageBoxButton.OK, MessageBoxImage.Warning);
            Stato = "Backup locale non riuscito.";
        }
    }

    private void CreaBackupEsternoManuale() => ConfiguraDestinazioneBackup(external: true);

    private void ConfiguraCartellaBackupEsterno()
    {
        ConfiguraDestinazioneBackup(external: true);
    }

    private void ConfiguraCartellaBackupLocale() => ConfiguraDestinazioneBackup(external: false);

    private void ConfiguraDestinazioneBackup(bool external)
    {
        var title = external ? "Backup esterno" : "Backup locale";
        var dialog = new BackupDestinationWindow(external,
            external ? _backupSettings.ExternalBackupDirectory : _backupService.LocalBackupDirectory)
        { Owner = Application.Current.MainWindow };
        if (dialog.ShowDialog() != true) return;
        try
        {
            var result = external
                ? _backupService.ConfigureExternalBackupDirectory(dialog.SelectedDirectory)
                : _backupService.ConfigureLocalBackupDirectory(dialog.SelectedDirectory);
            var saved = _backupService.LoadSettings();
            _backupSettings.LocalBackupDirectory = saved.LocalBackupDirectory;
            _backupSettings.ExternalBackupDirectory = saved.ExternalBackupDirectory;
            AggiornaStatoBackup();
            Stato = $"{title}: cartella impostata e primo backup creato.";
            MessageBox.Show($"Destinazione salvata.\n\nPrimo backup creato in:\n{result.BackupPath}\n\nI backup precedenti restano nella loro cartella.",
                title, MessageBoxButton.OK, MessageBoxImage.Information);
        }
        catch (Exception ex)
        {
            MessageBox.Show($"La destinazione precedente resta in uso.\n\n{ex.Message}", title, MessageBoxButton.OK, MessageBoxImage.Warning);
            Stato = $"{title}: cambio destinazione non riuscito.";
        }
    }

    private void RipristinaDaBackup()
    {
        var dialog = new OpenFileDialog
        {
            Title = "Seleziona un backup SMZ da ripristinare",
            Filter = "Backup SMZ (*.smzbak)|*.smzbak|Archivio ZIP (*.zip)|*.zip|Tutti i file|*.*",
            CheckFileExists = true,
            Multiselect = false,
            InitialDirectory = GetBackupRestoreInitialDirectory(),
        };

        if (dialog.ShowDialog() != true)
        {
            return;
        }

        var areeConModifiche = GetAreeConModificheNonSalvate();
        var avvisoModifiche = areeConModifiche.Count == 0
            ? string.Empty
            : $"\n\nAttenzione: le modifiche non salvate in {string.Join(", ", areeConModifiche)} andranno perse.";
        var conferma = MessageBox.Show(
            $"Ripristinare il backup selezionato?\n\n{dialog.FileName}\n\nIl file verra controllato prima di sostituire i dati. Sara creato un backup di sicurezza del database attuale e, al termine, sara necessario accedere nuovamente.{avvisoModifiche}",
            "Ripristina backup",
            MessageBoxButton.YesNo,
            MessageBoxImage.Warning);

        if (conferma != MessageBoxResult.Yes)
        {
            return;
        }

        try
        {
            var result = _backupService.RestoreBackup(dialog.FileName);
            AggiornaStatoBackup();
            Stato = $"Backup ripristinato: {Path.GetFileName(result.RestoredBackupPath)}. Nuovo accesso richiesto.";
            MessageBox.Show(
                $"Ripristino completato e verificato.\n\nBackup applicato:\n{result.RestoredBackupPath}\n\nBackup di sicurezza creato prima del restore:\n{result.SafetyBackupPath}\n\nLa sessione corrente verra chiusa: accedi nuovamente con un account presente nel database ripristinato.",
                "Ripristino backup",
                MessageBoxButton.OK,
                MessageBoxImage.Information);
            ReauthenticationRequired?.Invoke(this, EventArgs.Empty);
        }
        catch (Exception ex)
        {
            MessageBox.Show(ex.Message, "Ripristino backup", MessageBoxButton.OK, MessageBoxImage.Warning);
            Stato = "Ripristino backup non riuscito.";
        }
    }

    private void EseguiBackupLocaleAutomaticoAvvio()
    {
        if (!_backupService.NeedsAutomaticLocalBackup())
        {
            return;
        }

        try
        {
            _backupService.CreateLocalBackup("startup-auto");
            EseguiBackupEsternoSilenzioso("startup-auto");
            AggiornaStatoBackup();
            Stato = "Backup locale automatico eseguito all'avvio.";
        }
        catch (Exception ex)
        {
            AggiornaStatoBackup();
            Stato = $"Avvio completato, ma il backup locale automatico non e riuscito: {ex.Message}";
        }
    }

    private void EseguiBackupLocaleSilenzioso(string reason)
    {
        try
        {
            _backupService.CreateLocalBackup(reason);
            EseguiBackupEsternoSilenzioso(reason);
            AggiornaStatoBackup();
        }
        catch (Exception ex)
        {
            AggiornaStatoBackup();
            Stato = $"{Stato} Backup locale non riuscito: {ex.Message}";
        }
    }

    private void EseguiBackupEsternoSilenzioso(string reason)
    {
        if (string.IsNullOrWhiteSpace(_backupSettings.ExternalBackupDirectory))
        {
            return;
        }

        try
        {
            _backupService.CreateExternalBackup(_backupSettings.ExternalBackupDirectory, reason);
        }
        catch (Exception ex)
        {
            Stato = $"{Stato} Backup esterno non riuscito: {ex.Message}";
        }
    }

    private string GetBackupRestoreInitialDirectory()
    {
        if (!string.IsNullOrWhiteSpace(_backupSettings.ExternalBackupDirectory)
            && Directory.Exists(_backupSettings.ExternalBackupDirectory))
        {
            return _backupSettings.ExternalBackupDirectory;
        }

        if (Directory.Exists(_backupService.LocalBackupDirectory))
        {
            return _backupService.LocalBackupDirectory;
        }

        return Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments);
    }
}
