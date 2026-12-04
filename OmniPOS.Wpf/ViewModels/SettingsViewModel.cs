using System;
using System.Collections.ObjectModel;
using System.IO;
using System.Threading.Tasks;
using OmniPOS.Wpf.Core;
using OmniPOS.Wpf.Localization;
using OmniPOS.Wpf.Models;
using OmniPOS.Wpf.Services;

namespace OmniPOS.Wpf.ViewModels;

public sealed class SettingsViewModel : ObservableObject
{
    private readonly MainViewModel _main;
    private UpdateManifest? _pendingManifest;

    public bool CanManageSettings => _main.HasPerm(PermissionKeys.SettingsManage);
    public bool CanManageBackup => _main.HasPerm(PermissionKeys.BackupManage);
    public bool IsAdmin => _main.CurrentUser?.Role == UserRole.Admin;
    public string CurrentVersion => UpdateService.GetCurrentVersion();

    private string _storeName = "";
    public string StoreName { get => _storeName; set => SetProperty(ref _storeName, value); }
    private string _storeAddress = "";
    public string StoreAddress { get => _storeAddress; set => SetProperty(ref _storeAddress, value); }
    private string _storePhone = "";
    public string StorePhone { get => _storePhone; set => SetProperty(ref _storePhone, value); }
    private string _currency = "DZD";
    public string Currency { get => _currency; set => SetProperty(ref _currency, value); }
    private string _paperWidth = "80mm";
    public string PaperWidth { get => _paperWidth; set => SetProperty(ref _paperWidth, value); }
    private string _footerFr = "";
    public string FooterFr { get => _footerFr; set => SetProperty(ref _footerFr, value); }
    private string _footerAr = "";
    public string FooterAr { get => _footerAr; set => SetProperty(ref _footerAr, value); }
    private string _invoicePrefix = "FAC";
    public string InvoicePrefix { get => _invoicePrefix; set => SetProperty(ref _invoicePrefix, value); }
    private string _returnPrefix = "RET";
    public string ReturnPrefix { get => _returnPrefix; set => SetProperty(ref _returnPrefix, value); }
    private string _purchasePrefix = "ACH";
    public string PurchasePrefix { get => _purchasePrefix; set => SetProperty(ref _purchasePrefix, value); }
    private bool _allowNegativeStock;
    public bool AllowNegativeStock { get => _allowNegativeStock; set => SetProperty(ref _allowNegativeStock, value); }
    private string _costingPolicy = "last_cost";
    public string CostingPolicy { get => _costingPolicy; set => SetProperty(ref _costingPolicy, value); }
    private string _expiryDays = "30";
    public string ExpiryDays { get => _expiryDays; set => SetProperty(ref _expiryDays, value); }
    private bool _autoBackupEnabled = true;
    public bool AutoBackupEnabled { get => _autoBackupEnabled; set => SetProperty(ref _autoBackupEnabled, value); }

    private string _updateManifestUrl = "";
    public string UpdateManifestUrl { get => _updateManifestUrl; set => SetProperty(ref _updateManifestUrl, value); }

    private bool _isCheckingUpdate;
    public bool IsCheckingUpdate
    {
        get => _isCheckingUpdate;
        private set
        {
            if (SetProperty(ref _isCheckingUpdate, value))
                OnPropertyChanged(nameof(CanRunUpdateActions));
        }
    }
    public bool CanRunUpdateActions => !IsCheckingUpdate;

    private bool _hasAvailableUpdate;
    public bool HasAvailableUpdate { get => _hasAvailableUpdate; private set => SetProperty(ref _hasAvailableUpdate, value); }

    private string _availableUpdateVersion = "";
    public string AvailableUpdateVersion { get => _availableUpdateVersion; private set => SetProperty(ref _availableUpdateVersion, value); }

    private string _availableUpdateNotes = "";
    public string AvailableUpdateNotes { get => _availableUpdateNotes; private set => SetProperty(ref _availableUpdateNotes, value); }

