using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using OmniPOS.Wpf.Core;
using OmniPOS.Wpf.Localization;
using OmniPOS.Wpf.Models;
using OmniPOS.Wpf.Services;

namespace OmniPOS.Wpf.ViewModels;

public sealed class CartLineViewModel : ObservableObject
{
    public string Key { get; }
    public Product Product { get; }
    public bool IsPack { get; }
    public string? BarcodeScanned { get; }

    private double _qty;
    public double Qty
    {
        get => _qty;
        set
        {
            double clean = FormatHelper.RoundQty(value);
            if (SetProperty(ref _qty, clean))
            {
                Recalculate();
            }
        }
    }

    private long _lineTotalCents;
    public long LineTotalCents
    {
        get => _lineTotalCents;
        private set => SetProperty(ref _lineTotalCents, value);
    }

    private string _tierDetail = string.Empty;
    public string TierDetail
    {
        get => _tierDetail;
        private set => SetProperty(ref _tierDetail, value);
    }

    public string DisplayName => TranslationService.Instance.CurrentLanguage == AppLanguage.Ar && !string.IsNullOrWhiteSpace(Product.NameAr)
        ? Product.NameAr
        : Product.NameFr;

    public string UnitOrPackBadge
    {
        get
        {
            var t = TranslationService.Instance.T;
            return IsPack ? $"{t.PosPackBadge} ×{Product.UnitsPerPack}" : t.PosUnitBadge;
        }
    }

    public long DisplayUnitPriceCents => IsPack
        ? (Product.PackSellingPriceCents ?? Product.UnitSellingPriceCents * Math.Max(1, Product.UnitsPerPack))
        : Product.UnitSellingPriceCents;

    public CartLineViewModel(string key, Product product, bool isPack, double qty, string? barcodeScanned)
    {
        Key = key;
        Product = product;
        IsPack = isPack;
        BarcodeScanned = barcodeScanned;
        _qty = FormatHelper.RoundQty(qty);
        Recalculate();
    }

    public void Recalculate()
    {
        var t = TranslationService.Instance.T;
        var lang = TranslationService.Instance.CurrentLanguage;
        if (IsPack)
        {
            int upp = Math.Max(1, Product.UnitsPerPack);
            long packPrice = Product.PackSellingPriceCents ?? (Product.UnitSellingPriceCents * upp);
            LineTotalCents = (long)Math.Round(_qty * packPrice, MidpointRounding.AwayFromZero);
            TierDetail = $"{FormatHelper.FormatQty(_qty)} {t.PosPackBadge} ({FormatHelper.FormatQty(_qty * upp)} {t.PosUnitBadge})";
        }
        else
        {
            var p = PosCartLogic.CalculateTieredLinePricing(Product, _qty);
            LineTotalCents = p.LineTotalCents;
            TierDetail = p.HasPackPricing
                ? $"{p.PacksCount} {t.PosPackBadge} × {FormatHelper.FormatDzd(p.PackPriceCents, lang)}" +
                  (p.RemainderUnits > 0 ? $" + {FormatHelper.FormatQty(p.RemainderUnits)} × {FormatHelper.FormatDzd(p.UnitPriceCents, lang)}" : "")
                : $"{FormatHelper.FormatQty(_qty)} × {FormatHelper.FormatDzd(p.UnitPriceCents, lang)}";
        }
        OnPropertyChanged(nameof(DisplayName));
        OnPropertyChanged(nameof(UnitOrPackBadge));
        OnPropertyChanged(nameof(DisplayUnitPriceCents));
    }

    public PosCartLine ToCartLine() => new()
    {
        Key = Key,
        Product = PosCartLogic.CloneProduct(Product),
        IsPack = IsPack,
        Qty = Qty,
        UnitPriceCents = Product.UnitSellingPriceCents,
        BarcodeScanned = BarcodeScanned,
    };
}

public sealed class HeldInvoiceItemViewModel
{
    public HeldInvoice Model { get; }
    public string Id => Model.Id;
    public int TicketNumber => Model.TicketNumber;
    public string Label => string.IsNullOrWhiteSpace(Model.Label)
        ? $"{TranslationService.Instance.T.PosInvoiceTicket} #{Model.TicketNumber}"
        : $"#{Model.TicketNumber} — {Model.Label}";
    public string Summary { get; }

