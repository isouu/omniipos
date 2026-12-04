using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using OmniPOS.Wpf.ViewModels;

namespace OmniPOS.Wpf.Views;

public partial class AuthView : UserControl
{
    public AuthView()
    {
        InitializeComponent();
        Loaded += (_, _) => UsernameBox.Focus();
    }

    private void OnPasswordChanged(object sender, RoutedEventArgs e)
    {
        if (DataContext is AuthViewModel vm && sender is PasswordBox pb)
        {
            vm.PasswordInput = pb.Password;
        }
    }

    private void OnInputKeyDown(object sender, KeyEventArgs e)
    {
        if (e.Key == Key.Enter && DataContext is AuthViewModel vm)
        {
            vm.SubmitCommand.Execute(null);
        }
    }
}
