using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using OmniPOS.Wpf.Core;
using OmniPOS.Wpf.Localization;
using OmniPOS.Wpf.Models;

namespace OmniPOS.Wpf.ViewModels;

public sealed class PurchaseDraftLine : ObservableObject
{
    public Product Product { get; init; } = new();
    public double Qty { get; set; }
    public long UnitCostCents { get; set; }
    public long LineTotalCents => (long)Math.Round(Qty * UnitCostCents, MidpointRounding.AwayFromZero);
    public string DisplayName => TranslationService.Instance.IsArabic && !string.IsNullOrWhiteSpace(Product.NameAr) ? Product.NameAr : Product.NameFr;
}

public sealed class PurchasesViewModel : ObservableObject
{
    private readonly MainViewModel _main;
    private List<Product> _allProducts = new();

    public bool CanCreate => _main.HasPerm(PermissionKeys.PurchasesCreate);

    private Supplier? _selectedSupplier;
    public Supplier? SelectedSupplier { get => _selectedSupplier; set => SetProperty(ref _selectedSupplier, value); }

    private string _productSearch = "";
    public string ProductSearch
    {
        get => _productSearch;
        set { if (SetProperty(ref _productSearch, value)) FilterProducts(); }
    }

    private Product? _selectedProduct;
    public Product? SelectedProduct
    {
        get => _selectedProduct;
        set
        {
            if (SetProperty(ref _selectedProduct, value) && value != null)
            {
                LineUnitCost = FormatHelper.CentsToInput(value.PurchasePriceCents);
            }
        }
    }

    private string _lineQty = "1";
    public string LineQty { get => _lineQty; set => SetProperty(ref _lineQty, value); }
    private string _lineUnitCost = "0";
    public string LineUnitCost { get => _lineUnitCost; set => SetProperty(ref _lineUnitCost, value); }

    private string _supplierRef = "";
    public string SupplierRef { get => _supplierRef; set => SetProperty(ref _supplierRef, value); }
    private string _invoiceDate = FormatHelper.TodayIso();
    public string InvoiceDate { get => _invoiceDate; set => SetProperty(ref _invoiceDate, value); }
    private string _paidAmount = "0";
    public string PaidAmount
    {
        get => _paidAmount;
        set { if (SetProperty(ref _paidAmount, value)) OnPropertyChanged(nameof(RemainingCents)); }
    }
    private bool _payFromCash = true;
    public bool PayFromCash { get => _payFromCash; set => SetProperty(ref _payFromCash, value); }
    private string _notes = "";
    public string Notes { get => _notes; set => SetProperty(ref _notes, value); }

    public long TotalCents => DraftLines.Sum(l => l.LineTotalCents);
    public long RemainingCents => Math.Max(0, TotalCents - FormatHelper.InputToCents(PaidAmount));

    private PurchaseInvoice? _selectedHistory;
    public PurchaseInvoice? SelectedHistory
    {
        get => _selectedHistory;
        set
        {
            if (SetProperty(ref _selectedHistory, value) && value != null)
            {
                SelectedHistoryDetail = _main.Service.GetPurchaseById(value.Id);
            }
        }
    }

    private PurchaseInvoice? _selectedHistoryDetail;
    public PurchaseInvoice? SelectedHistoryDetail { get => _selectedHistoryDetail; private set => SetProperty(ref _selectedHistoryDetail, value); }

    public ObservableCollection<Supplier> Suppliers { get; } = new();
    public ObservableCollection<Product> FilteredProducts { get; } = new();
    public ObservableCollection<PurchaseDraftLine> DraftLines { get; } = new();
    public ObservableCollection<PurchaseInvoice> PurchaseHistory { get; } = new();

    public RelayCommand AddLineCommand { get; }
    public RelayCommand<PurchaseDraftLine> RemoveLineCommand { get; }
    public RelayCommand SubmitPurchaseCommand { get; }
    public RelayCommand PayFullCommand { get; }

    public PurchasesViewModel(MainViewModel main)
    {
        _main = main;
        AddLineCommand = new RelayCommand(AddLine);
        RemoveLineCommand = new RelayCommand<PurchaseDraftLine>(l => { if (l != null) { DraftLines.Remove(l); NotifyTotals(); } });
        SubmitPurchaseCommand = new RelayCommand(SubmitPurchase);
        PayFullCommand = new RelayCommand(() => PaidAmount = FormatHelper.CentsToInput(TotalCents));
        Load();
    }

    public void Load()
    {
        Suppliers.Clear();
        foreach (var s in _main.Service.ListSuppliers()) Suppliers.Add(s);
        if (SelectedSupplier == null) SelectedSupplier = Suppliers.FirstOrDefault();

        _allProducts = _main.Service.ListProducts(includeInactive: false);
        FilterProducts();

        PurchaseHistory.Clear();
        foreach (var p in _main.Service.ListPurchases(150)) PurchaseHistory.Add(p);
    }

    private void FilterProducts()
    {
        string q = (ProductSearch ?? string.Empty).Trim();
        FilteredProducts.Clear();
        foreach (var p in _allProducts.Where(p => string.IsNullOrEmpty(q) ||
            p.NameFr.Contains(q, StringComparison.OrdinalIgnoreCase) ||
            p.NameAr.Contains(q, StringComparison.OrdinalIgnoreCase) ||
            (p.UnitBarcode != null && p.UnitBarcode.Contains(q, StringComparison.OrdinalIgnoreCase))).Take(40))
        {
            FilteredProducts.Add(p);
        }
        if (SelectedProduct == null || !FilteredProducts.Contains(SelectedProduct))
        {
            SelectedProduct = FilteredProducts.FirstOrDefault();
        }
    }

    private void AddLine()
    {
        if (SelectedProduct == null) return;
        if (!FormatHelper.TryParseDouble(LineQty, out double qty) || qty <= 0)
        {
            _main.ShowToast(TranslationService.Instance.IsArabic ? "كمية غير صالحة" : "Quantité invalide", isError: true);
            return;
        }
        long cost = FormatHelper.InputToCents(LineUnitCost);
        DraftLines.Add(new PurchaseDraftLine { Product = SelectedProduct, Qty = qty, UnitCostCents = cost });
        NotifyTotals();
        LineQty = "1";
    }

    private void NotifyTotals()
    {
        OnPropertyChanged(nameof(TotalCents));
        OnPropertyChanged(nameof(RemainingCents));
    }

    private void SubmitPurchase()
    {
        if (_main.CurrentUser == null || SelectedSupplier == null || DraftLines.Count == 0) return;
        try
        {
            var items = DraftLines.Select(d => (d.Product.Id, d.Qty, d.UnitCostCents)).ToList();
            long paid = FormatHelper.InputToCents(PaidAmount);
            var created = _main.Service.CreatePurchaseInvoice(_main.CurrentUser, SelectedSupplier.Id, items, paid, SupplierRef, InvoiceDate, PayFromCash, Notes);
            DraftLines.Clear();
            SupplierRef = "";
            PaidAmount = "0";
            Notes = "";
            NotifyTotals();
            Load();
            _main.RefreshCashSession();
            _main.ShowToast(created.InvoiceNumber);
        }
        catch (Exception ex)
        {
            _main.ShowToast(ex.Message, isError: true);
        }
    }
}
