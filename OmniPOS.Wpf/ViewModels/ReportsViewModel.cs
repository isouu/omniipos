using System;
using System.Collections.ObjectModel;
using System.Linq;
using OmniPOS.Wpf.Core;
using OmniPOS.Wpf.Localization;
using OmniPOS.Wpf.Models;
using OmniPOS.Wpf.Services;

namespace OmniPOS.Wpf.ViewModels;

public sealed class FilterOption
{
    public long? Id { get; init; }
    public string Label { get; init; } = string.Empty;
}

public sealed class ReportsViewModel : ObservableObject
{
    private readonly MainViewModel _main;
    public bool CanExport => _main.HasPerm(PermissionKeys.ReportsExport);

    private string _startDate = new DateTime(DateTime.UtcNow.Year, DateTime.UtcNow.Month, 1).ToString("yyyy-MM-dd");
    public string StartDate { get => _startDate; set => SetProperty(ref _startDate, value); }

    private string _endDate = FormatHelper.TodayIso();
    public string EndDate { get => _endDate; set => SetProperty(ref _endDate, value); }

    private long? _selectedCategoryId;
    public long? SelectedCategoryId
    {
        get => _selectedCategoryId;
        set
        {
            if (SetProperty(ref _selectedCategoryId, value)) Load();
        }
    }

    private long? _selectedSupplierId;
    public long? SelectedSupplierId
    {
        get => _selectedSupplierId;
        set
        {
            if (SetProperty(ref _selectedSupplierId, value)) Load();
        }
    }

    private int _activeTab;
    public int ActiveTab { get => _activeTab; set => SetProperty(ref _activeTab, value); }

    private ReportsBundle _bundle = new();
    public ReportsBundle Bundle
    {
        get => _bundle;
        private set
        {
            if (SetProperty(ref _bundle, value))
            {
                OnPropertyChanged(nameof(Summary));
                OnPropertyChanged(nameof(TotalSupplierDebtCents));
                OnPropertyChanged(nameof(SessionsCount));
            }
        }
    }

    public DashboardKpis Summary => Bundle.Summary;
    public long TotalSupplierDebtCents => Bundle.SupplierBalances.Sum(s => s.CurrentBalanceCents);
    public int SessionsCount => Bundle.CashSessions.Count;

    private CashSessionReport? _selectedSession;
    public CashSessionReport? SelectedSession
    {
        get => _selectedSession;
        private set
        {
            if (SetProperty(ref _selectedSession, value))
            {
                OnPropertyChanged(nameof(IsSessionModalOpen));
            }
        }
    }
    public bool IsSessionModalOpen => SelectedSession != null;

    public ObservableCollection<FilterOption> CategoryOptions { get; } = new();
    public ObservableCollection<FilterOption> SupplierOptions { get; } = new();
    public ObservableCollection<SalesByProductRow> SalesByProduct { get; } = new();
    public ObservableCollection<SalesByCategoryRow> SalesByCategory { get; } = new();
    public ObservableCollection<SalesByCashierRow> SalesByCashier { get; } = new();
    public ObservableCollection<InventoryValuationRow> InventoryValuation { get; } = new();
    public ObservableCollection<PurchaseInvoice> PurchasesReport { get; } = new();
    public ObservableCollection<SupplierPayment> SupplierPaymentsReport { get; } = new();
    public ObservableCollection<Supplier> SupplierBalances { get; } = new();
    public ObservableCollection<Expense> ExpensesReport { get; } = new();
    public ObservableCollection<ExpenseCategorySummaryRow> ExpensesByCategory { get; } = new();
    public ObservableCollection<CashSessionReport> CashSessions { get; } = new();

    public RelayCommand ApplyFilterCommand { get; }
    public RelayCommand ClearFiltersCommand { get; }
    public RelayCommand ExportExcelCommand { get; }
    public RelayCommand<CashSessionReport> OpenSessionDetailsCommand { get; }
    public RelayCommand CloseSessionDetailsCommand { get; }

