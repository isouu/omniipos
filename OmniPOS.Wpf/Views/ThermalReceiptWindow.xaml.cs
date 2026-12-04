using System.Windows;
using OmniPOS.Wpf.Localization;
using OmniPOS.Wpf.Models;
using OmniPOS.Wpf.Services;

namespace OmniPOS.Wpf.Views;

public partial class ThermalReceiptWindow : Window
{
    private readonly ApplicationSettings _settings;
    private readonly AppLanguage _lang;
    private readonly SaleInvoice? _sale;
    private readonly ReturnInvoice? _returnInvoice;
    private string _paperWidth;

    public string WindowTitle { get; }

    public ThermalReceiptWindow(ApplicationSettings settings, SaleInvoice? sale = null, ReturnInvoice? returnInvoice = null)
    {
        _settings = settings;
        _lang = TranslationService.Instance.CurrentLanguage;
        _sale = sale;
        _returnInvoice = returnInvoice;
        _paperWidth = string.IsNullOrWhiteSpace(settings.ReceiptPaperWidth) ? "80mm" : settings.ReceiptPaperWidth;

        var t = TranslationService.Instance.T;
        WindowTitle = returnInvoice != null ? t.ReceiptReturnTitle : t.ReceiptTitle;
        DataContext = this;
        InitializeComponent();
        RefreshDocument();
    }

    private void RefreshDocument()
    {
        DocViewer.Document = ThermalPrintService.BuildReceiptDocument(_settings, _lang, _sale, _returnInvoice, _paperWidth);
    }

    private void OnSelect58(object sender, RoutedEventArgs e)
    {
        _paperWidth = "58mm";
        RefreshDocument();
    }

    private void OnSelect80(object sender, RoutedEventArgs e)
    {
        _paperWidth = "80mm";
        RefreshDocument();
    }

    private void OnPrint(object sender, RoutedEventArgs e)
    {
        ThermalPrintService.PrintReceipt(_settings, _lang, _sale, _returnInvoice, _paperWidth, showDialog: true);
    }

    private void OnClose(object sender, RoutedEventArgs e) => Close();
}