    private string _updateStatusMessage = "";
    public string UpdateStatusMessage
    {
        get => _updateStatusMessage;
        private set
        {
            if (SetProperty(ref _updateStatusMessage, value))
                OnPropertyChanged(nameof(HasUpdateStatusMessage));
        }
    }
    public bool HasUpdateStatusMessage => !string.IsNullOrWhiteSpace(UpdateStatusMessage);

    public ObservableCollection<BackupEntry> Backups { get; } = new();

    public RelayCommand SaveSettingsCommand { get; }
    public RelayCommand CreateBackupCommand { get; }
    public RelayCommand ImportBackupCommand { get; }
    public RelayCommand<BackupEntry> RestoreBackupCommand { get; }
    public RelayCommand<BackupEntry> ExportBackupFileCommand { get; }
    public RelayCommand CheckForUpdatesCommand { get; }
    public RelayCommand DownloadAndInstallUpdateCommand { get; }
    public RelayCommand InstallLocalUpdateCommand { get; }
    public RelayCommand DeleteAllProductsCommand { get; }
    public RelayCommand ResetAllStockCommand { get; }
    public RelayCommand ResetNegativeStockCommand { get; }

    public SettingsViewModel(MainViewModel main)
    {
        _main = main;
        SaveSettingsCommand = new RelayCommand(SaveSettings);
        CreateBackupCommand = new RelayCommand(CreateBackup);
        ImportBackupCommand = new RelayCommand(ImportBackup);
        RestoreBackupCommand = new RelayCommand<BackupEntry>(RestoreBackup);
        ExportBackupFileCommand = new RelayCommand<BackupEntry>(ExportBackupFile);
        CheckForUpdatesCommand = new RelayCommand(() => _ = CheckForUpdatesAsync());
        DownloadAndInstallUpdateCommand = new RelayCommand(() => _ = DownloadAndInstallUpdateAsync());
        InstallLocalUpdateCommand = new RelayCommand(InstallLocalUpdate);
        DeleteAllProductsCommand = new RelayCommand(DeleteAllProducts);
        ResetAllStockCommand = new RelayCommand(ResetAllStock);
        ResetNegativeStockCommand = new RelayCommand(ResetNegativeStock);
        Load();
    }

    public void Load()
    {
        var s = _main.Service.GetSettings();
        StoreName = s.StoreName;
        StoreAddress = s.StoreAddress;
        StorePhone = s.StorePhone;
        Currency = s.Currency;
        PaperWidth = s.ReceiptPaperWidth;
        FooterFr = s.ReceiptFooterFr;
        FooterAr = s.ReceiptFooterAr;
        InvoicePrefix = s.InvoicePrefix;
        ReturnPrefix = s.ReturnPrefix;
        PurchasePrefix = s.PurchasePrefix;
        AllowNegativeStock = s.AllowNegativeStock == "true";
        CostingPolicy = s.CostingPolicy;
        ExpiryDays = s.ExpiryAlertDays;
        AutoBackupEnabled = s.AutoBackupEnabled == "true";
        UpdateManifestUrl = s.UpdateManifestUrl;

        Backups.Clear();
        if (CanManageBackup)
        {
            foreach (var b in _main.Service.ListBackups()) Backups.Add(b);
        }
    }

    private void SaveSettings()
    {
        if (_main.CurrentUser == null || !CanManageSettings) return;
        try
        {
            var current = _main.Service.GetSettings();
            current.StoreName = StoreName;
            current.StoreAddress = StoreAddress;
            current.StorePhone = StorePhone;
            current.Currency = Currency;
            current.ReceiptPaperWidth = PaperWidth;
            current.ReceiptFooterFr = FooterFr;
            current.ReceiptFooterAr = FooterAr;
            current.InvoicePrefix = InvoicePrefix;
            current.ReturnPrefix = ReturnPrefix;
            current.PurchasePrefix = PurchasePrefix;
            current.AllowNegativeStock = AllowNegativeStock ? "true" : "false";
            current.CostingPolicy = CostingPolicy;
            current.ExpiryAlertDays = ExpiryDays;
            current.AutoBackupEnabled = AutoBackupEnabled ? "true" : "false";
            current.UpdateManifestUrl = UpdateManifestUrl?.Trim() ?? "";

            _main.Service.UpdateSettings(_main.CurrentUser, current);
            _main.RefreshSettings();
            _main.ShowToast(TranslationService.Instance.T.SaveBtn);
        }
        catch (Exception ex)
        {
            _main.ShowToast(ex.Message, isError: true);
        }
    }

