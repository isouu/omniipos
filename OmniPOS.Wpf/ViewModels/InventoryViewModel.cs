using System;
using System.Collections.ObjectModel;
using OmniPOS.Wpf.Core;
using OmniPOS.Wpf.Localization;
using OmniPOS.Wpf.Models;

namespace OmniPOS.Wpf.ViewModels;

public sealed class InventoryViewModel : ObservableObject
{
    private readonly MainViewModel _main;

    public bool CanAdjust => _main.HasPerm(PermissionKeys.InventoryAdjust);

    private string _searchTerm = string.Empty;
    public string SearchTerm
    {
        get => _searchTerm;
        set
        {
            if (SetProperty(ref _searchTerm, value))
            {
                StockPage = 1;
                LoadStock();
            }
        }
    }

    private bool _alertsOnly;
    public bool AlertsOnly
    {
        get => _alertsOnly;
        set
        {
            if (SetProperty(ref _alertsOnly, value))
            {
                StockPage = 1;
                LoadStock();
            }
        }
    }

    private InventoryStockSummary _summary = new();
    public InventoryStockSummary Summary
    {
        get => _summary;
        private set => SetProperty(ref _summary, value);
    }

    private int _stockPage = 1;
    public int StockPage
    {
        get => _stockPage;
        private set { if (SetProperty(ref _stockPage, value)) OnPropertyChanged(nameof(StockPageDisplay)); }
    }

    private int _stockTotalPages = 1;
    public int StockTotalPages
    {
        get => _stockTotalPages;
        private set { if (SetProperty(ref _stockTotalPages, value)) OnPropertyChanged(nameof(StockPageDisplay)); }
    }

    public string StockPageDisplay => $"{StockPage} / {StockTotalPages}";

    private string _movementSearch = string.Empty;
    public string MovementSearch
    {
        get => _movementSearch;
        set
        {
            if (SetProperty(ref _movementSearch, value))
            {
                MovementPage = 1;
                LoadMovements();
            }
        }
    }

    private int _movementPage = 1;
    public int MovementPage
    {
        get => _movementPage;
        private set { if (SetProperty(ref _movementPage, value)) OnPropertyChanged(nameof(MovementPageDisplay)); }
    }

    private int _movementTotalPages = 1;
    public int MovementTotalPages
    {
        get => _movementTotalPages;
        private set { if (SetProperty(ref _movementTotalPages, value)) OnPropertyChanged(nameof(MovementPageDisplay)); }
    }

    public string MovementPageDisplay => $"{MovementPage} / {MovementTotalPages}";

    // Adjustment Modal State
    private bool _isAdjustModalOpen;
    public bool IsAdjustModalOpen
    {
        get => _isAdjustModalOpen;
        set => SetProperty(ref _isAdjustModalOpen, value);
    }

    private InventoryStockItem? _adjustTarget;
    public InventoryStockItem? AdjustTarget
    {
        get => _adjustTarget;
        private set => SetProperty(ref _adjustTarget, value);
    }

    private string _movementType = "addition";
    public string MovementType
    {
        get => _movementType;
        set => SetProperty(ref _movementType, value);
    }

    private string _adjustQtyInput = "1";
    public string AdjustQtyInput
    {
        get => _adjustQtyInput;
        set => SetProperty(ref _adjustQtyInput, value);
    }

    private string _adjustNotes = string.Empty;
    public string AdjustNotes
    {
        get => _adjustNotes;
        set => SetProperty(ref _adjustNotes, value);
    }

    public ObservableCollection<InventoryStockItem> StockItems { get; } = new();
    public ObservableCollection<StockMovement> Movements { get; } = new();

    public RelayCommand RefreshCommand { get; }
    public RelayCommand PrevStockPageCommand { get; }
    public RelayCommand NextStockPageCommand { get; }
    public RelayCommand PrevMovPageCommand { get; }
    public RelayCommand NextMovPageCommand { get; }
    public RelayCommand<InventoryStockItem> OpenAdjustCommand { get; }
    public RelayCommand CloseAdjustCommand { get; }
    public RelayCommand SubmitAdjustCommand { get; }

    public InventoryViewModel(MainViewModel main)
    {
        _main = main;
        RefreshCommand = new RelayCommand(() => { LoadStock(); LoadMovements(); });
        PrevStockPageCommand = new RelayCommand(() => { if (StockPage > 1) { StockPage--; LoadStock(); } });
        NextStockPageCommand = new RelayCommand(() => { if (StockPage < StockTotalPages) { StockPage++; LoadStock(); } });
        PrevMovPageCommand = new RelayCommand(() => { if (MovementPage > 1) { MovementPage--; LoadMovements(); } });
        NextMovPageCommand = new RelayCommand(() => { if (MovementPage < MovementTotalPages) { MovementPage++; LoadMovements(); } });
        OpenAdjustCommand = new RelayCommand<InventoryStockItem>(OpenAdjust);
        CloseAdjustCommand = new RelayCommand(() => IsAdjustModalOpen = false);
        SubmitAdjustCommand = new RelayCommand(SubmitAdjust);

        LoadStock();
        LoadMovements();
    }

    public void LoadStock()
    {
        var page = _main.Service.ListInventoryStock(SearchTerm, AlertsOnly, StockPage, 50);
        Summary = page.Summary;
        StockPage = page.Page;
        StockTotalPages = page.TotalPages;
        StockItems.Clear();
        foreach (var item in page.Items) StockItems.Add(item);
    }

    public void LoadMovements()
    {
        var page = _main.Service.ListStockMovementsPage(null, MovementSearch, MovementPage, 50);
        MovementPage = page.Page;
        MovementTotalPages = page.TotalPages;
        Movements.Clear();
        foreach (var m in page.Items) Movements.Add(m);
    }

    private void OpenAdjust(InventoryStockItem? item)
    {
        if (item == null || !CanAdjust) return;
        AdjustTarget = item;
        MovementType = "addition";
        AdjustQtyInput = "1";
        AdjustNotes = string.Empty;
        IsAdjustModalOpen = true;
    }

    private void SubmitAdjust()
    {
        if (_main.CurrentUser == null || AdjustTarget == null) return;
        if (!FormatHelper.TryParseDouble(AdjustQtyInput, out double qty))
        {
            _main.ShowToast(TranslationService.Instance.IsArabic ? "قيمة كمية غير صالحة" : "Quantité invalide", isError: true);
            return;
        }
        try
        {
            _main.Service.AdjustStock(_main.CurrentUser, AdjustTarget.Id, MovementType, qty, AdjustNotes);
            IsAdjustModalOpen = false;
            LoadStock();
            LoadMovements();
            _main.ShowToast(TranslationService.Instance.T.SaveBtn);
        }
        catch (Exception ex)
        {
            _main.ShowToast(ex.Message, isError: true);
        }
    }
}
