using System;
using System.Collections.Generic;
using System.IO;
using OmniPOS.Wpf.Core;
using OmniPOS.Wpf.Models;
using OmniPOS.Wpf.Services;
using Xunit;

namespace OmniPOS.Tests;

public sealed class PosServiceTests : IDisposable
{
    private readonly string _tempDir;
    private readonly PosService _service;
    private readonly User _admin;

    public PosServiceTests()
    {
        _tempDir = Path.Combine(Path.GetTempPath(), $"omnipos_wpf_test_{Guid.NewGuid():N}");
        Directory.CreateDirectory(_tempDir);
        string dbPath = Path.Combine(_tempDir, "test_omnipos.db");
        string backupDir = Path.Combine(_tempDir, "backups");
        _service = new PosService(dbPath, backupDir);
        _admin = _service.BootstrapAdmin("admin", "Store Admin", "Secret123!", "Test Market", AppLanguage.Fr, seedCatalog: false);
    }

    public void Dispose()
    {
        _service.Dispose();
        if (Directory.Exists(_tempDir))
        {
            try { Directory.Delete(_tempDir, recursive: true); } catch { }
        }
    }

    [Fact]
    public void AuthAndRbacMatrix_EnforcesRolesCorrectly()
    {
        var (needsSetup, storeName) = _service.GetSetupStatus();
        Assert.False(needsSetup);
        Assert.Equal("Test Market", storeName);

        var loggedIn = _service.AuthenticateUser("admin", "Secret123!");
        Assert.Equal(UserRole.Admin, loggedIn.Role);

        Assert.Throws<AppException>(() => _service.AuthenticateUser("admin", "WrongPassword"));

        var cashier = _service.CreateUser(_admin, "cashier1", "Cashier One", "Pass1234", UserRole.Cashier);
        Assert.True(SecurityHelper.HasPermission(cashier.Role, PermissionKeys.PosSell));
        Assert.False(SecurityHelper.HasPermission(cashier.Role, PermissionKeys.ProductsEditPrice));
        Assert.False(SecurityHelper.HasPermission(cashier.Role, PermissionKeys.SettingsManage));
    }

    [Fact]
    public void TieredPackPricing_CalculatesExactMultiplesAndRemainder()
    {
        var product = new Product
        {
            Id = 1,
            NameFr = "Eau 1.5L",
            UnitSellingPriceCents = 3500, // 35 DA
            HasPack = true,
            UnitsPerPack = 6,
            PackSellingPriceCents = 20000 // 200 DA per 6
        };

        var p1 = PosCartLogic.CalculateTieredLinePricing(product, 5);
        Assert.Equal(17500, p1.LineTotalCents);
        Assert.Equal(0, p1.PacksCount);

        var p2 = PosCartLogic.CalculateTieredLinePricing(product, 6);
        Assert.Equal(20000, p2.LineTotalCents);
        Assert.Equal(1, p2.PacksCount);

        var p3 = PosCartLogic.CalculateTieredLinePricing(product, 8);
        Assert.Equal(27000, p3.LineTotalCents); // 200 + 2 * 35 = 270 DA
        Assert.Equal(1, p3.PacksCount);
        Assert.Equal(2, p3.RemainderUnits);
    }

    [Fact]
    public void SaleReturnAndCashSessionExpectedFormula_WorkEndToEnd()
    {
        var prod = _service.CreateProduct(_admin, new ProductInput
        {
            NameFr = "Lait 1L",
            NameAr = "حليب",
            UnitBarcode = "613000000001",
            PurchasePriceCents = 10000,
            UnitSellingPriceCents = 13500,
            HasPack = true,
            PackBarcode = "613000000006",
            PackSellingPriceCents = 150000,
            UnitsPerPack = 12,
            InitialStockQty = 50
        });

        var session = _service.OpenCashSession(_admin, openingCashCents: 100000, openingFloatCents: 20000);
        Assert.Equal(120000, PosService.ComputeExpectedCash(session));

        // Sell 1 pack (12 base units = 1500 DA) + 2 units (270 DA) = 1770 DA
        var sale = _service.CreateSale(_admin, new List<PosService.SaleLineInput>
        {
            new() { ProductId = prod.Id, Qty = 1, IsPack = true, BarcodeScanned = "613000000006" },
            new() { ProductId = prod.Id, Qty = 2, IsPack = false, BarcodeScanned = "613000000001" }
        }, amountReceivedCents: 200000);

        Assert.Equal(177000, sale.TotalCents);
        Assert.Equal(23000, sale.ChangeCents);
        Assert.Equal(36, _service.GetProductById(prod.Id)!.StockQty);

        // Return 1 sellable + 1 damaged
        _service.CreateReturn(_admin, new List<(long, double, string)>
        {
            (prod.Id, 1, "sellable"),
            (prod.Id, 1, "damaged")
        }, "Test return");

        var updatedProd = _service.GetProductById(prod.Id)!;
        Assert.Equal(37, updatedProd.StockQty);
        Assert.Equal(1, updatedProd.DamagedQty);

        // Expense 150 DA from drawer
        _service.CreateExpense(_admin, "transport", 15000, "Delivery", FormatHelper.TodayIso(), deductFromCash: true);

        var active = _service.GetActiveCashSession()!;
        // Expected: 1000 + 200 + 1770 - 270 - 150 = 2550 DA (255000 cents)
        Assert.Equal(255000, PosService.ComputeExpectedCash(active));

        var closed = _service.CloseCashSession(_admin, active.Id, actualCashCents: 260000);
        Assert.Equal(5000, closed.DifferenceCents);
    }

