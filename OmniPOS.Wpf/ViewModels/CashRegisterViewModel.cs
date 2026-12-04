using System;
using System.Collections.ObjectModel;
using OmniPOS.Wpf.Core;
using OmniPOS.Wpf.Localization;
using OmniPOS.Wpf.Models;
using OmniPOS.Wpf.Services;

namespace OmniPOS.Wpf.ViewModels;

public sealed class CashRegisterViewModel : ObservableObject
{
    private readonly MainViewModel _main;
    public bool CanManage => _main.HasPerm(PermissionKeys.CashManage);
    public bool CanViewHistory => _main.HasPerm(PermissionKeys.CashHistory) || CanManage;

    private CashSession? _activeSession;
    public CashSession? ActiveSession
    {
        get => _activeSession;
        private set
        {
            if (SetProperty(ref _activeSession, value))
            {
                OnPropertyChanged(nameof(HasActiveSession));
                OnPropertyChanged(nameof(ExpectedCashCents));
                OnPropertyChanged(nameof(LiveDifferenceCents));
            }
        }
    }

    public bool HasActiveSession => ActiveSession != null;
    public long ExpectedCashCents => ActiveSession == null ? 0 : PosService.ComputeExpectedCash(ActiveSession);
    public long LiveDifferenceCents => ActiveSession == null ? 0 : FormatHelper.InputToCents(ActualCashInput) - ExpectedCashCents;

    // Open Form
    private string _openingCashInput = "0";
    public string OpeningCashInput { get => _openingCashInput; set => SetProperty(ref _openingCashInput, value); }
    private string _openingFloatInput = "0";
    public string OpeningFloatInput { get => _openingFloatInput; set => SetProperty(ref _openingFloatInput, value); }
    private string _openNotes = "";
    public string OpenNotes { get => _openNotes; set => SetProperty(ref _openNotes, value); }

    // Close Form
    private string _actualCashInput = "";
    public string ActualCashInput
    {
        get => _actualCashInput;
        set { if (SetProperty(ref _actualCashInput, value)) OnPropertyChanged(nameof(LiveDifferenceCents)); }
    }
    private string _closeNotes = "";
    public string CloseNotes { get => _closeNotes; set => SetProperty(ref _closeNotes, value); }

    public ObservableCollection<CashSession> History { get; } = new();

    public RelayCommand OpenSessionCommand { get; }
    public RelayCommand CloseSessionCommand { get; }
    public RelayCommand RefreshCommand { get; }

    public CashRegisterViewModel(MainViewModel main)
    {
        _main = main;
        OpenSessionCommand = new RelayCommand(OpenSession);
        CloseSessionCommand = new RelayCommand(CloseSession);
        RefreshCommand = new RelayCommand(Load);
        Load();
    }

    public void Load()
    {
        ActiveSession = _main.Service.GetActiveCashSession();
        if (ActiveSession != null && string.IsNullOrEmpty(ActualCashInput))
        {
            ActualCashInput = FormatHelper.CentsToInput(ExpectedCashCents);
        }

        History.Clear();
        if (CanViewHistory)
        {
            foreach (var s in _main.Service.ListCashSessions(100)) History.Add(s);
        }
        _main.RefreshCashSession();
    }

    private void OpenSession()
    {
        if (_main.CurrentUser == null || !CanManage) return;
        try
        {
            long opening = FormatHelper.InputToCents(OpeningCashInput);
            long flt = FormatHelper.InputToCents(OpeningFloatInput);
            _main.Service.OpenCashSession(_main.CurrentUser, opening, flt, OpenNotes);
            OpeningCashInput = "0";
            OpeningFloatInput = "0";
            OpenNotes = "";
            ActualCashInput = "";
            Load();
            _main.ShowToast(TranslationService.Instance.T.DashSessionOpen);
        }
        catch (Exception ex)
        {
            _main.ShowToast(ex.Message, isError: true);
        }
    }

    private void CloseSession()
    {
        if (_main.CurrentUser == null || ActiveSession == null || !CanManage) return;
        try
        {
            long actual = FormatHelper.InputToCents(ActualCashInput);
            _main.Service.CloseCashSession(_main.CurrentUser, ActiveSession.Id, actual, CloseNotes);
            CloseNotes = "";
            ActualCashInput = "";
            Load();
            _main.ShowToast(TranslationService.Instance.T.CashCloseSession);
        }
        catch (Exception ex)
        {
            _main.ShowToast(ex.Message, isError: true);
        }
    }
}
