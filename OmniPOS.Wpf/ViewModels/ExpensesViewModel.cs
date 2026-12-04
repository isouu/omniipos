using System;
using System.Collections.ObjectModel;
using System.Linq;
using OmniPOS.Wpf.Core;
using OmniPOS.Wpf.Localization;
using OmniPOS.Wpf.Models;

namespace OmniPOS.Wpf.ViewModels;

public sealed class ExpensesViewModel : ObservableObject
{
    private readonly MainViewModel _main;
    public bool CanManage => _main.HasPerm(PermissionKeys.ExpensesManage);

    private string _startDate = "";
    public string StartDate { get => _startDate; set => SetProperty(ref _startDate, value); }
    private string _endDate = "";
    public string EndDate { get => _endDate; set => SetProperty(ref _endDate, value); }
    private string _filterCategory = "all";
    public string FilterCategory { get => _filterCategory; set { if (SetProperty(ref _filterCategory, value)) LoadExpenses(); } }

    // Create Form
    private string _category = "other";
    public string Category
    {
        get => _category;
        set
        {
            if (SetProperty(ref _category, value))
                OnPropertyChanged(nameof(IsSupplierPayment));
        }
    }
    public bool IsSupplierPayment => Category == "supplier_payment";

    private Supplier? _selectedSupplier;
    public Supplier? SelectedSupplier { get => _selectedSupplier; set => SetProperty(ref _selectedSupplier, value); }
    private string _amountInput = "";
    public string AmountInput { get => _amountInput; set => SetProperty(ref _amountInput, value); }
    private string _description = "";
    public string Description { get => _description; set => SetProperty(ref _description, value); }
    private string _expenseDate = FormatHelper.TodayIso();
    public string ExpenseDate { get => _expenseDate; set => SetProperty(ref _expenseDate, value); }
    private bool _deductFromCash = true;
    public bool DeductFromCash { get => _deductFromCash; set => SetProperty(ref _deductFromCash, value); }

    public long TotalExpensesCents => Expenses.Sum(e => e.AmountCents);

    public ObservableCollection<Expense> Expenses { get; } = new();
    public ObservableCollection<Supplier> Suppliers { get; } = new();

    public RelayCommand FilterCommand { get; }
    public RelayCommand CreateExpenseCommand { get; }

    public ExpensesViewModel(MainViewModel main)
    {
        _main = main;
        FilterCommand = new RelayCommand(LoadExpenses);
        CreateExpenseCommand = new RelayCommand(CreateExpense);
        LoadSuppliers();
        LoadExpenses();
    }

    private void LoadSuppliers()
    {
        Suppliers.Clear();
        foreach (var s in _main.Service.ListSuppliers()) Suppliers.Add(s);
        SelectedSupplier = Suppliers.FirstOrDefault();
    }

    public void LoadExpenses()
    {
        Expenses.Clear();
        foreach (var e in _main.Service.ListExpenses(StartDate, EndDate, FilterCategory)) Expenses.Add(e);
        OnPropertyChanged(nameof(TotalExpensesCents));
    }

    private void CreateExpense()
    {
        if (_main.CurrentUser == null) return;
        try
        {
            long amount = FormatHelper.InputToCents(AmountInput);
            long? supplierId = IsSupplierPayment ? SelectedSupplier?.Id : null;
            _main.Service.CreateExpense(_main.CurrentUser, Category, amount, Description, ExpenseDate, DeductFromCash, supplierId);
            AmountInput = "";
            Description = "";
            LoadExpenses();
            _main.RefreshCashSession();
            _main.ShowToast(TranslationService.Instance.T.SaveBtn);
        }
        catch (Exception ex)
        {
            _main.ShowToast(ex.Message, isError: true);
        }
    }
}
