using System;
using System.Collections.ObjectModel;
using System.Linq;
using OmniPOS.Wpf.Core;
using OmniPOS.Wpf.Models;

namespace OmniPOS.Wpf.ViewModels;

public sealed class DashboardViewModel : ObservableObject
{
    private readonly MainViewModel _main;

    private string _mode = "today"; // today | session | range
    public string Mode
    {
        get => _mode;
        set
        {
            if (SetProperty(ref _mode, value))
            {
                OnPropertyChanged(nameof(IsTodayMode));
                OnPropertyChanged(nameof(IsSessionMode));
                OnPropertyChanged(nameof(IsRangeMode));
                Load();
            }
        }
    }

    public bool IsTodayMode => Mode == "today";
    public bool IsSessionMode => Mode == "session";
    public bool IsRangeMode => Mode == "range";

    private string _startDate = FormatHelper.TodayIso();
    public string StartDate
    {
        get => _startDate;
        set => SetProperty(ref _startDate, value);
    }

    private string _endDate = FormatHelper.TodayIso();
    public string EndDate
    {
        get => _endDate;
        set => SetProperty(ref _endDate, value);
    }

    private DashboardMetrics _metrics = new();
    public DashboardMetrics Metrics
    {
        get => _metrics;
        private set
        {
            if (SetProperty(ref _metrics, value))
            {
                OnPropertyChanged(nameof(Kpis));
                OnPropertyChanged(nameof(HasActiveSession));
                OnPropertyChanged(nameof(ExpectedDrawerCashCents));
                OnPropertyChanged(nameof(DailyMaxCents));
                OnPropertyChanged(nameof(MonthlyMaxCents));
            }
        }
    }

    public DashboardKpis Kpis => Metrics.Kpis;
    public bool HasActiveSession => Metrics.ActiveCashSession != null;
    public long ExpectedDrawerCashCents => Metrics.ActiveCashSession == null ? 0 : Services.PosService.ComputeExpectedCash(Metrics.ActiveCashSession);
    public long DailyMaxCents => Math.Max(1, DailyChart.Count == 0 ? 1 : DailyChart.Max(x => x.SalesCents));
    public long MonthlyMaxCents => Math.Max(1, MonthlyChart.Count == 0 ? 1 : MonthlyChart.Max(x => x.SalesCents));

    public ObservableCollection<DailySalesPoint> DailyChart { get; } = new();
    public ObservableCollection<MonthlySalesPoint> MonthlyChart { get; } = new();
    public ObservableCollection<BestSellingItem> BestSelling { get; } = new();
    public ObservableCollection<SaleInvoice> RecentSales { get; } = new();
    public ObservableCollection<LowStockAlertItem> LowStockProducts { get; } = new();
    public ObservableCollection<ExpiringAlertItem> ExpiringProducts { get; } = new();

    public RelayCommand SetTodayCommand { get; }
    public RelayCommand SetSessionCommand { get; }
    public RelayCommand SetWeekCommand { get; }
    public RelayCommand SetMonthCommand { get; }
    public RelayCommand ApplyRangeCommand { get; }
    public RelayCommand GoToCashRegisterCommand { get; }
    public RelayCommand RefreshCommand { get; }

    public DashboardViewModel(MainViewModel main)
    {
        _main = main;
        SetTodayCommand = new RelayCommand(() => Mode = "today");
        SetSessionCommand = new RelayCommand(() => Mode = "session");
        SetWeekCommand = new RelayCommand(() =>
        {
            StartDate = DateTime.UtcNow.AddDays(-6).ToString("yyyy-MM-dd");
            EndDate = FormatHelper.TodayIso();
            Mode = "range";
        });
        SetMonthCommand = new RelayCommand(() =>
        {
            var now = DateTime.UtcNow;
            StartDate = new DateTime(now.Year, now.Month, 1).ToString("yyyy-MM-dd");
            EndDate = FormatHelper.TodayIso();
            Mode = "range";
        });
        ApplyRangeCommand = new RelayCommand(() =>
        {
            if (Mode == "range") Load();
            else Mode = "range";
        });
        GoToCashRegisterCommand = new RelayCommand(() => _main.NavigateTo(NavPage.CashRegister));
        RefreshCommand = new RelayCommand(Load);

        Load();
    }

    public void Load()
    {
        var data = _main.Service.GetDashboardMetrics(StartDate, EndDate, Mode);
        DailyChart.Clear();
        foreach (var d in data.DailyChart) DailyChart.Add(d);

        MonthlyChart.Clear();
        foreach (var m in data.MonthlyChart) MonthlyChart.Add(m);

        BestSelling.Clear();
        foreach (var b in data.BestSelling) BestSelling.Add(b);

        RecentSales.Clear();
        foreach (var s in data.RecentSales) RecentSales.Add(s);

        LowStockProducts.Clear();
        foreach (var l in data.LowStockProducts) LowStockProducts.Add(l);

        ExpiringProducts.Clear();
        foreach (var e in data.ExpiringProducts) ExpiringProducts.Add(e);

        Metrics = data;
        _main.RefreshCashSession();
    }
}