    public HeldInvoiceItemViewModel(HeldInvoice model)
    {
        Model = model;
        var (lines, units, totalCents) = PosCartLogic.SummarizeHeldInvoice(model);
        var lang = TranslationService.Instance.CurrentLanguage;
        var t = TranslationService.Instance.T;
        Summary = $"{lines} {t.PosArticlesCount} · {FormatHelper.FormatQty(units)} · {FormatHelper.FormatDzd(totalCents, lang)}";
    }
}

public sealed class PosViewModel : ObservableObject
{
    private readonly MainViewModel _main;
    private List<Product> _allActiveProducts = new();
    private List<Product> _filteredProducts = new();
    private List<HeldInvoice> _heldInvoicesRaw = new();
    private const int PageSize = 20;

    public bool HasOpenSession => _main.HasOpenCashSession;

    private string _barcodeInput = string.Empty;
    public string BarcodeInput
    {
        get => _barcodeInput;
        set
        {
            if (SetProperty(ref _barcodeInput, value))
            {
                CurrentPage = 1;
                ApplyFilterAndPagination();
            }
        }
    }

    private long? _selectedCategoryId;
    public long? SelectedCategoryId
    {
        get => _selectedCategoryId;
        set
        {
            if (SetProperty(ref _selectedCategoryId, value))
            {
                CurrentPage = 1;
                ApplyFilterAndPagination();
            }
        }
    }

    private bool _favoritesOnly;
    public bool FavoritesOnly
    {
        get => _favoritesOnly;
        set
        {
            if (SetProperty(ref _favoritesOnly, value))
            {
                CurrentPage = 1;
                ApplyFilterAndPagination();
            }
        }
    }

    private bool _noBarcodeOnly;
    public bool NoBarcodeOnly
    {
        get => _noBarcodeOnly;
        set
        {
            if (SetProperty(ref _noBarcodeOnly, value))
            {
                CurrentPage = 1;
                ApplyFilterAndPagination();
            }
        }
    }

    private string _sortOrder = "alpha";
    public string SortOrder
    {
        get => _sortOrder;
        set
        {
            if (SetProperty(ref _sortOrder, value))
            {
                ApplyFilterAndPagination();
            }
        }
    }

    private int _currentPage = 1;
    public int CurrentPage
    {
        get => _currentPage;
        private set
        {
            if (SetProperty(ref _currentPage, value))
            {
                OnPropertyChanged(nameof(PageDisplay));
            }
        }
    }

    private int _totalPages = 1;
    public int TotalPages
    {
        get => _totalPages;
        private set
        {
            if (SetProperty(ref _totalPages, value))
            {
                OnPropertyChanged(nameof(PageDisplay));
            }
        }
    }

    public string PageDisplay => $"{CurrentPage} / {TotalPages}";

    private CartLineViewModel? _selectedCartLine;
    public CartLineViewModel? SelectedCartLine
    {
        get => _selectedCartLine;
        set
        {
            if (SetProperty(ref _selectedCartLine, value))
            {
                if (value != null)
                {
                    KeypadTarget = "qty";
                    _keypadQtyBuffer = string.Empty;
                }
            }
        }
    }

    private string _keypadTarget = "barcode"; // barcode | qty
    public string KeypadTarget
    {
        get => _keypadTarget;
        set
        {
            if (SetProperty(ref _keypadTarget, value))
            {
                OnPropertyChanged(nameof(IsKeypadBarcode));
                OnPropertyChanged(nameof(IsKeypadQty));
            }
        }
    }

    public bool IsKeypadBarcode => KeypadTarget == "barcode";
    public bool IsKeypadQty => KeypadTarget == "qty";
    private string _keypadQtyBuffer = string.Empty;

    public long CartTotalCents => Cart.Sum(l => l.LineTotalCents);
    public int CartItemsCount => Cart.Count;
    public double CartUnitsCount => FormatHelper.RoundQty(Cart.Sum(l => l.Qty));
    public int WaitingQueueCount => _heldInvoicesRaw.Count;

    // Checkout Modal State
    private bool _isCheckoutOpen;
    public bool IsCheckoutOpen
    {
        get => _isCheckoutOpen;
        set => SetProperty(ref _isCheckoutOpen, value);
    }

    private string _amountReceivedInput = string.Empty;
    public string AmountReceivedInput
    {
        get => _amountReceivedInput;
        set
        {
            if (SetProperty(ref _amountReceivedInput, value))
            {
                OnPropertyChanged(nameof(ChangeDueCents));
                OnPropertyChanged(nameof(CanSubmitSale));
            }
        }
    }

