using System;
using System.Collections.ObjectModel;
using System.Linq;
using OmniPOS.Wpf.Core;
using OmniPOS.Wpf.Models;

namespace OmniPOS.Wpf.ViewModels;

public sealed class InvoicesViewModel : ObservableObject
{
    private readonly MainViewModel _main;
    private readonly System.Collections.Generic.List<SaleInvoice> _allSales = new();

    private string _searchTerm = string.Empty;
    public string SearchTerm
    {
        get => _searchTerm;
        set
        {
            if (SetProperty(ref _searchTerm, value)) ApplyFilter();
        }
    }

    private SaleInvoice? _selectedInvoice;
    public SaleInvoice? SelectedInvoice
    {
        get => _selectedInvoice;
        set
        {
            if (SetProperty(ref _selectedInvoice, value) && value != null)
            {
                SelectedInvoiceDetail = _main.Service.GetSaleById(value.Id);
            }
        }
    }

    private SaleInvoice? _selectedInvoiceDetail;
    public SaleInvoice? SelectedInvoiceDetail
    {
        get => _selectedInvoiceDetail;
        private set
        {
            if (SetProperty(ref _selectedInvoiceDetail, value))
                OnPropertyChanged(nameof(HasSelectedDetail));
        }
    }

    public bool HasSelectedDetail => SelectedInvoiceDetail != null;
    public bool CanReprint => _main.HasPerm(PermissionKeys.InvoicesReprint);

    public ObservableCollection<SaleInvoice> Sales { get; } = new();

    public RelayCommand RefreshCommand { get; }
    public RelayCommand PrintSelectedCommand { get; }

    public InvoicesViewModel(MainViewModel main)
    {
        _main = main;
        RefreshCommand = new RelayCommand(Load);
        PrintSelectedCommand = new RelayCommand(PrintSelected);
        Load();
    }

    public void Load()
    {
        _allSales.Clear();
        _allSales.AddRange(_main.Service.ListSales(250));
        ApplyFilter();
        if (Sales.Count > 0 && SelectedInvoice == null)
        {
            SelectedInvoice = Sales[0];
        }
    }

    private void ApplyFilter()
    {
        string q = (SearchTerm ?? string.Empty).Trim();
        Sales.Clear();
        foreach (var s in _allSales)
        {
            if (string.IsNullOrEmpty(q) ||
                s.InvoiceNumber.Contains(q, StringComparison.OrdinalIgnoreCase) ||
                s.CashierNameSnapshot.Contains(q, StringComparison.OrdinalIgnoreCase))
            {
                Sales.Add(s);
            }
        }
    }

    private void PrintSelected()
    {
        if (SelectedInvoiceDetail == null || !CanReprint) return;
        _main.Dialogs.ShowThermalReceipt(_main.Settings, sale: SelectedInvoiceDetail);
    }
}