    public async Task CheckForUpdatesAsync()
    {
        if (!CanManageSettings || IsCheckingUpdate) return;
        var t = TranslationService.Instance.T;
        IsCheckingUpdate = true;
        HasAvailableUpdate = false;
        _pendingManifest = null;
        UpdateStatusMessage = string.Empty;

        try
        {
            string manifestSource = UpdateManifestUrl?.Trim() ?? string.Empty;
            if (_main.CurrentUser != null)
            {
                var current = _main.Service.GetSettings();
                current.UpdateManifestUrl = manifestSource;
                _main.Service.UpdateSettings(_main.CurrentUser, current);
                _main.RefreshSettings();
            }

            var res = await UpdateService.CheckForUpdatesAsync(manifestSource);
            if (res.UpdateAvailable && res.Manifest != null)
            {
                _pendingManifest = res.Manifest;
                HasAvailableUpdate = true;
                AvailableUpdateVersion = res.Manifest.Version;
                AvailableUpdateNotes = TranslationService.Instance.IsArabic
                    ? (res.Manifest.ReleaseNotesAr ?? res.Manifest.ReleaseNotesFr ?? "")
                    : (res.Manifest.ReleaseNotesFr ?? res.Manifest.ReleaseNotesAr ?? "");
                UpdateStatusMessage = $"{t.SetUpdateAvailable}: v{res.Manifest.Version}";
            }
            else
            {
                UpdateStatusMessage = $"{t.SetUpdateUpToDate} (v{res.CurrentVersion})";
            }
        }
        catch (Exception ex)
        {
            UpdateStatusMessage = ex.Message;
            _main.ShowToast(ex.Message, isError: true);
        }
        finally
        {
            IsCheckingUpdate = false;
        }
    }

    private async Task DownloadAndInstallUpdateAsync()
    {
        if (!IsAdmin || _pendingManifest == null || IsCheckingUpdate) return;
        var t = TranslationService.Instance.T;
        if (!_main.Dialogs.Confirm(t.SetUpdateConfirmInstall, t.ConfirmTitle)) return;

        IsCheckingUpdate = true;
        UpdateStatusMessage = t.SetUpdateDownloading;
        try
        {
            string pkgPath = await UpdateService.DownloadUpdatePackageAsync(_pendingManifest);
            UpdateService.LaunchInPlaceUpdate(pkgPath, silent: true, installerType: _pendingManifest.InstallerType);
            _main.Dialogs.RequestShutdown();
        }
        catch (Exception ex)
        {
            UpdateStatusMessage = ex.Message;
            _main.ShowToast(ex.Message, isError: true);
        }
        finally
        {
            IsCheckingUpdate = false;
        }
    }

    private void InstallLocalUpdate()
    {
        if (!IsAdmin || IsCheckingUpdate) return;
        string? file = _main.Dialogs.OpenFile("OmniPOS Update Package (*.exe;*.zip)|*.exe;*.zip");
        if (string.IsNullOrWhiteSpace(file)) return;

        var t = TranslationService.Instance.T;
        if (!_main.Dialogs.Confirm(t.SetUpdateConfirmInstall, t.ConfirmTitle)) return;

        try
        {
            UpdateService.LaunchInPlaceUpdate(file, silent: true);
            _main.Dialogs.RequestShutdown();
        }
        catch (Exception ex)
        {
            _main.ShowToast(ex.Message, isError: true);
        }
    }

    private void CreateBackup()
    {
        if (_main.CurrentUser == null || !CanManageBackup) return;
        try
        {
            var entry = _main.Service.CreateDatabaseBackup(_main.CurrentUser, "manual");
            Load();
            _main.ShowToast(entry.Filename);
        }
        catch (Exception ex)
        {
            _main.ShowToast(ex.Message, isError: true);
        }
    }

