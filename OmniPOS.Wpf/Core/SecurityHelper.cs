using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using System.Text.RegularExpressions;
using OmniPOS.Wpf.Models;

namespace OmniPOS.Wpf.Core;

public static class SecurityHelper
{
    public static readonly IReadOnlyDictionary<UserRole, IReadOnlyList<string>> RolePermissions =
        new Dictionary<UserRole, IReadOnlyList<string>>
        {
            [UserRole.Admin] = new[]
            {
                PermissionKeys.DashboardView,
                PermissionKeys.PosSell,
                PermissionKeys.InvoicesView,
                PermissionKeys.InvoicesReprint,
                PermissionKeys.ProductsView,
                PermissionKeys.ProductsManage,
                PermissionKeys.ProductsEditPrice,
                PermissionKeys.InventoryView,
                PermissionKeys.InventoryAdjust,
                PermissionKeys.ReturnsCreate,
                PermissionKeys.ReturnsView,
                PermissionKeys.SuppliersView,
                PermissionKeys.SuppliersManage,
                PermissionKeys.PurchasesView,
                PermissionKeys.PurchasesCreate,
                PermissionKeys.ExpensesView,
                PermissionKeys.ExpensesManage,
                PermissionKeys.CashManage,
                PermissionKeys.CashHistory,
                PermissionKeys.ReportsView,
                PermissionKeys.ReportsExport,
                PermissionKeys.UsersManage,
                PermissionKeys.SettingsManage,
                PermissionKeys.BackupManage,
                PermissionKeys.AuditView,
            },
            [UserRole.Manager] = new[]
            {
                PermissionKeys.DashboardView,
                PermissionKeys.PosSell,
                PermissionKeys.InvoicesView,
                PermissionKeys.InvoicesReprint,
                PermissionKeys.ProductsView,
                PermissionKeys.ProductsManage,
                PermissionKeys.ProductsEditPrice,
                PermissionKeys.InventoryView,
                PermissionKeys.InventoryAdjust,
                PermissionKeys.ReturnsCreate,
                PermissionKeys.ReturnsView,
                PermissionKeys.SuppliersView,
                PermissionKeys.SuppliersManage,
                PermissionKeys.PurchasesView,
                PermissionKeys.PurchasesCreate,
                PermissionKeys.ExpensesView,
                PermissionKeys.ExpensesManage,
                PermissionKeys.CashManage,
                PermissionKeys.CashHistory,
                PermissionKeys.ReportsView,
                PermissionKeys.ReportsExport,
                PermissionKeys.AuditView,
            },
            [UserRole.Cashier] = new[]
            {
                PermissionKeys.PosSell,
                PermissionKeys.InvoicesView,
                PermissionKeys.InvoicesReprint,
                PermissionKeys.ProductsView,
                PermissionKeys.ReturnsCreate,
                PermissionKeys.ReturnsView,
                PermissionKeys.CashManage,
            },
            [UserRole.InventoryManager] = new[]
            {
                PermissionKeys.DashboardView,
                PermissionKeys.ProductsView,
                PermissionKeys.ProductsManage,
                PermissionKeys.ProductsEditPrice,
                PermissionKeys.InventoryView,
                PermissionKeys.InventoryAdjust,
                PermissionKeys.SuppliersView,
                PermissionKeys.SuppliersManage,
                PermissionKeys.PurchasesView,
                PermissionKeys.PurchasesCreate,
                PermissionKeys.ReportsView,
                PermissionKeys.ReportsExport,
            },
        };

    public static bool HasPermission(UserRole role, string permission)
    {
        return RolePermissions.TryGetValue(role, out var perms) && perms.Contains(permission);
    }

    public static string RoleToDbString(UserRole role) => role switch
    {
        UserRole.Admin => "admin",
        UserRole.Manager => "manager",
        UserRole.Cashier => "cashier",
        UserRole.InventoryManager => "inventory_manager",
        _ => "cashier"
    };

    public static UserRole ParseRole(string? role) => (role ?? string.Empty).Trim().ToLowerInvariant() switch
    {
        "admin" => UserRole.Admin,
        "manager" => UserRole.Manager,
        "cashier" => UserRole.Cashier,
        "inventory_manager" => UserRole.InventoryManager,
        _ => UserRole.Cashier
    };

    public static string HashPassword(string password)
    {
        byte[] salt = RandomNumberGenerator.GetBytes(16);
        byte[] derived = Rfc2898DeriveBytes.Pbkdf2(password, salt, 100_000, HashAlgorithmName.SHA256, 32);
        return $"pbkdf2:{Convert.ToHexString(salt).ToLowerInvariant()}:{Convert.ToHexString(derived).ToLowerInvariant()}";
    }

    public static bool VerifyPassword(string password, string storedHash)
    {
        if (string.IsNullOrWhiteSpace(storedHash)) return false;

        if (storedHash.StartsWith("pbkdf2:", StringComparison.OrdinalIgnoreCase))
        {
            var parts = storedHash.Split(':');
            if (parts.Length != 3) return false;
            try
            {
                byte[] salt = Convert.FromHexString(parts[1]);
                byte[] expected = Convert.FromHexString(parts[2]);
                byte[] actual = Rfc2898DeriveBytes.Pbkdf2(password, salt, 100_000, HashAlgorithmName.SHA256, expected.Length);
                return CryptographicOperations.FixedTimeEquals(actual, expected);
            }
            catch
            {
                return false;
            }
        }

        // Fallback check for plain SHA256 if ever migrated externally
        return false;
    }

    public static string ResolveSafeBackupPath(string baseDir, string filename)
    {
        string rawName = Path.GetFileName(filename ?? string.Empty);
        string cleanName = Regex.Replace(rawName, @"[^a-zA-Z0-9._-]", "");
        if (string.IsNullOrWhiteSpace(cleanName) || !cleanName.EndsWith(".db", StringComparison.OrdinalIgnoreCase))
        {
            throw new InvalidOperationException("Invalid backup filename");
        }

        string resolvedBase = Path.GetFullPath(baseDir);
        string resolvedTarget = Path.GetFullPath(Path.Combine(resolvedBase, cleanName));
        string baseWithSep = resolvedBase.EndsWith(Path.DirectorySeparatorChar)
            ? resolvedBase
            : resolvedBase + Path.DirectorySeparatorChar;

        if (!resolvedTarget.StartsWith(baseWithSep, StringComparison.OrdinalIgnoreCase))
        {
            throw new InvalidOperationException("Path traversal rejected");
        }

        return resolvedTarget;
    }
}
