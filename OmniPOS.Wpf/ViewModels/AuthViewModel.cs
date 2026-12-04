using System;
using OmniPOS.Wpf.Core;
using OmniPOS.Wpf.Localization;
using OmniPOS.Wpf.Models;
using OmniPOS.Wpf.Services;

namespace OmniPOS.Wpf.ViewModels;

public sealed class AuthViewModel : ObservableObject
{
    private readonly PosService _service;
    private readonly MainViewModel _main;

    private bool _needsSetup;
    public bool NeedsSetup
    {
        get => _needsSetup;
        private set => SetProperty(ref _needsSetup, value);
    }

    private string _storeTitle = "OmniPOS Market";
    public string StoreTitle
    {
        get => _storeTitle;
        private set => SetProperty(ref _storeTitle, value);
    }

    private string _storeNameInput = "OmniPOS Market";
    public string StoreNameInput
    {
        get => _storeNameInput;
        set => SetProperty(ref _storeNameInput, value);
    }

    private string _fullNameInput = "";
    public string FullNameInput
    {
        get => _fullNameInput;
        set => SetProperty(ref _fullNameInput, value);
    }

    private string _usernameInput = "";
    public string UsernameInput
    {
        get => _usernameInput;
        set => SetProperty(ref _usernameInput, value);
    }

    private string _passwordInput = "";
    public string PasswordInput
    {
        get => _passwordInput;
        set => SetProperty(ref _passwordInput, value);
    }

    private bool _seedCatalog = true;
    public bool SeedCatalog
    {
        get => _seedCatalog;
        set => SetProperty(ref _seedCatalog, value);
    }

    private bool _rememberMe = true;
    public bool RememberMe
    {
        get => _rememberMe;
        set => SetProperty(ref _rememberMe, value);
    }

    private string? _errorMessage;
    public string? ErrorMessage
    {
        get => _errorMessage;
        set
        {
            if (SetProperty(ref _errorMessage, value))
                OnPropertyChanged(nameof(HasError));
        }
    }

    public bool HasError => !string.IsNullOrWhiteSpace(ErrorMessage);

    public RelayCommand SubmitCommand { get; }
    public RelayCommand ForgotPasswordCommand { get; }

    public AuthViewModel(PosService service, MainViewModel main)
    {
        _service = service;
        _main = main;
        SubmitCommand = new RelayCommand(Submit);
        ForgotPasswordCommand = new RelayCommand(() =>
        {
            ErrorMessage = TranslationService.Instance.IsArabic
                ? "يرجى التواصل مع مدير النظام لإعادة تعيين كلمة المرور من شاشة المستخدمين."
                : "Veuillez contacter l'administrateur pour réinitialiser votre mot de passe.";
        });
        RefreshSetupState();
    }

    public void RefreshSetupState()
    {
        var (needsSetup, storeName) = _service.GetSetupStatus();
        NeedsSetup = needsSetup;
        StoreTitle = storeName;
        if (needsSetup) StoreNameInput = storeName;
        if (!RememberMe) UsernameInput = "";
        PasswordInput = "";
        ErrorMessage = null;
    }

    private void Submit()
    {
        ErrorMessage = null;
        try
        {
            if (NeedsSetup)
            {
                var admin = _service.BootstrapAdmin(
                    UsernameInput,
                    FullNameInput,
                    PasswordInput,
                    StoreNameInput,
                    TranslationService.Instance.CurrentLanguage,
                    SeedCatalog);
                _main.OnAuthenticated(admin);
            }
            else
            {
                var user = _service.AuthenticateUser(UsernameInput, PasswordInput);
                _main.OnAuthenticated(user);
            }
        }
        catch (Exception ex)
        {
            ErrorMessage = ex.Message;
        }
    }
}