    private void ImportBackup()
    {
        if (_main.CurrentUser == null || !CanManageBackup) return;
        string? file = _main.Dialogs.OpenFile("SQLite Database (*.db)|*.db");
        if (string.IsNullOrWhiteSpace(file)) return;
        if (!file.EndsWith(".db", StringComparison.OrdinalIgnoreCase))
        {
            _main.ShowToast(TranslationService.Instance.T.SetImportBackupInvalidExt, isError: true);
            return;
        }

        if (!_main.Dialogs.Confirm(TranslationService.Instance.T.SetImportBackupConfirm, TranslationService.Instance.T.ConfirmTitle))
            return;

        try
        {
            _main.Service.ImportDatabaseFromFile(file, _main.CurrentUser);
            Load();
            _main.RefreshSettings();
            _main.RefreshCashSession();
            _main.ShowToast(TranslationService.Instance.T.SetImportBackupSuccess);
        }
        catch (Exception ex)
        {
            _main.ShowToast(ex.Message, isError: true);
        }
    }

    private void RestoreBackup(BackupEntry? entry)
    {
        if (entry == null || _main.CurrentUser == null || !CanManageBackup) return;
        if (!_main.Dialogs.Confirm(TranslationService.Instance.T.SetRestoreConfirm, TranslationService.Instance.T.ConfirmTitle))
            return;

        try
        {
            _main.Service.RestoreDatabaseFromBackup(entry.Filename, _main.CurrentUser);
            Load();
            _main.RefreshSettings();
            _main.RefreshCashSession();
            _main.ShowToast(entry.Filename);
        }
        catch (Exception ex)
        {
            _main.ShowToast(ex.Message, isError: true);
        }
    }

    private void ExportBackupFile(BackupEntry? entry)
    {
        if (entry == null || !File.Exists(entry.FilePath)) return;
        string? target = _main.Dialogs.SaveFile(entry.Filename, "SQLite Database (*.db)|*.db");
        if (!string.IsNullOrWhiteSpace(target))
        {
            File.Copy(entry.FilePath, target, overwrite: true);
            _main.ShowToast(entry.Filename);
        }
    }

    private void DeleteAllProducts()
    {
        if (_main.CurrentUser == null || !IsAdmin) return;
        if (!_main.Dialogs.Confirm(TranslationService.Instance.T.SetDeleteAllProductsConfirm, TranslationService.Instance.T.ConfirmTitle))
            return;

        try
        {
            _main.Service.DeleteAllProducts(_main.CurrentUser);
            _main.ShowToast(TranslationService.Instance.T.SetDeleteAllProductsSuccess);
        }
        catch (Exception ex)
        {
            _main.ShowToast(ex.Message, isError: true);
        }
    }

    private void ResetAllStock()
    {
        if (_main.CurrentUser == null || !IsAdmin) return;
        if (!_main.Dialogs.Confirm(TranslationService.Instance.T.SetResetAllStockConfirm, TranslationService.Instance.T.ConfirmTitle))
            return;

        try
        {
            _main.Service.ResetAllStockToZero(_main.CurrentUser);
            _main.ShowToast(TranslationService.Instance.T.SetResetAllStockSuccess);
        }
        catch (Exception ex)
        {
            _main.ShowToast(ex.Message, isError: true);
        }
    }

    private void ResetNegativeStock()
    {
        if (_main.CurrentUser == null || !IsAdmin) return;
        if (!_main.Dialogs.Confirm(TranslationService.Instance.T.SetResetNegativeStockConfirm, TranslationService.Instance.T.ConfirmTitle))
            return;

        try
        {
            _main.Service.ResetNegativeStockToZero(_main.CurrentUser);
            _main.ShowToast(TranslationService.Instance.T.SetResetNegativeStockSuccess);
        }
        catch (Exception ex)
        {
            _main.ShowToast(ex.Message, isError: true);
        }
    }
}
