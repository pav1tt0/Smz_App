using System.Windows;
using SMZ.Conta.App.Data;
using SMZ.Conta.App.Models;

namespace SMZ.Conta.App.Views;

public partial class CorrectPersonaleIdentityWindow : Window
{
    private readonly AccessSession _session;
    private readonly Personale _personale;
    public int CorrectedPerId { get; private set; }
    public string SafetyBackupPath { get; private set; } = string.Empty;

    public CorrectPersonaleIdentityWindow(AccessSession session, Personale personale)
    {
        InitializeComponent();
        _session = session;
        _personale = personale;
        CurrentIdentity.Text = $"Scheda attuale: {personale.Cognome} {personale.Nome} · PerID {personale.PerId}";
        NewPerIdInput.Text = personale.PerId.ToString();
        SurnameInput.Text = personale.Cognome;
        NameInput.Text = personale.Nome;
    }

    private void Confirm_Click(object sender, RoutedEventArgs e)
    {
        ErrorText.Text = string.Empty;
        try
        {
            if (!int.TryParse(NewPerIdInput.Text.Trim(), out var newPerId) || newPerId <= 0)
                throw new InvalidOperationException("Inserisci un PerID numerico maggiore di zero.");
            PersonaleIdentityService.ValidateNames(SurnameInput.Text, NameInput.Text);
            if (newPerId == _personale.PerId && SurnameInput.Text.Trim() == _personale.Cognome && NameInput.Text.Trim() == _personale.Nome)
                throw new InvalidOperationException("Nessuna correzione da salvare.");
            if (ConfirmationInput.IsChecked != true)
                throw new InvalidOperationException("Verifica i dati e seleziona la conferma prima di procedere.");
            SafetyBackupPath = new PersonaleIdentityService().Correct(_session, _personale.PerId, newPerId, SurnameInput.Text, NameInput.Text);
            CorrectedPerId = newPerId;
            DialogResult = true;
        }
        catch (Exception ex) { ErrorText.Text = ex.Message; }
    }
}
