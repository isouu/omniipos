using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;
using System.Threading.Tasks;
using ClosedXML.Excel;
using OmniPOS.Wpf.Core;
using OmniPOS.Wpf.Localization;
using OmniPOS.Wpf.Models;
using OmniPOS.Wpf.Services;
using OmniPOS.Wpf.ViewModels;
using Xunit;

namespace OmniPOS.Tests;

internal sealed class FakeDialogService : IDialogService
{
    public bool NextConfirmResult { get; set; } = true;
    public string? NextOpenFileResult { get; set; }
    public string? NextSaveFileResult { get; set; }

    public int ConfirmCalls { get; private set; }
    public int ThermalReceiptCalls { get; private set; }
    public SaleInvoice? LastReceiptSale { get; private set; }
    public ReturnInvoice? LastReceiptReturn { get; private set; }
    public bool ShutdownRequested { get; private set; }
    public bool? LastAppliedThemeDark { get; private set; }

    public bool Confirm(string message, string title)
    {
        ConfirmCalls++;
        return NextConfirmResult;
    }

    public void ShowInfo(string message, string title) { }
    public void ShowError(string message, string title) { }
    public string? OpenFile(string filter) => NextOpenFileResult;
    public string? SaveFile(string defaultFileName, string filter) => NextSaveFileResult;

    public void ShowThermalReceipt(ApplicationSettings settings, SaleInvoice? sale = null, ReturnInvoice? returnInvoice = null)
    {
        ThermalReceiptCalls++;
        LastReceiptSale = sale;
        LastReceiptReturn = returnInvoice;
    }

    public void ApplyTheme(bool isDark) => LastAppliedThemeDark = isDark;
    public void RequestShutdown() => ShutdownRequested = true;
}

public sealed class ViewModelAndServicesTests : IDisposable
{
    private readonly string _tempDir;
    private readonly PosService _service;
    private readonly FakeDialogService _dialogs;
    private readonly MainViewModel _main;
    private readonly User _admin;

    public ViewModelAndServicesTests()
    {
        _tempDir = Path.Combine(Path.GetTempPath(), $"omnipos_vm_test_{Guid.NewGuid():N}");
        Directory.CreateDirectory(_tempDir);
        string dbPath = Path.Combine(_tempDir, "test_vm.db");
        string backupDir = Path.Combine(_tempDir, "backups");
        _service = new PosService(dbPath, backupDir);
        _dialogs = new FakeDialogService();
        _main = new MainViewModel(_service, _dialogs);

        var auth = _main.AuthViewModel;
        Assert.True(auth.NeedsSetup);
        auth.StoreNameInput = "Supermarché Atlas";
        auth.FullNameInput = "Admin Principal";
        auth.UsernameInput = "admin";
        auth.PasswordInput = "AdminPass123!";
        auth.SeedCatalog = false;
        auth.SubmitCommand.Execute(null);

        Assert.True(_main.IsAuthenticated);
        _admin = _main.CurrentUser!;
    }

    public void Dispose()
    {
        _service.Dispose();
        if (Directory.Exists(_tempDir))
        {
            try { Directory.Delete(_tempDir, recursive: true); } catch { }
        }
    }

