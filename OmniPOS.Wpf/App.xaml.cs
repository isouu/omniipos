using System;
using System.IO;
using System.Windows;
using System.Windows.Threading;
using OmniPOS.Wpf.Localization;
using OmniPOS.Wpf.Models;
using OmniPOS.Wpf.Services;
using OmniPOS.Wpf.ViewModels;

namespace OmniPOS.Wpf;

public partial class App : Application
{
    private PosService? _posService;
    private DispatcherTimer? _autoBackupTimer;

    protected override void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);

        DispatcherUnhandledException += OnDispatcherUnhandledException;

        string appDataDir = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
            "OmniPOS");
        Directory.CreateDirectory(appDataDir);

        string dbPath = Environment.GetEnvironmentVariable("OMNIPOS_DB_PATH")
            ?? Path.Combine(appDataDir, "omnipos.db");
        string backupDir = Environment.GetEnvironmentVariable("OMNIPOS_BACKUP_DIR")
            ?? Path.Combine(appDataDir, "backups");

        _posService = new PosService(dbPath, backupDir);
        var settings = _posService.GetSettings();
        TranslationService.Instance.SetLanguage(
            string.Equals(settings.DefaultLanguage, "fr", StringComparison.OrdinalIgnoreCase)
                ? AppLanguage.Fr
                : AppLanguage.Ar);

        _autoBackupTimer = new DispatcherTimer
        {
            Interval = TimeSpan.FromHours(1)
        };
        _autoBackupTimer.Tick += (_, _) =>
        {
            try { _posService?.CheckAutoBackup(); } catch { }
        };
        _autoBackupTimer.Start();

        var mainVm = new MainViewModel(_posService, new WpfDialogService());
        var mainWindow = new MainWindow
        {
            DataContext = mainVm
        };
        MainWindow = mainWindow;
        mainWindow.Show();
    }

    public static void ApplyTheme(bool isDark)
    {
        var dicts = Current.Resources.MergedDictionaries;
        if (dicts.Count > 0)
        {
            dicts[0] = new ResourceDictionary
            {
                Source = new Uri(isDark ? "/Themes/DarkTheme.xaml" : "/Themes/LightTheme.xaml", UriKind.Relative)
            };
        }
    }

    private void OnDispatcherUnhandledException(object sender, DispatcherUnhandledExceptionEventArgs e)
    {
        MessageBox.Show(e.Exception.Message, "OmniPOS Error", MessageBoxButton.OK, MessageBoxImage.Error);
        e.Handled = true;
    }

    protected override void OnExit(ExitEventArgs e)
    {
        _autoBackupTimer?.Stop();
        _posService?.Dispose();
        base.OnExit(e);
    }
}