    public long AmountReceivedCents => FormatHelper.InputToCents(AmountReceivedInput);
    public long ChangeDueCents => AmountReceivedCents - CartTotalCents;
    public bool CanSubmitSale => Cart.Count > 0 && HasOpenSession && AmountReceivedCents >= CartTotalCents;

    // Queue Modal State
    private bool _isQueueOpen;
    public bool IsQueueOpen
    {
        get => _isQueueOpen;
        set => SetProperty(ref _isQueueOpen, value);
    }

    private string _holdLabelInput = string.Empty;
    public string HoldLabelInput
    {
        get => _holdLabelInput;
        set => SetProperty(ref _holdLabelInput, value);
    }

    public ObservableCollection<Category> Categories { get; } = new();
    public ObservableCollection<Product> CatalogProducts { get; } = new();
    public ObservableCollection<CartLineViewModel> Cart { get; } = new();
    public ObservableCollection<HeldInvoiceItemViewModel> HeldInvoices { get; } = new();

    public RelayCommand ScanBarcodeCommand { get; }
    public RelayCommand<Product> AddProductCommand { get; }
    public RelayCommand<CartLineViewModel> IncrementLineCommand { get; }
    public RelayCommand<CartLineViewModel> DecrementLineCommand { get; }
    public RelayCommand<CartLineViewModel> RemoveLineCommand { get; }
    public RelayCommand ClearCartCommand { get; }
    public RelayCommand<string> KeypadPressCommand { get; }
    public RelayCommand KeypadBackspaceCommand { get; }
    public RelayCommand KeypadClearCommand { get; }
    public RelayCommand KeypadEnterCommand { get; }
    public RelayCommand SetKeypadTargetBarcodeCommand { get; }
    public RelayCommand SetKeypadTargetQtyCommand { get; }
    public RelayCommand OpenCheckoutCommand { get; }
    public RelayCommand CloseCheckoutCommand { get; }
    public RelayCommand ExactAmountCommand { get; }
    public RelayCommand CompleteSaleWithoutPrintCommand { get; }
    public RelayCommand CompleteSaleWithPrintCommand { get; }
    public RelayCommand HoldCurrentCartCommand { get; }
    public RelayCommand OpenQueueCommand { get; }
    public RelayCommand CloseQueueCommand { get; }
    public RelayCommand<string> ResumeHeldCommand { get; }
    public RelayCommand<string> DeleteHeldCommand { get; }
    public RelayCommand PrevPageCommand { get; }
    public RelayCommand NextPageCommand { get; }
    public RelayCommand GoToCashRegisterCommand { get; }
    public RelayCommand<object?> SelectCategoryCommand { get; }

    public PosViewModel(MainViewModel main)
    {
        _main = main;

        ScanBarcodeCommand = new RelayCommand(HandleBarcodeSubmit);
        AddProductCommand = new RelayCommand<Product>(p => { if (p != null) AddProductToCart(p, isPack: false, null); });
        IncrementLineCommand = new RelayCommand<CartLineViewModel>(l => AdjustLineQty(l, 1));
        DecrementLineCommand = new RelayCommand<CartLineViewModel>(l => AdjustLineQty(l, -1));
        RemoveLineCommand = new RelayCommand<CartLineViewModel>(RemoveLine);
        ClearCartCommand = new RelayCommand(ClearCart);
        KeypadPressCommand = new RelayCommand<string>(HandleKeypadPress);
        KeypadBackspaceCommand = new RelayCommand(HandleKeypadBackspace);
        KeypadClearCommand = new RelayCommand(HandleKeypadClear);
        KeypadEnterCommand = new RelayCommand(HandleKeypadEnter);
        SetKeypadTargetBarcodeCommand = new RelayCommand(() => KeypadTarget = "barcode");
        SetKeypadTargetQtyCommand = new RelayCommand(() => KeypadTarget = "qty");
        OpenCheckoutCommand = new RelayCommand(OpenCheckoutModal);
        CloseCheckoutCommand = new RelayCommand(() => IsCheckoutOpen = false);
        ExactAmountCommand = new RelayCommand(() => AmountReceivedInput = FormatHelper.CentsToInput(CartTotalCents));
        CompleteSaleWithoutPrintCommand = new RelayCommand(() => CompleteSale(printReceipt: false));
        CompleteSaleWithPrintCommand = new RelayCommand(() => CompleteSale(printReceipt: true));
        HoldCurrentCartCommand = new RelayCommand(HoldCurrentCart);
        OpenQueueCommand = new RelayCommand(() => { RefreshQueueView(); IsQueueOpen = true; });
        CloseQueueCommand = new RelayCommand(() => IsQueueOpen = false);
        ResumeHeldCommand = new RelayCommand<string>(ResumeHeldInvoice);
        DeleteHeldCommand = new RelayCommand<string>(DeleteHeldInvoice);
        PrevPageCommand = new RelayCommand(() => { if (CurrentPage > 1) { CurrentPage--; ApplyFilterAndPagination(); } });
        NextPageCommand = new RelayCommand(() => { if (CurrentPage < TotalPages) { CurrentPage++; ApplyFilterAndPagination(); } });
        GoToCashRegisterCommand = new RelayCommand(() => _main.NavigateTo(NavPage.CashRegister));
        SelectCategoryCommand = new RelayCommand<object?>(param =>
        {
            SelectedCategoryId = param is long l ? l : null;
        });

        TranslationService.Instance.PropertyChanged += (_, e) =>
        {
            if (e.PropertyName == nameof(TranslationService.T))
            {
                foreach (var line in Cart) line.Recalculate();
                RefreshQueueView();
            }
        };

        LoadCatalogAndState();
    }

