using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using OmniPOS.Wpf.Core;
using OmniPOS.Wpf.Localization;
using OmniPOS.Wpf.Models;

namespace OmniPOS.Wpf.ViewModels;

public sealed class ReturnDraftLine : ObservableObject
{
    public Product Product { get; init; } = new();
    public double Qty { get; set; }
    public string Condition { get; set; } = "sellable";
    public long LineTotalCents => (long)Math.Round(Qty * Product.UnitSellingPriceCents, MidpointRounding.AwayFromZero);
    public string DisplayName => TranslationService.Instance.IsArabic && !string.IsNullOrWhiteSpace(Product.NameAr) ? Product.NameAr : Product.NameFr;
    public string ConditionLabel => Condition == "sellable" ? TranslationService.Instance.T.RetSellable : TranslationService.Instance.T.RetDamaged;
}

public sealed class ReturnsViewModel : ObservableObject
{
    private readonly MainViewModel _main;

    public bool CanCreate => _main.HasPerm(PermissionKeys.ReturnsCreate);
    public bool HasOpenSession => _main.HasOpenCashSession;

    private Product? _selectedProduct;
    public Product? SelectedProduct { get => _selectedProduct; set => SetProperty(ref _selectedProduct, value); }

    private string _qtyInput = "1";
    public string QtyInput { get => _qtyInput; set => SetProperty(ref _qtyInput, value); }

    private string _condition = "sellable";
    public string Condition { get => _condition; set => SetProperty(ref _condition, value); }

    private string _notes = "";
    public string Notes { get => _notes; set => SetProperty(ref _notes, value); }

    public long DraftTotalCents => DraftItems.Sum(i => i.LineTotalCents);

    public ObservableCollection<Product> Products { get; } = new();
    public ObservableCollection<ReturnDraftLine> DraftItems { get; } = new();
    public ObservableCollection<ReturnInvoice> ReturnHistory { get; } = new();

    public RelayCommand AddLineCommand { get; }
    public RelayCommand<ReturnDraftLine> RemoveLineCommand { get; }
    public RelayCommand SubmitReturnCommand { get; }
    public RelayCommand<ReturnInvoice> PrintReturnCommand { get; }

    public ReturnsViewModel(MainViewModel main)
    {
        _main = main;
        AddLineCommand = new RelayCommand(AddLine);
        RemoveLineCommand = new RelayCommand<ReturnDraftLine>(l => { if (l != null) { DraftItems.Remove(l); OnPropertyChanged(nameof(DraftTotalCents)); } });
        SubmitReturnCommand = new RelayCommand(SubmitReturn);
        PrintReturnCommand = new RelayCommand<ReturnInvoice>(PrintReturn);
        Load();
    }

    public void Load()
    {
        Products.Clear();
        foreach (var p in _main.Service.ListProducts(includeInactive: false)) Products.Add(p);
        SelectedProduct = Products.FirstOrDefault();

        ReturnHistory.Clear();
        foreach (var r in _main.Service.ListReturns(150)) ReturnHistory.Add(r);
    }

    private void AddLine()
    {
        if (SelectedProduct == null) return;
        if (!FormatHelper.TryParseDouble(QtyInput, out double qty) || qty <= 0)
        {
            _main.ShowToast(TranslationService.Instance.IsArabic ? "كمية غير صالحة" : "Quantité invalide", isError: true);
            return;
        }
        DraftItems.Add(new ReturnDraftLine { Product = SelectedProduct, Qty = qty, Condition = Condition });
        OnPropertyChanged(nameof(DraftTotalCents));
        QtyInput = "1";
    }

    private void SubmitReturn()
    {
        if (_main.CurrentUser == null || DraftItems.Count == 0) return;
        try
        {
            var items = DraftItems.Select(d => (d.Product.Id, d.Qty, d.Condition)).ToList();
            var created = _main.Service.CreateReturn(_main.CurrentUser, items, Notes, TranslationService.Instance.CurrentLanguage);
            DraftItems.Clear();
            Notes = "";
            OnPropertyChanged(nameof(DraftTotalCents));
            Load();
            _main.RefreshCashSession();
            _main.ShowToast($"{created.ReturnNumber}");
            PrintReturn(created);
        }
        catch (Exception ex)
        {
            _main.ShowToast(ex.Message, isError: true);
        }
    }

    private void PrintReturn(ReturnInvoice? ret)
    {
        if (ret == null) return;
        var full = _main.Service.GetReturnById(ret.Id);
        _main.Dialogs.ShowThermalReceipt(_main.Settings, returnInvoice: full);
    }
}