    public ReportsViewModel(MainViewModel main)
    {
        _main = main;
        ApplyFilterCommand = new RelayCommand(Load);
        ClearFiltersCommand = new RelayCommand(ClearFilters);
        ExportExcelCommand = new RelayCommand(ExportWorkbookToExcel);
        OpenSessionDetailsCommand = new RelayCommand<CashSessionReport>(s => SelectedSession = s);
        CloseSessionDetailsCommand = new RelayCommand(() => SelectedSession = null);

        TranslationService.Instance.PropertyChanged += (_, e) =>
        {
            if (e.PropertyName == nameof(TranslationService.T)) RefreshFilterOptions();
        };

        RefreshFilterOptions();
        Load();
    }

    private void RefreshFilterOptions()
    {
        var t = TranslationService.Instance.T;
        bool isAr = TranslationService.Instance.IsArabic;

        CategoryOptions.Clear();
        CategoryOptions.Add(new FilterOption { Id = null, Label = t.RepAllCategories });
        foreach (var c in _main.Service.ListCategories())
        {
            CategoryOptions.Add(new FilterOption
            {
                Id = c.Id,
                Label = isAr && !string.IsNullOrWhiteSpace(c.NameAr) ? c.NameAr : c.NameFr
            });
        }

        SupplierOptions.Clear();
        SupplierOptions.Add(new FilterOption { Id = null, Label = t.RepAllSuppliers });
        foreach (var s in _main.Service.ListSuppliers())
        {
            SupplierOptions.Add(new FilterOption { Id = s.Id, Label = s.Name });
        }
    }

    private void ClearFilters()
    {
        StartDate = new DateTime(DateTime.UtcNow.Year, DateTime.UtcNow.Month, 1).ToString("yyyy-MM-dd");
        EndDate = FormatHelper.TodayIso();
        _selectedCategoryId = null;
        _selectedSupplierId = null;
        OnPropertyChanged(nameof(SelectedCategoryId));
        OnPropertyChanged(nameof(SelectedSupplierId));
        Load();
    }

    public void Load()
    {
        var data = _main.Service.GetReports(StartDate, EndDate, SelectedCategoryId, null, SelectedSupplierId, null);

        SalesByProduct.Clear();
        foreach (var r in data.SalesByProduct) SalesByProduct.Add(r);

        SalesByCategory.Clear();
        foreach (var r in data.SalesByCategory) SalesByCategory.Add(r);

        SalesByCashier.Clear();
        foreach (var r in data.SalesByCashier) SalesByCashier.Add(r);

        InventoryValuation.Clear();
        foreach (var r in data.InventoryValuation) InventoryValuation.Add(r);

        PurchasesReport.Clear();
        foreach (var r in data.PurchasesReport) PurchasesReport.Add(r);

        SupplierPaymentsReport.Clear();
        foreach (var r in data.SupplierPaymentsReport) SupplierPaymentsReport.Add(r);

        SupplierBalances.Clear();
        foreach (var r in data.SupplierBalances) SupplierBalances.Add(r);

        ExpensesReport.Clear();
        foreach (var r in data.ExpensesReport) ExpensesReport.Add(r);

        ExpensesByCategory.Clear();
        foreach (var r in data.ExpensesByCategory) ExpensesByCategory.Add(r);

        CashSessions.Clear();
        foreach (var r in data.CashSessions) CashSessions.Add(r);

        Bundle = data;
    }

    private void ExportWorkbookToExcel()
    {
        if (!CanExport) return;
        string? file = _main.Dialogs.SaveFile(
            $"omnipos_reports_{FormatHelper.TodayIso()}.xlsx",
            "Excel Workbook (*.xlsx)|*.xlsx");
        if (string.IsNullOrWhiteSpace(file)) return;

        var t = TranslationService.Instance.T;
        try
        {
            ExcelExportService.ExportReportsWorkbook(file, Bundle, TranslationService.Instance.CurrentLanguage, t);
            _main.ShowToast(t.ExportExcel);
        }
        catch (Exception ex)
        {
            _main.ShowToast(ex.Message, isError: true);
        }
    }
}
