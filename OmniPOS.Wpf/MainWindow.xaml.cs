using System.ComponentModel;
using System.Windows;
using System.Windows.Input;
using OmniPOS.Wpf.ViewModels;

namespace OmniPOS.Wpf;

public partial class MainWindow : Window
{
    private WindowState _restoreState = WindowState.Normal;
    private MainViewModel? _boundVm;

    public MainWindow()
    {
        InitializeComponent();
        DataContextChanged += OnDataContextChanged;
        PreviewKeyDown += OnMainPreviewKeyDown;
    }

    private void OnDataContextChanged(object sender, DependencyPropertyChangedEventArgs e)
    {
        if (_boundVm != null)
            _boundVm.PropertyChanged -= OnVmPropertyChanged;

        _boundVm = e.NewValue as MainViewModel;
        if (_boundVm != null)
        {
            _boundVm.PropertyChanged += OnVmPropertyChanged;
            ApplyFullscreen(_boundVm.IsFullscreen);
        }
    }

    private void OnVmPropertyChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName == nameof(MainViewModel.IsFullscreen) && _boundVm != null)
        {
            ApplyFullscreen(_boundVm.IsFullscreen);
        }
    }

    private void ApplyFullscreen(bool fullscreen)
    {
        if (fullscreen)
        {
            _restoreState = WindowState == WindowState.Minimized ? WindowState.Normal : WindowState;
            WindowStyle = WindowStyle.None;
            WindowState = WindowState.Maximized;
        }
        else
        {
            WindowStyle = WindowStyle.SingleBorderWindow;
            WindowState = _restoreState;
        }
    }

    private void OnMainPreviewKeyDown(object sender, KeyEventArgs e)
    {
        if (e.Key == Key.F11 && _boundVm != null)
        {
            _boundVm.IsFullscreen = !_boundVm.IsFullscreen;
            e.Handled = true;
        }
    }
}
