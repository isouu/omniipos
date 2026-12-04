using System.Windows;
using Microsoft.Win32;
using OmniPOS.Wpf.Models;
using OmniPOS.Wpf.Views;

namespace OmniPOS.Wpf.Services;

public sealed class WpfDialogService : IDialogService
{
    public bool Confirm(string message, string title) =>
        MessageBox.Show(message, title, MessageBoxButton.YesNo, MessageBoxImage.Warning) == MessageBoxResult.Yes;

    public void ShowInfo(string message, string title) =>
        MessageBox.Show(message, title, MessageBoxButton.OK, MessageBoxImage.Information);

    public void ShowError(string message, string title) =>
        MessageBox.Show(message, title, MessageBoxButton.OK, MessageBoxImage.Error);

    public string? OpenFile(string filter)
    {
        var dlg = new OpenFileDialog { Filter = filter };
        return dlg.ShowDialog() == true ? dlg.FileName : null;
    }

    public string? SaveFile(string defaultFileName, string filter)
    {
        var dlg = new SaveFileDialog
        {
            FileName = defaultFileName,
            Filter = filter
        };
        return dlg.ShowDialog() == true ? dlg.FileName : null;
    }

    public void ShowThermalReceipt(ApplicationSettings settings, SaleInvoice? sale = null, ReturnInvoice? returnInvoice = null)
    {
        var win = new ThermalReceiptWindow(settings, sale, returnInvoice)
        {
            Owner = Application.Current?.MainWindow
        };
        win.ShowDialog();
    }

    public void ApplyTheme(bool isDark)
    {
        if (Application.Current != null)
        {
            App.ApplyTheme(isDark);
        }
    }

    public void RequestShutdown()
    {
        Application.Current?.Dispatcher.Invoke(() => Application.Current.Shutdown());
    }
}
