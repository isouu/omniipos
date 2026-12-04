using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using System.Reflection;
using OmniPOS.Wpf.Core;
using OmniPOS.Wpf.Localization;
using OmniPOS.Wpf.Models;

namespace OmniPOS.Wpf.ViewModels;

public sealed class RolePermissionMatrixRow
{
    public string PermissionKey { get; init; } = string.Empty;
    public bool AdminAllowed { get; init; }
    public bool ManagerAllowed { get; init; }
    public bool CashierAllowed { get; init; }
    public bool InventoryAllowed { get; init; }
}

public sealed class UsersViewModel : ObservableObject
{
    private readonly MainViewModel _main;
    public bool CanManageUsers => _main.HasPerm(PermissionKeys.UsersManage);
    public bool CanViewAudit => _main.HasPerm(PermissionKeys.AuditView);

    private bool _isUserModalOpen;
    public bool IsUserModalOpen { get => _isUserModalOpen; set => SetProperty(ref _isUserModalOpen, value); }
    private long? _editingUserId;
    public bool IsEditingUser => _editingUserId.HasValue;

    private string _formUsername = "";
    public string FormUsername { get => _formUsername; set => SetProperty(ref _formUsername, value); }
    private string _formFullName = "";
    public string FormFullName { get => _formFullName; set => SetProperty(ref _formFullName, value); }
    private string _formPassword = "";
    public string FormPassword { get => _formPassword; set => SetProperty(ref _formPassword, value); }
    private UserRole _formRole = UserRole.Cashier;
    public UserRole FormRole { get => _formRole; set => SetProperty(ref _formRole, value); }
    private bool _formIsActive = true;
    public bool FormIsActive { get => _formIsActive; set => SetProperty(ref _formIsActive, value); }

    public UserRole[] AvailableRoles { get; } = new[]
    {
        UserRole.Admin, UserRole.Manager, UserRole.Cashier, UserRole.InventoryManager
    };

    public ObservableCollection<User> Users { get; } = new();
    public ObservableCollection<AuditLog> AuditLogs { get; } = new();
    public ObservableCollection<RolePermissionMatrixRow> PermissionMatrix { get; } = new();

    public RelayCommand RefreshCommand { get; }
    public RelayCommand OpenNewUserCommand { get; }
    public RelayCommand<User> EditUserCommand { get; }
    public RelayCommand CloseUserModalCommand { get; }
    public RelayCommand SaveUserCommand { get; }

    public UsersViewModel(MainViewModel main)
    {
        _main = main;
        RefreshCommand = new RelayCommand(Load);
        OpenNewUserCommand = new RelayCommand(OpenNew);
        EditUserCommand = new RelayCommand<User>(OpenEdit);
        CloseUserModalCommand = new RelayCommand(() => IsUserModalOpen = false);
        SaveUserCommand = new RelayCommand(SaveUser);
        BuildPermissionMatrix();
        Load();
    }

    private void BuildPermissionMatrix()
    {
        PermissionMatrix.Clear();
        var keys = typeof(PermissionKeys)
            .GetFields(BindingFlags.Public | BindingFlags.Static | BindingFlags.FlattenHierarchy)
            .Where(f => f.IsLiteral && !f.IsInitOnly && f.FieldType == typeof(string))
            .Select(f => f.GetRawConstantValue()?.ToString())
            .Where(v => !string.IsNullOrWhiteSpace(v))
            .Cast<string>()
            .ToList();

        foreach (string key in keys)
        {
            PermissionMatrix.Add(new RolePermissionMatrixRow
            {
                PermissionKey = key,
                AdminAllowed = SecurityHelper.HasPermission(UserRole.Admin, key),
                ManagerAllowed = SecurityHelper.HasPermission(UserRole.Manager, key),
                CashierAllowed = SecurityHelper.HasPermission(UserRole.Cashier, key),
                InventoryAllowed = SecurityHelper.HasPermission(UserRole.InventoryManager, key),
            });
        }
    }

    public void Load()
    {
        Users.Clear();
        if (CanManageUsers)
        {
            foreach (var u in _main.Service.ListUsers()) Users.Add(u);
        }

        AuditLogs.Clear();
        if (CanViewAudit)
        {
            foreach (var l in _main.Service.ListAuditLogs(200)) AuditLogs.Add(l);
        }
    }

    private void OpenNew()
    {
        if (!CanManageUsers) return;
        _editingUserId = null;
        OnPropertyChanged(nameof(IsEditingUser));
        FormUsername = "";
        FormFullName = "";
        FormPassword = "";
        FormRole = UserRole.Cashier;
        FormIsActive = true;
        IsUserModalOpen = true;
    }

    private void OpenEdit(User? u)
    {
        if (u == null || !CanManageUsers) return;
        _editingUserId = u.Id;
        OnPropertyChanged(nameof(IsEditingUser));
        FormUsername = u.Username;
        FormFullName = u.FullName;
        FormPassword = "";
        FormRole = u.Role;
        FormIsActive = u.IsActive;
        IsUserModalOpen = true;
    }

    private void SaveUser()
    {
        if (_main.CurrentUser == null || !CanManageUsers) return;
        try
        {
            if (_editingUserId.HasValue)
            {
                _main.Service.UpdateUser(_main.CurrentUser, _editingUserId.Value, FormFullName, FormRole, FormIsActive, FormPassword);
            }
            else
            {
                _main.Service.CreateUser(_main.CurrentUser, FormUsername, FormFullName, FormPassword, FormRole);
            }
            IsUserModalOpen = false;
            Load();
            _main.ShowToast(TranslationService.Instance.T.SaveBtn);
        }
        catch (Exception ex)
        {
            _main.ShowToast(ex.Message, isError: true);
        }
    }
}
