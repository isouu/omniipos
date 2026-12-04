using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Windows.Threading;
using OmniPOS.Wpf.Core;
using OmniPOS.Wpf.Localization;
using OmniPOS.Wpf.Models;
using OmniPOS.Wpf.Services;

namespace OmniPOS.Wpf.ViewModels;

public sealed class NavMenuItem : ObservableObject
{
    public NavPage Page { get; init; }
    public string IconGlyph { get; init; } = "•";
    public string Title => Page switch
    {
        NavPage.Dashboard => TranslationService.Instance.T.NavDashboard,
        NavPage.Pos => TranslationService.Instance.T.NavPos,
        NavPage.Invoices => TranslationService.Instance.T.NavInvoices,
        NavPage.Products => TranslationService.Instance.T.NavProducts,
        NavPage.Inventory => TranslationService.Instance.T.NavInventory,
        NavPage.Returns => TranslationService.Instance.T.NavReturns,
        NavPage.Suppliers => TranslationService.Instance.T.NavSuppliers,
        NavPage.Purchases => TranslationService.Instance.T.NavPurchases,
        NavPage.Expenses => TranslationService.Instance.T.NavExpenses,
        NavPage.CashRegister => TranslationService.Instance.T.NavCashRegister,
        NavPage.Reports => TranslationService.Instance.T.NavReports,
        NavPage.Users => TranslationService.Instance.T.NavUsers,
        NavPage.Settings => TranslationService.Instance.T.NavSettings,
        NavPage.About => TranslationService.Instance.T.NavAbout,
        _ => ""
    };

    private bool _isActive;
    public bool IsActive
    {
        get => _isActive;
        set => SetProperty(ref _isActive, value);
    }

    public void RefreshLabel() => OnPropertyChanged(nameof(Title));
}

public sealed class MainViewModel : ObservableObject
{
    public PosService Service { get; }
    public IDialogService Dialogs { get; }
    private readonly DispatcherTimer _toastTimer;

    public AuthViewModel AuthViewModel { get; }

    private User? _currentUser;
    public User? CurrentUser
    {
        get => _currentUser;
        private set
        {
            if (SetProperty(ref _currentUser, value))
            {
                OnPropertyChanged(nameof(IsAuthenticated));
                OnPropertyChanged(nameof(CurrentUserRoleLabel));
            }
        }
    }

    public bool IsAuthenticated => CurrentUser != null;
    public string CurrentUserRoleLabel => CurrentUser == null ? "" : TranslationService.Instance.T.GetRoleLabel(CurrentUser.Role);

    private ApplicationSettings _settings = new();
    public ApplicationSettings Settings
    {
        get => _settings;
        private set => SetProperty(ref _settings, value);
    }

    private CashSession? _activeCashSession;
    public CashSession? ActiveCashSession
    {
        get => _activeCashSession;
        private set
        {
            if (SetProperty(ref _activeCashSession, value))
            {
                OnPropertyChanged(nameof(HasOpenCashSession));
                OnPropertyChanged(nameof(SessionExpectedCashDisplay));
            }
        }
    }

    public bool HasOpenCashSession => ActiveCashSession != null;

    private bool _showSessionAmount = true;
    public bool ShowSessionAmount
    {
        get => _showSessionAmount;
        set
        {
            if (SetProperty(ref _showSessionAmount, value))
            {
                OnPropertyChanged(nameof(SessionExpectedCashDisplay));
            }
        }
    }

    public string SessionExpectedCashDisplay
    {
        get
        {
            if (ActiveCashSession == null) return TranslationService.Instance.T.DashSessionClosed;
            if (!ShowSessionAmount) return "••••••";
            return FormatHelper.FormatDzd(PosService.ComputeExpectedCash(ActiveCashSession), TranslationService.Instance.CurrentLanguage, Settings.Currency);
        }
    }

    private NavPage _currentPage = NavPage.Dashboard;
    public NavPage CurrentPage
    {
        get => _currentPage;
        private set
        {
            if (SetProperty(ref _currentPage, value))
            {
                OnPropertyChanged(nameof(CurrentPageTitle));
                foreach (var item in NavItems) item.IsActive = item.Page == value;
            }
        }
    }

    public string CurrentPageTitle
    {
        get
        {
            foreach (var item in NavItems)
            {
                if (item.Page == CurrentPage) return item.Title;
            }
            return Settings.StoreName;
        }
    }

