using OmniPOS.Wpf.Models;

namespace OmniPOS.Wpf.Services;

public interface IDialogService
{
    bool Confirm(string message, string title);
    void ShowInfo(string message, string title);
    void ShowError(string message, string title);
    string? OpenFile(string filter);
    string? SaveFile(string defaultFileName, string filter);
    void ShowThermalReceipt(ApplicationSettings settings, SaleInvoice? sale = null, ReturnInvoice? returnInvoice = null);
    void ApplyTheme(bool isDark);
    void RequestShutdown();
}