    public void LoadCatalogAndState()
    {
        Categories.Clear();
        foreach (var cat in _main.Service.ListCategories()) Categories.Add(cat);

        _allActiveProducts = _main.Service.ListProducts(includeInactive: false);

        long? uid = _main.CurrentUser?.Id;
        var savedCart = PosCartLogic.LoadActiveCart(uid);
        var reconciled = PosCartLogic.ReconcileCartWithProducts(savedCart, _allActiveProducts);

        Cart.Clear();
        foreach (var line in reconciled)
        {
            Cart.Add(new CartLineViewModel(line.Key, line.Product, line.IsPack, line.Qty, line.BarcodeScanned));
        }

        _heldInvoicesRaw = PosCartLogic.LoadHeldInvoices(uid);
        RefreshQueueView();
        NotifyCartChanged();
        ApplyFilterAndPagination();
    }

    private void ApplyFilterAndPagination()
    {
        IEnumerable<Product> q = _allActiveProducts;
        if (SelectedCategoryId.HasValue) q = q.Where(p => p.CategoryId == SelectedCategoryId.Value);
        if (FavoritesOnly) q = q.Where(p => p.IsFavorite);
        if (NoBarcodeOnly)
        {
            q = q.Where(p => string.IsNullOrWhiteSpace(p.UnitBarcode) &&
                             string.IsNullOrWhiteSpace(p.PackBarcode) &&
                             (p.ExtraBarcodes == null || p.ExtraBarcodes.Count == 0));
        }

        string term = (BarcodeInput ?? string.Empty).Trim();
        if (!string.IsNullOrEmpty(term))
        {
            q = q.Where(p =>
                p.NameFr.Contains(term, StringComparison.OrdinalIgnoreCase) ||
                p.NameAr.Contains(term, StringComparison.OrdinalIgnoreCase) ||
                (p.UnitBarcode != null && p.UnitBarcode.Contains(term, StringComparison.OrdinalIgnoreCase)) ||
                (p.PackBarcode != null && p.PackBarcode.Contains(term, StringComparison.OrdinalIgnoreCase)) ||
                (p.ExtraBarcodes != null && p.ExtraBarcodes.Any(b => b.Contains(term, StringComparison.OrdinalIgnoreCase))));
        }

        q = SortOrder switch
        {
            "price_asc" => q.OrderBy(p => p.UnitSellingPriceCents),
            "price_desc" => q.OrderByDescending(p => p.UnitSellingPriceCents),
            "stock_desc" => q.OrderByDescending(p => p.StockQty),
            _ => q.OrderBy(p => TranslationService.Instance.IsArabic ? p.NameAr : p.NameFr, StringComparer.CurrentCultureIgnoreCase),
        };

        _filteredProducts = q.ToList();
        TotalPages = Math.Max(1, (int)Math.Ceiling(_filteredProducts.Count / (double)PageSize));
        if (CurrentPage > TotalPages) CurrentPage = TotalPages;

        CatalogProducts.Clear();
        foreach (var p in _filteredProducts.Skip((CurrentPage - 1) * PageSize).Take(PageSize))
        {
            CatalogProducts.Add(p);
        }
    }