    private object? _currentPageViewModel;
    public object? CurrentPageViewModel
    {
        get => _currentPageViewModel;
        private set => SetProperty(ref _currentPageViewModel, value);
    }

    private bool _isSidebarExpanded = true;
    public bool IsSidebarExpanded
    {
        get => _isSidebarExpanded;
        set => SetProperty(ref _isSidebarExpanded, value);
    }

    private bool _isDarkTheme;
    public bool IsDarkTheme
    {
        get => _isDarkTheme;
        set
        {
            if (SetProperty(ref _isDarkTheme, value))
            {
                Dialogs.ApplyTheme(value);
                OnPropertyChanged(nameof(ThemeButtonText));
            }
        }
    }

    public string ThemeButtonText => IsDarkTheme ? TranslationService.Instance.T.LightMode : TranslationService.Instance.T.DarkMode;

    private bool _isFullscreen;
    public bool IsFullscreen
    {
        get => _isFullscreen;
        set
        {
            if (SetProperty(ref _isFullscreen, value))
            {
                OnPropertyChanged(nameof(FullscreenButtonText));
            }
        }
    }

    public string FullscreenButtonText => IsFullscreen ? TranslationService.Instance.T.ExitFullscreen : TranslationService.Instance.T.EnterFullscreen;

    private string? _toastMessage;
    public string? ToastMessage
    {
        get => _toastMessage;
        private set
        {
            if (SetProperty(ref _toastMessage, value))
                OnPropertyChanged(nameof(HasToast));
        }
    }

    private bool _toastIsError;
    public bool ToastIsError
    {
        get => _toastIsError;
        private set => SetProperty(ref _toastIsError, value);
    }

    public bool HasToast => !string.IsNullOrWhiteSpace(ToastMessage);

    // Interactive Guided Tour State
    private TourModule? _activeTour;
    private List<TourStep> _activeTourSteps = new();
    private int _activeTourStepIndex;
    private bool _isTourOpen;
    public bool IsTourOpen
    {
        get => _isTourOpen;
        private set => SetProperty(ref _isTourOpen, value);
    }

    public string ActiveTourTitle => _activeTour == null
        ? string.Empty
        : (TranslationService.Instance.IsArabic ? _activeTour.TitleAr : _activeTour.TitleFr);

    public string ActiveTourStepTitle
    {
        get
        {
            if (_activeTourSteps.Count == 0 || _activeTourStepIndex < 0 || _activeTourStepIndex >= _activeTourSteps.Count)
                return string.Empty;
            var step = _activeTourSteps[_activeTourStepIndex];
            return TranslationService.Instance.IsArabic ? step.TitleAr : step.TitleFr;
        }
    }

    public string ActiveTourStepBody
    {
        get
        {
            if (_activeTourSteps.Count == 0 || _activeTourStepIndex < 0 || _activeTourStepIndex >= _activeTourSteps.Count)
                return string.Empty;
            var step = _activeTourSteps[_activeTourStepIndex];
            return TranslationService.Instance.IsArabic ? step.DescriptionAr : step.DescriptionFr;
        }
    }

    public string ActiveTourStepProgress => _activeTourSteps.Count == 0
        ? string.Empty
        : $"{_activeTourStepIndex + 1} / {_activeTourSteps.Count}";

    public bool HasPrevTourStep => _activeTourStepIndex > 0;
    public bool HasNextTourStep => _activeTourStepIndex < _activeTourSteps.Count - 1;
    public bool IsLastTourStep => _activeTourSteps.Count > 0 && _activeTourStepIndex >= _activeTourSteps.Count - 1;

    public ObservableCollection<NavMenuItem> NavItems { get; } = new();

    public RelayCommand<NavPage> NavigateCommand { get; }
    public RelayCommand ToggleSidebarCommand { get; }
    public RelayCommand ToggleThemeCommand { get; }
    public RelayCommand ToggleLanguageCommand { get; }
    public RelayCommand ToggleFullscreenCommand { get; }
    public RelayCommand ToggleSessionAmountCommand { get; }
    public RelayCommand LogoutCommand { get; }
    public RelayCommand DismissToastCommand { get; }
    public RelayCommand NextTourStepCommand { get; }
    public RelayCommand PrevTourStepCommand { get; }
    public RelayCommand CloseTourCommand { get; }

