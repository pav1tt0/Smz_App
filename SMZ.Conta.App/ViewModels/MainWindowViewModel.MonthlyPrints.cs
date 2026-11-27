using System.Printing;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Documents;
using SMZ.Conta.App.Infrastructure;
using SMZ.Conta.App.Models;
using SMZ.Conta.App.Printing;

namespace SMZ.Conta.App.ViewModels;

public sealed partial class MainWindowViewModel
{
    private IReadOnlyList<AssistenzaSmzRiepilogo> _assistenzaMensileItems = [];
    public IReadOnlyList<AssistenzaSmzRiepilogo> AssistenzaMensileItems => _assistenzaMensileItems;
    public string AssistenzaMensileStato => AssistenzaMensileItems.Count == 0
        ? "Nessuna Assistenza SMZ presente nel periodo selezionato."
        : $"{AssistenzaMensileItems.Count} nominativi di Assistenza SMZ con {AssistenzaMensileItems.Sum(item => item.GiornateImpiego)} giornate utili.";
    public RelayCommand PrintAssistenzaSmzMensileCommand { get; private set; } = null!;
    public RelayCommand PrintIndennitaFuoriSedeMensileCommand { get; private set; } = null!;

    private void InitializeMonthlyPrints()
    {
        PrintAssistenzaSmzMensileCommand = new RelayCommand(
            () => StampaRiepilogoMensile(BuildAssistenzaFacsimile, "Assistenza SMZ"), () => CanManageOperations);
        PrintIndennitaFuoriSedeMensileCommand = new RelayCommand(
            () => StampaRiepilogoMensile(BuildFuoriSedeFacsimile, "Indennità fuori sede"), () => CanManageOperations);
    }

    private MonthlyFacsimile BuildAssistenzaFacsimile() => MonthlyFacsimile.Assistenza(ContabilitaPeriodoTitolo, AssistenzaMensileItems);
    private MonthlyFacsimile BuildFuoriSedeFacsimile() => MonthlyFacsimile.FuoriSede(ContabilitaPeriodoTitolo, IndennitaFuoriSedeItems);
    private FixedDocument BuildAssistenzaMensilePrintDocument() => MonthlyFacsimilePrintService.Build(BuildAssistenzaFacsimile());
    private FixedDocument BuildFuoriSedeMensilePrintDocument() => MonthlyFacsimilePrintService.Build(BuildFuoriSedeFacsimile());

    private void StampaRiepilogoMensile(Func<MonthlyFacsimile> buildModel, string title)
    {
        if (ContabilitaMeseSelezionato is null || ContabilitaAnnoSelezionato <= 0) return;
        try
        {
            var dialog = new PrintDialog
            {
                PrintTicket = { PageOrientation = PageOrientation.Portrait, PageMediaSize = new PageMediaSize(PageMediaSizeName.ISOA4) },
            };
            if (dialog.ShowDialog() != true) return;
            var document = MonthlyFacsimilePrintService.Build(buildModel(), new Size(dialog.PrintableAreaWidth, dialog.PrintableAreaHeight));
            dialog.PrintDocument(document.DocumentPaginator, $"{title} - {ContabilitaPeriodoTitolo}");
            Stato = $"Stampa {title} inviata alla stampante.";
        }
        catch (Exception ex)
        {
            MessageBox.Show(ex.Message, $"Stampa {title}", MessageBoxButton.OK, MessageBoxImage.Warning);
        }
    }
}
