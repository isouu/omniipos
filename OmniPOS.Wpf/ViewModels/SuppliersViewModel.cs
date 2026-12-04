using System;
using System.Collections.ObjectModel;
using OmniPOS.Wpf.Core;
using OmniPOS.Wpf.Localization;
using OmniPOS.Wpf.Models;

namespace OmniPOS.Wpf.ViewModels;

public sealed class SuppliersViewModel : ObservableObject
{
    private readonly MainViewModel _main;
    public bool CanManage => _main.HasPerm(PermissionKeys.SuppliersManage);

    private bool _isSupplierModalOpen;
    public bool IsSupplierModalOpen { get => _isSupplierModalOpen; set => SetProperty(ref _isSupplierModalOpen, value); }
    private long? _editingSupplierId;
    public bool IsEditingSupplier => _editingSupplierId.HasValue;

    private string _formName = "";
    public string FormName { get => _formName; set => SetProperty(ref _formName, value); }
    private string _formPhone = "";
    public string FormPhone { get => _formPhone; set => SetProperty(ref _formPhone, value); }
    private string _formAddress = "";
    public string FormAddress { get => _formAddress; set => SetProperty(ref _formAddress, value); }
    private string _formEmail = "";
    public string FormEmail { get => _formEmail; set => SetProperty(ref _formEmail, value); }
    private string _formNotes = "";
    public string FormNotes { get => _formNotes; set => SetProperty(ref _formNotes, value); }
    private string _formOpeningBalance = "0";
    public string FormOpeningBalance { get => _formOpeningBalance; set => SetProperty(ref _formOpeningBalance, value); }

    // Payment Modal
    private bool _isPaymentModalOpen;
    public bool IsPaymentModalOpen { get => _isPaymentModalOpen; set => SetProperty(ref _isPaymentModalOpen, value); }
    private Supplier? _paymentTarget;
    public Supplier? PaymentTarget { get => _paymentTarget; set => SetProperty(ref _paymentTarget, value); }
    private string _paymentAmount = "";
    public string PaymentAmount { get => _paymentAmount; set => SetProperty(ref _paymentAmount, value); }
    private bool _payFromCash = true;
    public bool PayFromCash { get => _payFromCash; set => SetProperty(ref _payFromCash, value); }
    private string _paymentNotes = "";
    public string PaymentNotes { get => _paymentNotes; set => SetProperty(ref _paymentNotes, value); }

    // Statement Modal
    private bool _isStatementOpen;
    public bool IsStatementOpen { get => _isStatementOpen; set => SetProperty(ref _isStatementOpen, value); }
    private SupplierStatement? _statement;
    public SupplierStatement? Statement { get => _statement; private set => SetProperty(ref _statement, value); }

    public ObservableCollection<Supplier> Suppliers { get; } = new();

    public RelayCommand RefreshCommand { get; }
    public RelayCommand OpenNewSupplierCommand { get; }
    public RelayCommand<Supplier> EditSupplierCommand { get; }
    public RelayCommand CloseSupplierModalCommand { get; }
    public RelayCommand SaveSupplierCommand { get; }
    public RelayCommand<Supplier> OpenPaymentModalCommand { get; }
    public RelayCommand ClosePaymentModalCommand { get; }
    public RelayCommand SubmitPaymentCommand { get; }
    public RelayCommand<Supplier> OpenStatementCommand { get; }
    public RelayCommand CloseStatementCommand { get; }

    public SuppliersViewModel(MainViewModel main)
    {
        _main = main;
        RefreshCommand = new RelayCommand(Load);
        OpenNewSupplierCommand = new RelayCommand(OpenNew);
        EditSupplierCommand = new RelayCommand<Supplier>(OpenEdit);
        CloseSupplierModalCommand = new RelayCommand(() => IsSupplierModalOpen = false);
        SaveSupplierCommand = new RelayCommand(SaveSupplier);
        OpenPaymentModalCommand = new RelayCommand<Supplier>(OpenPayment);
        ClosePaymentModalCommand = new RelayCommand(() => IsPaymentModalOpen = false);
        SubmitPaymentCommand = new RelayCommand(SubmitPayment);
        OpenStatementCommand = new RelayCommand<Supplier>(OpenStatement);
        CloseStatementCommand = new RelayCommand(() => IsStatementOpen = false);

        Load();
    }

    public void Load()
    {
        Suppliers.Clear();
        foreach (var s in _main.Service.ListSuppliers()) Suppliers.Add(s);
    }

    private void OpenNew()
    {
        _editingSupplierId = null;
        OnPropertyChanged(nameof(IsEditingSupplier));
        FormName = "";
        FormPhone = "";
        FormAddress = "";
        FormEmail = "";
        FormNotes = "";
        FormOpeningBalance = "0";
        IsSupplierModalOpen = true;
    }

    private void OpenEdit(Supplier? s)
    {
        if (s == null) return;
        _editingSupplierId = s.Id;
        OnPropertyChanged(nameof(IsEditingSupplier));
        FormName = s.Name;
        FormPhone = s.Phone ?? "";
        FormAddress = s.Address ?? "";
        FormEmail = s.Email ?? "";
        FormNotes = s.Notes ?? "";
        IsSupplierModalOpen = true;
    }

    private void SaveSupplier()
    {
        if (_main.CurrentUser == null) return;
        try
        {
            if (_editingSupplierId.HasValue)
            {
                _main.Service.UpdateSupplier(_main.CurrentUser, _editingSupplierId.Value, FormName, FormPhone, FormAddress, FormEmail, FormNotes, true);
            }
            else
            {
                _main.Service.CreateSupplier(_main.CurrentUser, FormName, FormPhone, FormAddress, FormEmail, FormNotes, FormatHelper.InputToCents(FormOpeningBalance));
            }
            IsSupplierModalOpen = false;
            Load();
            _main.ShowToast(TranslationService.Instance.T.SaveBtn);
        }
        catch (Exception ex)
        {
            _main.ShowToast(ex.Message, isError: true);
        }
    }

    private void OpenPayment(Supplier? s)
    {
        if (s == null) return;
        PaymentTarget = s;
        PaymentAmount = s.CurrentBalanceCents > 0 ? FormatHelper.CentsToInput(s.CurrentBalanceCents) : "";
        PayFromCash = true;
        PaymentNotes = "";
        IsPaymentModalOpen = true;
    }

    private void SubmitPayment()
    {
        if (_main.CurrentUser == null || PaymentTarget == null) return;
        try
        {
            long amount = FormatHelper.InputToCents(PaymentAmount);
            _main.Service.RecordSupplierPayment(_main.CurrentUser, PaymentTarget.Id, amount, null, FormatHelper.TodayIso(), PayFromCash, PaymentNotes);
            IsPaymentModalOpen = false;
            Load();
            _main.RefreshCashSession();
            _main.ShowToast(TranslationService.Instance.T.SaveBtn);
        }
        catch (Exception ex)
        {
            _main.ShowToast(ex.Message, isError: true);
        }
    }

    private void OpenStatement(Supplier? s)
    {
        if (s == null) return;
        Statement = _main.Service.GetSupplierStatement(s.Id);
        IsStatementOpen = true;
    }
}
