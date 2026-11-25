using System.Windows;
using System.Windows.Controls;

namespace SMZ.Conta.App.Views;

public partial class HomeView : UserControl
{
    public HomeView()
    {
        InitializeComponent();
    }

    private void GestioneMissioni_Click(object sender, RoutedEventArgs e)
    {
        MessageBox.Show(
            Window.GetWindow(this),
            "Ci stiamo lavorando",
            "Gestione missioni",
            MessageBoxButton.OK,
            MessageBoxImage.Information);
    }
}