    public MainViewModel(PosService service, IDialogService? dialogs = null)
    {
        Service = service;
        Dialogs = dialogs ?? new WpfDialogService();
        Settings = service.GetSettings();
        AuthViewModel = new AuthViewModel(service, this);

        _toastTimer = new DispatcherTimer { Interval = TimeSpan.FromSeconds(4) };
        _toastTimer.Tick += (_, _) =>
        {
            _toastTimer.Stop();
            ToastMessage = null;
        };

        NavigateCommand = new RelayCommand<NavPage>(NavigateTo);
        ToggleSidebarCommand = new RelayCommand(() => IsSidebarExpanded = !IsSidebarExpanded);
        ToggleThemeCommand = new RelayCommand(() => IsDarkTheme = !IsDarkTheme);
        ToggleLanguageCommand = new RelayCommand(ToggleLanguage);
        ToggleFullscreenCommand = new RelayCommand(() => IsFullscreen = !IsFullscreen);
        ToggleSessionAmountCommand = new RelayCommand(() => ShowSessionAmount = !ShowSessionAmount);
        LogoutCommand = new RelayCommand(Logout);
        DismissToastCommand = new RelayCommand(() =>
        {
            _toastTimer.Stop();
            ToastMessage = null;
        });
        NextTourStepCommand = new RelayCommand(NextTourStep);
        PrevTourStepCommand = new RelayCommand(PrevTourStep);
        CloseTourCommand = new RelayCommand(() => IsTourOpen = false);

        TranslationService.Instance.PropertyChanged += (_, e) =>
        {
            if (e.PropertyName == nameof(TranslationService.T))
            {
                foreach (var item in NavItems) item.RefreshLabel();
                OnPropertyChanged(nameof(CurrentPageTitle));
                OnPropertyChanged(nameof(CurrentUserRoleLabel));
                OnPropertyChanged(nameof(SessionExpectedCashDisplay));
                OnPropertyChanged(nameof(ThemeButtonText));
                OnPropertyChanged(nameof(FullscreenButtonText));
                NotifyTourProps();
            }
        };
    }

    public void StartTour(string tourId)
    {
        TourModule? module = null;
        foreach (var t in TourService.AllTours)
        {
            if (string.Equals(t.Id, tourId, StringComparison.OrdinalIgnoreCase))
            {
                module = t;
                break;
            }
        }
        if (module == null) return;
        if (!string.IsNullOrEmpty(module.RequiredPerm) && !HasPerm(module.RequiredPerm)) return;

        var steps = TourService.GetStepsForUser(module, HasPerm);
        if (steps.Count == 0) return;

        _activeTour = module;
        _activeTourSteps = steps;
        _activeTourStepIndex = 0;
        NavigateToTourStepPage();
        NotifyTourProps();
        IsTourOpen = true;
    }

    private void NextTourStep()
    {
        if (_activeTour == null || _activeTourSteps.Count == 0)
        {
            IsTourOpen = false;
            return;
        }

        if (_activeTourStepIndex < _activeTourSteps.Count - 1)
        {
            _activeTourStepIndex++;
            NavigateToTourStepPage();
            NotifyTourProps();
        }
        else
        {
            TourService.MarkTourCompleted(_activeTour.Id);
            IsTourOpen = false;
            if (CurrentPageViewModel is AboutViewModel aboutVm)
            {
                aboutVm.RefreshTours();
            }
        }
    }

    private void PrevTourStep()
    {
        if (_activeTourStepIndex > 0)
        {
            _activeTourStepIndex--;
            NavigateToTourStepPage();
            NotifyTourProps();
        }
    }

    private void NavigateToTourStepPage()
    {
        if (_activeTourSteps.Count == 0 || _activeTourStepIndex < 0 || _activeTourStepIndex >= _activeTourSteps.Count)
            return;
        var page = _activeTourSteps[_activeTourStepIndex].Page;
        if (page.HasValue && CurrentPage != page.Value)
        {
            NavigateTo(page.Value);
        }
    }

    private void NotifyTourProps()
    {
        OnPropertyChanged(nameof(ActiveTourTitle));
        OnPropertyChanged(nameof(ActiveTourStepTitle));
        OnPropertyChanged(nameof(ActiveTourStepBody));
        OnPropertyChanged(nameof(ActiveTourStepProgress));
        OnPropertyChanged(nameof(HasPrevTourStep));
        OnPropertyChanged(nameof(HasNextTourStep));
        OnPropertyChanged(nameof(IsLastTourStep));
    }

