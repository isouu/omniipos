using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using OmniPOS.Wpf.ViewModels;

namespace OmniPOS.Wpf.Views;

public partial class PosView : UserControl
{
    public PosView()
    {
        InitializeComponent();
        Loaded += (_, _) => BarcodeInputBox.Focus();
    }

    private void OnBarcodeKeyDown(object sender, KeyEventArgs e)
    {
        if (e.Key == Key.Enter && DataContext is PosViewModel vm)
        {
            vm.HandleBarcodeSubmit();
            e.Handled = true;
        }
    }

    private void OnCartQtyLostFocus(object sender, RoutedEventArgs e)
    {
        if (sender is TextBox tb && tb.DataContext is CartLineViewModel line && DataContext is PosViewModel vm)
        {
            vm.UpdateLineQtyFromText(line, tb.Text);
        }
    }

    private void OnQuickSellPrint(object sender, RoutedEventArgs e)
    {
        if (DataContext is PosViewModel vm) vm.QuickCompleteSale(printReceipt: true);
    }

    private void OnPosKeyDown(object sender, KeyEventArgs e)
    {
        if (DataContext is not PosViewModel vm) return;

        switch (e.Key)
        {
            case Key.F1:
                BarcodeInputBox.Focus();
                e.Handled = true;
                break;
            case Key.F2:
                vm.OpenCheckoutCommand.Execute(null);
                e.Handled = true;
                break;
            case Key.F4:
                vm.ClearCartCommand.Execute(null);
                e.Handled = true;
                break;
            case Key.F6:
                vm.HoldCurrentCartCommand.Execute(null);
                e.Handled = true;
                break;
            case Key.F7:
                vm.OpenQueueCommand.Execute(null);
                e.Handled = true;
                break;
            case Key.F8:
                vm.QuickCompleteSale(printReceipt: false);
                e.Handled = true;
                break;
            case Key.F9:
                vm.QuickCompleteSale(printReceipt: true);
                e.Handled = true;
                break;
            case Key.Escape:
                vm.IsCheckoutOpen = false;
                vm.IsQueueOpen = false;
                e.Handled = true;
                break;
        }
    }
}