    public void HandleBarcodeSubmit()
    {
        string code = (BarcodeInput ?? string.Empty).Trim();
        if (string.IsNullOrEmpty(code)) return;

        var match = _main.Service.FindProductByBarcode(code);
        if (match != null)
        {
            AddProductToCart(match.Product, match.MatchedAs == "pack", code);
            BarcodeInput = string.Empty;
            return;
        }

        if (_filteredProducts.Count == 1)
        {
            AddProductToCart(_filteredProducts[0], false, null);
            BarcodeInput = string.Empty;
            return;
        }

        _main.ShowToast(TranslationService.Instance.T.PosBarcodeNotFound, isError: true);
    }

    public void AddProductToCart(Product product, bool isPack, string? barcodeScanned)
    {
        string key = $"{product.Id}:{(isPack ? "pack" : "unit")}";
        var existing = Cart.FirstOrDefault(l => l.Key == key);
        if (existing != null)
        {
            existing.Qty = FormatHelper.RoundQty(existing.Qty + 1);
            SelectedCartLine = existing;
        }
        else
        {
            var line = new CartLineViewModel(key, PosCartLogic.CloneProduct(product), isPack, 1, barcodeScanned);
            Cart.Add(line);
            SelectedCartLine = line;
        }
        PersistCartAndNotify();
    }

    private void AdjustLineQty(CartLineViewModel? line, double delta)
    {
        if (line == null) return;
        double next = FormatHelper.RoundQty(line.Qty + delta);
        if (next <= 0)
        {
            RemoveLine(line);
        }
        else
        {
            line.Qty = next;
            PersistCartAndNotify();
        }
    }

    public void UpdateLineQtyFromText(CartLineViewModel? line, string text)
    {
        if (line == null) return;
        if (FormatHelper.TryParseDouble(text, out double parsed))
        {
            if (parsed <= 0) RemoveLine(line);
            else
            {
                if (!line.Product.AllowDecimal || line.IsPack) parsed = Math.Max(1, Math.Round(parsed));
                line.Qty = parsed;
                PersistCartAndNotify();
            }
        }
    }

    private void RemoveLine(CartLineViewModel? line)
    {
        if (line == null) return;
        Cart.Remove(line);
        if (SelectedCartLine == line) SelectedCartLine = Cart.LastOrDefault();
        PersistCartAndNotify();
    }

    public void ClearCart()
    {
        Cart.Clear();
        SelectedCartLine = null;
        _keypadQtyBuffer = string.Empty;
        PersistCartAndNotify();
    }

    private void PersistCartAndNotify()
    {
        PosCartLogic.SaveActiveCart(_main.CurrentUser?.Id, Cart.Select(c => c.ToCartLine()).ToList());
        NotifyCartChanged();
    }

    private void NotifyCartChanged()
    {
        OnPropertyChanged(nameof(CartTotalCents));
        OnPropertyChanged(nameof(CartItemsCount));
        OnPropertyChanged(nameof(CartUnitsCount));
        OnPropertyChanged(nameof(ChangeDueCents));
        OnPropertyChanged(nameof(CanSubmitSale));
    }

    private void HandleKeypadPress(string? ch)
    {
        if (string.IsNullOrEmpty(ch)) return;
        if (IsKeypadBarcode)
        {
            BarcodeInput += ch;
        }
        else if (SelectedCartLine != null)
        {
            if (ch == "." && (!SelectedCartLine.Product.AllowDecimal || SelectedCartLine.IsPack)) return;
            if (ch == "." && _keypadQtyBuffer.Contains('.')) return;
            _keypadQtyBuffer += ch;
            if (FormatHelper.TryParseDouble(_keypadQtyBuffer, out double qty) && qty > 0)
            {
                SelectedCartLine.Qty = qty;
                PersistCartAndNotify();
            }
        }
    }

    private void HandleKeypadBackspace()
    {
        if (IsKeypadBarcode)
        {
            if (BarcodeInput.Length > 0) BarcodeInput = BarcodeInput[..^1];
        }
        else if (_keypadQtyBuffer.Length > 0)
        {
            _keypadQtyBuffer = _keypadQtyBuffer[..^1];
            if (SelectedCartLine != null && FormatHelper.TryParseDouble(_keypadQtyBuffer, out double qty) && qty > 0)
            {
                SelectedCartLine.Qty = qty;
                PersistCartAndNotify();
            }
        }
    }

    private void HandleKeypadClear()
    {
        if (IsKeypadBarcode) BarcodeInput = string.Empty;
        else _keypadQtyBuffer = string.Empty;
    }

    private void HandleKeypadEnter()
    {
        if (IsKeypadBarcode) HandleBarcodeSubmit();
        else _keypadQtyBuffer = string.Empty;
    }