    public bool HasPerm(string perm) => CurrentUser != null && SecurityHelper.HasPermission(CurrentUser.Role, perm);

    public void RefreshSettings()
    {
        Settings = Service.GetSettings();
        OnPropertyChanged(nameof(SessionExpectedCashDisplay));
    }

    public void RefreshCashSession()
    {
        ActiveCashSession = Service.GetActiveCashSession();
    }

    public void OnAuthenticated(User user)
    {
        CurrentUser = user;
        RefreshSettings();
        RefreshCashSession();
        BuildNavigation();

        if (HasPerm(PermissionKeys.DashboardView)) NavigateTo(NavPage.Dashboard);
        else if (HasPerm(PermissionKeys.PosSell)) NavigateTo(NavPage.Pos);
        else NavigateTo(NavPage.About);
    }

    public void Logout()
    {
        CurrentUser = null;
        CurrentPageViewModel = null;
        NavItems.Clear();
        AuthViewModel.RefreshSetupState();
    }

    public void ShowToast(string message, bool isError = false)
    {
        ToastIsError = isError;
        ToastMessage = message;
        _toastTimer.Stop();
        _toastTimer.Start();
    }

    private void ToggleLanguage()
    {
        TranslationService.Instance.SwitchLanguage();
    }

    private void BuildNavigation()
    {
        NavItems.Clear();
        void AddIf(bool allowed, NavPage page, string glyph)
        {
            if (allowed) NavItems.Add(new NavMenuItem { Page = page, IconGlyph = glyph });
        }

        AddIf(HasPerm(PermissionKeys.DashboardView), NavPage.Dashboard, "📊");
        AddIf(HasPerm(PermissionKeys.PosSell), NavPage.Pos, "🛒");
        AddIf(HasPerm(PermissionKeys.InvoicesView), NavPage.Invoices, "🧾");
        AddIf(HasPerm(PermissionKeys.ProductsView), NavPage.Products, "📦");
        AddIf(HasPerm(PermissionKeys.InventoryView), NavPage.Inventory, "📋");
        AddIf(HasPerm(PermissionKeys.ReturnsView), NavPage.Returns, "↩");
        AddIf(HasPerm(PermissionKeys.SuppliersView), NavPage.Suppliers, "🚚");
        AddIf(HasPerm(PermissionKeys.PurchasesView), NavPage.Purchases, "🛍");
        AddIf(HasPerm(PermissionKeys.ExpensesView), NavPage.Expenses, "💸");
        AddIf(HasPerm(PermissionKeys.CashManage) || HasPerm(PermissionKeys.CashHistory), NavPage.CashRegister, "💵");
        AddIf(HasPerm(PermissionKeys.ReportsView), NavPage.Reports, "📈");
        AddIf(HasPerm(PermissionKeys.UsersManage) || HasPerm(PermissionKeys.AuditView), NavPage.Users, "👥");
        AddIf(HasPerm(PermissionKeys.SettingsManage) || HasPerm(PermissionKeys.BackupManage), NavPage.Settings, "⚙");
        AddIf(true, NavPage.About, "ℹ");
    }

    public void NavigateTo(NavPage page)
    {
        if (CurrentUser == null) return;
        RefreshCashSession();
        CurrentPage = page;
        CurrentPageViewModel = page switch
        {
            NavPage.Dashboard => new DashboardViewModel(this),
            NavPage.Pos => new PosViewModel(this),
            NavPage.Invoices => new InvoicesViewModel(this),
            NavPage.Products => new ProductsViewModel(this),
            NavPage.Inventory => new InventoryViewModel(this),
            NavPage.Returns => new ReturnsViewModel(this),
            NavPage.Suppliers => new SuppliersViewModel(this),
            NavPage.Purchases => new PurchasesViewModel(this),
            NavPage.Expenses => new ExpensesViewModel(this),
            NavPage.CashRegister => new CashRegisterViewModel(this),
            NavPage.Reports => new ReportsViewModel(this),
            NavPage.Users => new UsersViewModel(this),
            NavPage.Settings => new SettingsViewModel(this),
            NavPage.About => new AboutViewModel(this),
            _ => new DashboardViewModel(this)
        };
    }
}
