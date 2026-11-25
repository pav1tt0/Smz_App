using System.Windows;
using SMZ.Conta.App.Infrastructure;
using SMZ.Conta.App.Views;

namespace SMZ.Conta.App.ViewModels;

public sealed partial class MainWindowViewModel
{
    public RelayCommand CorrectPersonaleIdentityCommand { get; private set; } = null!;

    private void CorreggiIdentitaPersonale()
    {
        if (!IsAdministrator || !IsExistingPerson) return;
        var pending = GetAreeConModificheNonSalvate();
        if (pending.Count != 0)
        {
            MessageBox.Show($"Salva o annulla prima le modifiche in: {string.Join(", ", pending)}.", "Correzione PerID", MessageBoxButton.OK, MessageBoxImage.Information);
            return;
        }
        var personale = _repository.GetPersonaleById(PerId);
        if (personale is null) return;
        var dialog = new CorrectPersonaleIdentityWindow(_session, personale) { Owner = Application.Current.MainWindow };
        if (dialog.ShowDialog() != true) return;

        MessageBox.Show($"Correzione salvata: {personale.PerId} → {dialog.CorrectedPerId}.\n\nBackup precedente:\n{dialog.SafetyBackupPath}"
            + (personale.PerId == _session.PerId ? "\n\nAccedi nuovamente con il nuovo PerID e la stessa password." : string.Empty),
            "Correzione completata", MessageBoxButton.OK, MessageBoxImage.Information);
        if (personale.PerId == _session.PerId)
        {
            ReauthenticationRequired?.Invoke(this, EventArgs.Empty);
            return;
        }
        try
        {
            RicaricaDatiApplicazioneDaDatabase();
            InizializzaLibretto();
            ReloadAccessUsers();
            CaricaPersonale(dialog.CorrectedPerId);
            SezioneAttivaIndex = PersonalSectionIndex;
            IsSchedaPersonaleVisibile = true;
            AggiornaStatoBackup();
            Stato = $"Correzione salvata: PerID {dialog.CorrectedPerId}. Backup precedente disponibile.";
        }
        catch (Exception ex)
        {
            MessageBox.Show($"La correzione è stata salvata. Riavvia SMZ per ricaricare gli elenchi.\n\n{ex.Message}",
                "Aggiornamento elenchi", MessageBoxButton.OK, MessageBoxImage.Warning);
            ReauthenticationRequired?.Invoke(this, EventArgs.Empty);
        }
    }
}