    [Fact]
    public void ExcelExportService_ExportReportsWorkbook_CreatesAllSixSheets()
    {
        var cat = _service.CreateCategory(_admin, "Boissons", "مشروبات");
        var prod = _service.CreateProduct(_admin, new ProductInput
        {
            NameFr = "Jus d'orange 1L",
            NameAr = "عصير برتقال",
            CategoryId = cat.Id,
            PurchasePriceCents = 12000,
            UnitSellingPriceCents = 16000,
            InitialStockQty = 40
        });
        var sup = _service.CreateSupplier(_admin, "Distributeur El-Bahdja", openingBalanceCents: 0);
        _service.OpenCashSession(_admin, 100000);
        _service.CreatePurchaseInvoice(_admin, sup.Id, new List<(long, double, long)> { (prod.Id, 10, 12000) }, paidCents: 50000, payFromCashRegister: true);
        _service.CreateSale(_admin, new List<PosService.SaleLineInput> { new() { ProductId = prod.Id, Qty = 3, IsPack = false } }, 50000);
        _service.CreateExpense(_admin, "electricity", 12000, "Sonelgaz", FormatHelper.TodayIso(), deductFromCash: true);

        var reports = _service.GetReports("2000-01-01", "2099-12-31");
        string xlsxPath = Path.Combine(_tempDir, "full_report.xlsx");

        ExcelExportService.ExportReportsWorkbook(xlsxPath, reports, AppLanguage.Fr, TranslationService.GetBundle(AppLanguage.Fr));
        Assert.True(File.Exists(xlsxPath));

        using var wb = new XLWorkbook(xlsxPath);
        Assert.Equal(6, wb.Worksheets.Count);
        Assert.True(wb.Worksheets.Contains("Sales_And_Profit"));
        Assert.True(wb.Worksheets.Contains("Inventory"));
        Assert.True(wb.Worksheets.Contains("Purchases"));
        Assert.True(wb.Worksheets.Contains("Supplier_Payments"));
        Assert.True(wb.Worksheets.Contains("Expenses"));
        Assert.True(wb.Worksheets.Contains("Cash_Sessions"));
        Assert.Equal("Jus d'orange 1L", wb.Worksheet("Sales_And_Profit").Cell(2, 1).GetString());
    }

    [Fact]
    public async Task UpdateService_ManifestCheckAndSha256Verification_DetectUpdatesAndRejectTampering()
    {
        Assert.True(UpdateService.CompareVersions("1.0.1", "1.0.0") > 0);
        Assert.True(UpdateService.CompareVersions("2.0.0", "1.9.9") > 0);
        Assert.Equal(0, UpdateService.CompareVersions("v1.0.0", "1.0.0"));
        Assert.True(UpdateService.IsInnoInstallerPackage("OmniPOS-Setup-win-x64-1.0.1.exe"));
        Assert.False(UpdateService.IsInnoInstallerPackage("OmniPOS.exe"));
        Assert.False(UpdateService.IsInnoInstallerPackage("OmniPOS-1.0.1.exe", "portable"));
        Assert.False(UpdateService.IsInnoInstallerPackage("OmniPOS-win-x64-1.0.1.zip", "zip"));

        string pkgPath = Path.Combine(_tempDir, "OmniPOS-Setup-win-x64-9.9.9.exe");
        await File.WriteAllBytesAsync(pkgPath, new byte[] { 1, 2, 3, 4, 5, 6, 7, 8 });
        string realSha = UpdateService.ComputeSha256(pkgPath);

        string manifestPath = Path.Combine(_tempDir, "update-manifest.json");
        var validManifest = new UpdateManifest
        {
            Version = "9.9.9",
            DownloadUrl = pkgPath,
            InstallerType = "inno",
            Sha256 = realSha,
            ReleaseNotesFr = "Améliorations de performance",
            ReleaseNotesAr = "تحسينات الأداء"
        };
        await File.WriteAllTextAsync(manifestPath, JsonSerializer.Serialize(validManifest));

        var check = await UpdateService.CheckForUpdatesAsync(manifestPath);
        Assert.True(check.UpdateAvailable);
        Assert.NotNull(check.Manifest);
        Assert.Equal("9.9.9", check.Manifest!.Version);

        string downloaded = await UpdateService.DownloadUpdatePackageAsync(check.Manifest);
        Assert.True(File.Exists(downloaded));
        Assert.Equal(realSha, UpdateService.ComputeSha256(downloaded));

        var tampered = new UpdateManifest
        {
            Version = "9.9.9",
            DownloadUrl = pkgPath,
            InstallerType = "inno",
            Sha256 = "0000000000000000000000000000000000000000000000000000000000000000"
        };
        await Assert.ThrowsAsync<InvalidOperationException>(() => UpdateService.DownloadUpdatePackageAsync(tampered));
    }