    public void OpenCheckoutModal()
    {
        if (Cart.Count == 0) return;
        if (!HasOpenSession)
        {
            _main.ShowToast(TranslationService.Instance.T.PosOpenSessionWarning, isError: true);
            return;
        }
        AmountReceivedInput = FormatHelper.CentsToInput(CartTotalCents);
        IsCheckoutOpen = true;
    }

    public void QuickCompleteSale(bool printReceipt)
    {
        if (Cart.Count == 0) return;
        if (!HasOpenSession)
        {
            _main.ShowToast(TranslationService.Instance.T.PosOpenSessionWarning, isError: true);
            return;
        }
        AmountReceivedInput = FormatHelper.CentsToInput(CartTotalCents);
        CompleteSale(printReceipt);
    }

    private void CompleteSale(bool printReceipt)
    {
        if (_main.CurrentUser == null || Cart.Count == 0) return;
        try
        {
            var inputs = Cart.Select(c => new PosService.SaleLineInput
            {
                ProductId = c.Product.Id,
                Qty = c.Qty,
                IsPack = c.IsPack,
                BarcodeScanned = c.BarcodeScanned,
            }).ToList();

            var invoice = _main.Service.CreateSale(
                _main.CurrentUser,
                inputs,
                AmountReceivedCents,
                TranslationService.Instance.CurrentLanguage);

            IsCheckoutOpen = false;
            ClearCart();
            _allActiveProducts = _main.Service.ListProducts(includeInactive: false);
            ApplyFilterAndPagination();
            _main.RefreshCashSession();
            _main.ShowToast($"{TranslationService.Instance.T.PosSaleSuccess} ({invoice.InvoiceNumber})");

            if (printReceipt)
            {
                _main.Dialogs.ShowThermalReceipt(_main.Settings, sale: invoice);
            }
        }
        catch (Exception ex)
        {
            _main.ShowToast(ex.Message, isError: true);
        }
    }

    public void HoldCurrentCart()
    {
        if (Cart.Count == 0) return;
        var (nextQueue, _) = PosCartLogic.HoldCartToQueue(
            _heldInvoicesRaw,
            Cart.Select(c => c.ToCartLine()).ToList(),
            HoldLabelInput);
        _heldInvoicesRaw = nextQueue;
        PosCartLogic.SaveHeldInvoices(_main.CurrentUser?.Id, _heldInvoicesRaw);
        HoldLabelInput = string.Empty;
        ClearCart();
        RefreshQueueView();
        _main.ShowToast(TranslationService.Instance.T.PosHeldSuccess);
    }

    private void ResumeHeldInvoice(string? heldId)
    {
        if (string.IsNullOrEmpty(heldId)) return;
        var current = Cart.Select(c => c.ToCartLine()).ToList();
        var (nextQueue, restoredCart, resumed, autoHeld) = PosCartLogic.ResumeHeldInvoice(
            _heldInvoicesRaw, heldId, current, _allActiveProducts);

        if (resumed == null) return;
        _heldInvoicesRaw = nextQueue;
        PosCartLogic.SaveHeldInvoices(_main.CurrentUser?.Id, _heldInvoicesRaw);

        Cart.Clear();
        foreach (var line in restoredCart)
        {
            Cart.Add(new CartLineViewModel(line.Key, line.Product, line.IsPack, line.Qty, line.BarcodeScanned));
        }
        SelectedCartLine = Cart.LastOrDefault();
        PersistCartAndNotify();
        RefreshQueueView();
        IsQueueOpen = false;

        _main.ShowToast(autoHeld != null
            ? $"{TranslationService.Instance.T.PosResumedSuccess} ({TranslationService.Instance.T.PosAutoHeldNotice})"
            : TranslationService.Instance.T.PosResumedSuccess);
    }

    private void DeleteHeldInvoice(string? heldId)
    {
        if (string.IsNullOrEmpty(heldId)) return;
        _heldInvoicesRaw = _heldInvoicesRaw.Where(h => h.Id != heldId).ToList();
        PosCartLogic.SaveHeldInvoices(_main.CurrentUser?.Id, _heldInvoicesRaw);
        RefreshQueueView();
    }

    private void RefreshQueueView()
    {
        HeldInvoices.Clear();
        foreach (var h in _heldInvoicesRaw) HeldInvoices.Add(new HeldInvoiceItemViewModel(h));
        OnPropertyChanged(nameof(WaitingQueueCount));
    }
}