    [Fact]
    public void PurchaseCostingPoliciesAndSupplierBalance_UpdateCorrectly()
    {
        var sup = _service.CreateSupplier(_admin, "Fournisseur Alpha", openingBalanceCents: 50000);
        var prod = _service.CreateProduct(_admin, new ProductInput
        {
            NameFr = "Sucre 1kg",
            PurchasePriceCents = 8000,
            UnitSellingPriceCents = 9500,
            InitialStockQty = 10
        });

        // Switch costing policy to weighted_average: (10*8000 + 10*10000) / 20 = 9000
        var settings = _service.GetSettings();
        settings.CostingPolicy = "weighted_average";
        _service.UpdateSettings(_admin, settings);

        var purchase = _service.CreatePurchaseInvoice(
            _admin,
            sup.Id,
            new List<(long, double, long)> { (prod.Id, 10, 10000) },
            paidCents: 40000,
            payFromCashRegister: false);

        Assert.Equal(100000, purchase.TotalCents);
        Assert.Equal(60000, purchase.RemainingCents);
        Assert.Equal("partial", purchase.Status);
        Assert.Equal(9000, _service.GetProductById(prod.Id)!.PurchasePriceCents);

        var statement = _service.GetSupplierStatement(sup.Id);
        Assert.Equal(110000, statement.Supplier.CurrentBalanceCents); // 500 opening + 600 remaining
    }

    [Fact]
    public void CsvImportAndAdminDataMaintenance_PreserveHistoricalInvoices()
    {
        string csv = "codeart;designation;barcode;purchase_price;sale_price;family;stock_quantity\n" +
                     "001;Café Moulu 250g;613000050001;180;230;Épicerie;25\n" +
                     "002;Thé Vert 100g;613000050002;90;130;Boissons;-4\n";

        var importRes = _service.ImportProductsFromCsv(_admin, csv, canEditPrice: true, clampNegativeStock: false);
        Assert.Equal(2, importRes.Created);
        Assert.Equal(2, importRes.CategoriesCreated);

        var prod1 = _service.FindProductByBarcode("613000050001")!.Product;
        var session = _service.OpenCashSession(_admin, 0);
        var sale = _service.CreateSale(_admin, new List<PosService.SaleLineInput>
        {
            new() { ProductId = prod1.Id, Qty = 2, IsPack = false }
        }, amountReceivedCents: 100000);
        _service.CloseCashSession(_admin, session.Id, 46000);

        int negResetCount = _service.ResetNegativeStockToZero(_admin);
        Assert.Equal(1, negResetCount);

        int deletedCount = _service.DeleteAllProducts(_admin);
        Assert.Equal(2, deletedCount);
        Assert.Empty(_service.ListProducts());

        // Historical invoice & snapshot must remain intact
        var fetchedSale = _service.GetSaleById(sale.Id);
        Assert.Single(fetchedSale.Items);
        Assert.Equal("Café Moulu 250g", fetchedSale.Items[0].ProductNameSnapshot);
    }

    [Fact]
    public void DashboardSessionModeAndBackupRestore_WorkCorrectly()
    {
        var prod = _service.CreateProduct(_admin, new ProductInput
        {
            NameFr = "Biscuit",
            PurchasePriceCents = 2000,
            UnitSellingPriceCents = 3000,
            InitialStockQty = 30
        });

        var s1 = _service.OpenCashSession(_admin, 50000);
        _service.CreateSale(_admin, new List<PosService.SaleLineInput>
        {
            new() { ProductId = prod.Id, Qty = 1, IsPack = false }
        }, 3000);
        _service.CloseCashSession(_admin, s1.Id, 53000);

        var closedDash = _service.GetDashboardMetrics(mode: "session");
        Assert.Equal(0, closedDash.Kpis.TotalSalesCents);

        var backup = _service.CreateDatabaseBackup(_admin, "unit_test");
        Assert.Equal("verified", backup.Status);
        Assert.True(File.Exists(backup.FilePath));

        string restored = _service.RestoreDatabaseFromBackup(backup.Filename, _admin);
        Assert.Equal(backup.Filename, restored);
    }
}