    [Fact]
    public void TourService_AndMainViewModelTourRunner_FilterByRoleAndAdvanceSteps()
    {
        var cashierSteps = TourService.GetStepsForUser(
            TourService.AllTours.First(t => t.Id == "products"),
            p => SecurityHelper.HasPermission(UserRole.Cashier, p));
        // Cashier lacks products.manage so CSV import step is excluded
        Assert.Single(cashierSteps);

        TourService.ResetProgress();
        _main.StartTour("pos");
        Assert.True(_main.IsTourOpen);
        Assert.Equal(NavPage.Pos, _main.CurrentPage);
        Assert.False(_main.HasPrevTourStep);
        Assert.True(_main.HasNextTourStep);

        _main.NextTourStepCommand.Execute(null);
        Assert.True(_main.HasPrevTourStep);
        while (_main.IsTourOpen)
        {
            _main.NextTourStepCommand.Execute(null);
        }
        Assert.False(_main.IsTourOpen);
        Assert.Contains("pos", TourService.LoadCompletedTourIds());
        TourService.ResetProgress();
    }

    [Fact]
    public void PosInvoicesReturnsAndReportsViewModels_WorkThroughFakeDialogService()
    {
        var cat = _service.CreateCategory(_admin, "Laiterie", "ألبان");
        var sup = _service.CreateSupplier(_admin, "Laiterie Centrale", openingBalanceCents: 25000);
        var prod = _service.CreateProduct(_admin, new ProductInput
        {
            NameFr = "Yaourt Fraise",
            NameAr = "ياغورت فراولة",
            CategoryId = cat.Id,
            UnitBarcode = "613000100001",
            PurchasePriceCents = 2500,
            UnitSellingPriceCents = 3500,
            InitialStockQty = 30
        });

        // Open cash drawer via CashRegisterViewModel
        _main.NavigateTo(NavPage.CashRegister);
        var cashVm = Assert.IsType<CashRegisterViewModel>(_main.CurrentPageViewModel);
        cashVm.OpeningCashInput = "1000";
        cashVm.OpenSessionCommand.Execute(null);
        Assert.True(cashVm.HasActiveSession);

        // Scan and checkout with thermal receipt via PosViewModel
        _main.NavigateTo(NavPage.Pos);
        var posVm = Assert.IsType<PosViewModel>(_main.CurrentPageViewModel);
        posVm.ClearCartCommand.Execute(null);
        posVm.BarcodeInput = "613000100001";
        posVm.ScanBarcodeCommand.Execute(null);
        Assert.Single(posVm.Cart);

        // Hold and resume queue
        int beforeHeldCount = posVm.WaitingQueueCount;
        posVm.HoldLabelInput = "Client 1";
        posVm.HoldCurrentCartCommand.Execute(null);
        Assert.Empty(posVm.Cart);
        Assert.Equal(beforeHeldCount + 1, posVm.WaitingQueueCount);
        posVm.ResumeHeldCommand.Execute(posVm.HeldInvoices.Last().Id);
        Assert.Single(posVm.Cart);

        posVm.OpenCheckoutCommand.Execute(null);
        posVm.AmountReceivedInput = "100";
        Assert.True(posVm.CanSubmitSale);
        posVm.CompleteSaleWithPrintCommand.Execute(null);

        Assert.Equal(1, _dialogs.ThermalReceiptCalls);
        Assert.NotNull(_dialogs.LastReceiptSale);
        Assert.Equal(10000, _dialogs.LastReceiptSale!.AmountReceivedCents);
        Assert.Equal(6500, _dialogs.LastReceiptSale.ChangeCents);

        // InvoicesViewModel reprint
        _main.NavigateTo(NavPage.Invoices);
        var invVm = Assert.IsType<InvoicesViewModel>(_main.CurrentPageViewModel);
        Assert.Single(invVm.Sales);
        invVm.PrintSelectedCommand.Execute(null);
        Assert.Equal(2, _dialogs.ThermalReceiptCalls);

        // ReturnsViewModel submit + print
        _main.NavigateTo(NavPage.Returns);
        var retVm = Assert.IsType<ReturnsViewModel>(_main.CurrentPageViewModel);
        retVm.SelectedProduct = prod;
        retVm.QtyInput = "1";
        retVm.Condition = "sellable";
        retVm.AddLineCommand.Execute(null);
        retVm.SubmitReturnCommand.Execute(null);
        Assert.Equal(3, _dialogs.ThermalReceiptCalls);
        Assert.NotNull(_dialogs.LastReceiptReturn);

        // ReportsViewModel filters & Excel export
        _main.NavigateTo(NavPage.Reports);
        var repVm = Assert.IsType<ReportsViewModel>(_main.CurrentPageViewModel);
        repVm.SelectedCategoryId = cat.Id;
        repVm.SelectedSupplierId = sup.Id;
        Assert.Equal(25000, repVm.TotalSupplierDebtCents);
        Assert.NotEmpty(repVm.CashSessions);
        repVm.OpenSessionDetailsCommand.Execute(repVm.CashSessions[0]);
        Assert.True(repVm.IsSessionModalOpen);
        repVm.CloseSessionDetailsCommand.Execute(null);

        string exportXlsx = Path.Combine(_tempDir, "vm_export.xlsx");
        _dialogs.NextSaveFileResult = exportXlsx;
        repVm.ExportExcelCommand.Execute(null);
        Assert.True(File.Exists(exportXlsx));
    }

    [Fact]
    public async Task UsersAndSettingsViewModels_ManagePermissionsAndUpdates()
    {
        _main.NavigateTo(NavPage.Users);
        var usersVm = Assert.IsType<UsersViewModel>(_main.CurrentPageViewModel);
        Assert.Equal(25, usersVm.PermissionMatrix.Count);
        Assert.All(usersVm.PermissionMatrix, r => Assert.True(r.AdminAllowed));
        var posPerm = usersVm.PermissionMatrix.First(r => r.PermissionKey == PermissionKeys.PosSell);
        Assert.True(posPerm.CashierAllowed);
        var settingsPerm = usersVm.PermissionMatrix.First(r => r.PermissionKey == PermissionKeys.SettingsManage);
        Assert.False(settingsPerm.CashierAllowed);

        usersVm.OpenNewUserCommand.Execute(null);
        usersVm.FormUsername = "magasinier1";
        usersVm.FormFullName = "Chef Depot";
        usersVm.FormPassword = "PassWord99!";
        usersVm.FormRole = UserRole.InventoryManager;
        usersVm.SaveUserCommand.Execute(null);
        Assert.Contains(usersVm.Users, u => u.Username == "magasinier1");

        // Settings update manifest & reset confirm guard
        _main.NavigateTo(NavPage.Settings);
        var setVm = Assert.IsType<SettingsViewModel>(_main.CurrentPageViewModel);

        string manifestPath = Path.Combine(_tempDir, "manifest.json");
        await File.WriteAllTextAsync(manifestPath, JsonSerializer.Serialize(new UpdateManifest
        {
            Version = "2.5.0",
            DownloadUrl = Path.Combine(_tempDir, "setup.exe"),
            ReleaseNotesFr = "Nouveautés v2.5"
        }));

        setVm.UpdateManifestUrl = manifestPath;
        await setVm.CheckForUpdatesAsync();
        Assert.True(setVm.HasAvailableUpdate);
        Assert.Equal("2.5.0", setVm.AvailableUpdateVersion);
        Assert.Equal(manifestPath, _service.GetSettings().UpdateManifestUrl);

        // Declining confirm must prevent stock reset
        _service.CreateProduct(_admin, new ProductInput { NameFr = "Article X", UnitSellingPriceCents = 1000, InitialStockQty = 5 });
        _dialogs.NextConfirmResult = false;
        setVm.ResetAllStockCommand.Execute(null);
        Assert.Equal(1, _dialogs.ConfirmCalls);
        Assert.Equal(5, _service.ListProducts()[0].StockQty);

        _dialogs.NextConfirmResult = true;
        setVm.ResetAllStockCommand.Execute(null);
        Assert.Equal(0, _service.ListProducts()[0].StockQty);
    }
}
