using System.Collections.Generic;

namespace OmniPOS.Wpf.Models;

public enum AppLanguage
{
    Fr,
    Ar
}

public enum UserRole
{
    Admin,
    Manager,
    Cashier,
    InventoryManager
}

public enum NavPage
{
    Dashboard,
    Pos,
    Invoices,
    Products,
    Inventory,
    Returns,
    Suppliers,
    Purchases,
    Expenses,
    CashRegister,
    Reports,
    Users,
    Settings,
    About
}

public static class PermissionKeys
{
    public const string DashboardView = "dashboard.view";
    public const string PosSell = "pos.sell";
    public const string InvoicesView = "invoices.view";
    public const string InvoicesReprint = "invoices.reprint";
    public const string ProductsView = "products.view";
    public const string ProductsManage = "products.manage";
    public const string ProductsEditPrice = "products.edit_price";
    public const string InventoryView = "inventory.view";
    public const string InventoryAdjust = "inventory.adjust";
    public const string ReturnsCreate = "returns.create";
    public const string ReturnsView = "returns.view";
    public const string SuppliersView = "suppliers.view";
    public const string SuppliersManage = "suppliers.manage";
    public const string PurchasesView = "purchases.view";
    public const string PurchasesCreate = "purchases.create";
    public const string ExpensesView = "expenses.view";
    public const string ExpensesManage = "expenses.manage";
    public const string CashManage = "cash.manage";
    public const string CashHistory = "cash.history";
    public const string ReportsView = "reports.view";
    public const string ReportsExport = "reports.export";
    public const string UsersManage = "users.manage";
    public const string SettingsManage = "settings.manage";
    public const string BackupManage = "backup.manage";
    public const string AuditView = "audit.view";
}

public sealed class User
{
    public long Id { get; set; }
    public string Username { get; set; } = string.Empty;
    public string FullName { get; set; } = string.Empty;
    public UserRole Role { get; set; } = UserRole.Cashier;
    public bool IsActive { get; set; } = true;
    public string CreatedAt { get; set; } = string.Empty;
    public string UpdatedAt { get; set; } = string.Empty;
}

public sealed class Category
{
    public long Id { get; set; }
    public string NameFr { get; set; } = string.Empty;
    public string NameAr { get; set; } = string.Empty;
    public string CreatedAt { get; set; } = string.Empty;
}

public sealed class Product
{
    public long Id { get; set; }
    public string NameFr { get; set; } = string.Empty;
    public string NameAr { get; set; } = string.Empty;
    public long? CategoryId { get; set; }
    public string? CategoryNameFr { get; set; }
    public string? CategoryNameAr { get; set; }
    public string? Description { get; set; }
    public string? UnitBarcode { get; set; }
    public List<string> ExtraBarcodes { get; set; } = new();
    public long PurchasePriceCents { get; set; }
    public long UnitSellingPriceCents { get; set; }
    public bool HasPack { get; set; }
    public string? PackBarcode { get; set; }
    public long? PackSellingPriceCents { get; set; }
    public int UnitsPerPack { get; set; } = 1;
    public double MinStockQty { get; set; } = 5;
    public double StockQty { get; set; }
    public double DamagedQty { get; set; }
    public bool AllowDecimal { get; set; }
    public string? ExpirationDate { get; set; }
    public bool IsActive { get; set; } = true;
    public bool IsFavorite { get; set; }
    public string CreatedAt { get; set; } = string.Empty;
    public string UpdatedAt { get; set; } = string.Empty;
}

public sealed class ProductInput
{
    public string NameFr { get; set; } = string.Empty;
    public string NameAr { get; set; } = string.Empty;
    public long? CategoryId { get; set; }
    public string? Description { get; set; }
    public string? UnitBarcode { get; set; }
    public List<string>? ExtraBarcodes { get; set; }
    public long PurchasePriceCents { get; set; }
    public long UnitSellingPriceCents { get; set; }
    public bool HasPack { get; set; }
    public string? PackBarcode { get; set; }
    public long? PackSellingPriceCents { get; set; }
    public int UnitsPerPack { get; set; } = 1;
    public double MinStockQty { get; set; } = 5;
    public double InitialStockQty { get; set; }
    public bool AllowDecimal { get; set; }
    public string? ExpirationDate { get; set; }
    public bool IsActive { get; set; } = true;
    public bool IsFavorite { get; set; }
}

public sealed class BarcodeMatchResult
{
    public Product Product { get; set; } = new();
    public string MatchedAs { get; set; } = "unit"; // "unit" | "pack"
}

public sealed class StockMovement
{
    public long Id { get; set; }
    public long ProductId { get; set; }
    public string? ProductNameFr { get; set; }
    public string? ProductNameAr { get; set; }
    public string MovementType { get; set; } = string.Empty;
    public double QuantityDelta { get; set; }
    public double PreviousStock { get; set; }
    public double NewStock { get; set; }
    public string? ReferenceType { get; set; }
    public long? ReferenceId { get; set; }
    public long UserId { get; set; }
    public string UserNameSnapshot { get; set; } = string.Empty;
    public string? Notes { get; set; }
    public string CreatedAt { get; set; } = string.Empty;
}

public sealed class InventoryStockItem
{
    public long Id { get; set; }
    public string NameFr { get; set; } = string.Empty;
    public string NameAr { get; set; } = string.Empty;
    public string? UnitBarcode { get; set; }
    public string? PackBarcode { get; set; }
    public long PurchasePriceCents { get; set; }
    public long UnitSellingPriceCents { get; set; }
    public double MinStockQty { get; set; }
    public double StockQty { get; set; }
    public double DamagedQty { get; set; }
    public bool AllowDecimal { get; set; }
    public string? ExpirationDate { get; set; }
}

public sealed class InventoryStockSummary
{
    public long TotalCostValuationCents { get; set; }
    public long TotalRetailValuationCents { get; set; }
    public int LowStockCount { get; set; }
    public int TotalProducts { get; set; }
}

public sealed class PaginatedInventoryStock
{
    public InventoryStockSummary Summary { get; set; } = new();
    public List<InventoryStockItem> Items { get; set; } = new();
    public int Total { get; set; }
    public int Page { get; set; }
    public int PageSize { get; set; }
    public int TotalPages { get; set; }
}

public sealed class PaginatedStockMovements
{
    public List<StockMovement> Items { get; set; } = new();
    public int Total { get; set; }
    public int Page { get; set; }
    public int PageSize { get; set; }
    public int TotalPages { get; set; }
}

public sealed class Supplier
{
    public long Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string? Phone { get; set; }
    public string? Address { get; set; }
    public string? Email { get; set; }
    public string? Notes { get; set; }
    public long OpeningBalanceCents { get; set; }
    public long CurrentBalanceCents { get; set; }
    public bool IsActive { get; set; } = true;
    public string CreatedAt { get; set; } = string.Empty;
}

public sealed class PurchaseItem
{
    public long Id { get; set; }
    public long PurchaseInvoiceId { get; set; }
    public long? ProductId { get; set; }
    public string ProductNameSnapshot { get; set; } = string.Empty;
    public double Qty { get; set; }
    public long UnitCostCents { get; set; }
    public long LineTotalCents { get; set; }
}

public sealed class PurchaseInvoice
{
    public long Id { get; set; }
    public string InvoiceNumber { get; set; } = string.Empty;
    public long SupplierId { get; set; }
    public string? SupplierName { get; set; }
    public string? SupplierRef { get; set; }
    public long UserId { get; set; }
    public string? UserName { get; set; }
    public long TotalCents { get; set; }
    public long PaidCents { get; set; }
    public long RemainingCents { get; set; }
    public string CostingPolicy { get; set; } = "last_cost";
    public string Status { get; set; } = "unpaid"; // paid | partial | unpaid
    public string InvoiceDate { get; set; } = string.Empty;
    public string? Notes { get; set; }
    public string CreatedAt { get; set; } = string.Empty;
    public List<PurchaseItem> Items { get; set; } = new();
}

public sealed class SupplierPayment
{
    public long Id { get; set; }
    public long SupplierId { get; set; }
    public string? SupplierName { get; set; }
    public long? PurchaseInvoiceId { get; set; }
    public string? InvoiceNumber { get; set; }
    public long UserId { get; set; }
    public string? UserName { get; set; }
    public long? CashSessionId { get; set; }
    public long AmountCents { get; set; }
    public string PaymentDate { get; set; } = string.Empty;
    public string? Notes { get; set; }
    public string CreatedAt { get; set; } = string.Empty;
}

public sealed class SupplierStatement
{
    public Supplier Supplier { get; set; } = new();
    public List<PurchaseInvoice> Invoices { get; set; } = new();
    public List<SupplierPayment> Payments { get; set; } = new();
}

public sealed class SaleItem
{
    public long Id { get; set; }
    public long SaleId { get; set; }
    public long? ProductId { get; set; }
    public string ProductNameSnapshot { get; set; } = string.Empty;
    public string? BarcodeScanned { get; set; }
    public bool IsPack { get; set; }
    public int UnitsPerPackSnapshot { get; set; } = 1;
    public double Qty { get; set; }
    public double BaseUnitsDeducted { get; set; }
    public long UnitPriceCents { get; set; }
    public long UnitCostCentsSnapshot { get; set; }
    public long LineTotalCents { get; set; }
}

public sealed class SaleInvoice
{
    public long Id { get; set; }
    public string InvoiceNumber { get; set; } = string.Empty;
    public long UserId { get; set; }
    public string CashierNameSnapshot { get; set; } = string.Empty;
    public long? CashSessionId { get; set; }
    public long TotalCents { get; set; }
    public long AmountReceivedCents { get; set; }
    public long ChangeCents { get; set; }
    public string PaymentMethod { get; set; } = "cash";
    public string CreatedAt { get; set; } = string.Empty;
    public List<SaleItem> Items { get; set; } = new();
}

public sealed class ReturnItem
{
    public long Id { get; set; }
    public long ReturnInvoiceId { get; set; }
    public long? ProductId { get; set; }
    public string ProductNameSnapshot { get; set; } = string.Empty;
    public double Qty { get; set; }
    public long UnitPriceCents { get; set; }
    public long LineTotalCents { get; set; }
    public string Condition { get; set; } = "sellable"; // sellable | damaged
}

public sealed class ReturnInvoice
{
    public long Id { get; set; }
    public string ReturnNumber { get; set; } = string.Empty;
    public long UserId { get; set; }
    public string UserNameSnapshot { get; set; } = string.Empty;
    public long? CashSessionId { get; set; }
    public long TotalCents { get; set; }
    public string? Notes { get; set; }
    public string CreatedAt { get; set; } = string.Empty;
    public List<ReturnItem> Items { get; set; } = new();
}

public sealed class Expense
{
    public long Id { get; set; }
    public string Category { get; set; } = "other";
    public long AmountCents { get; set; }
    public string Description { get; set; } = string.Empty;
    public string ExpenseDate { get; set; } = string.Empty;
    public long UserId { get; set; }
    public string? UserName { get; set; }
    public long? CashSessionId { get; set; }
    public long? SupplierPaymentId { get; set; }
    public string CreatedAt { get; set; } = string.Empty;
}

public class CashSession
{
    public long Id { get; set; }
    public long UserId { get; set; }
    public string UserNameSnapshot { get; set; } = string.Empty;
    public string OpenedAt { get; set; } = string.Empty;
    public string? ClosedAt { get; set; }
    public long OpeningCashCents { get; set; }
    public long OpeningFloatCents { get; set; }
    public long CashSalesCents { get; set; }
    public long CashReturnsCents { get; set; }
    public long CashExpensesCents { get; set; }
    public long SupplierPaymentsCents { get; set; }
    public long ExpectedCashCents { get; set; }
    public long? ActualCashCents { get; set; }
    public long? DifferenceCents { get; set; }
    public string Status { get; set; } = "open"; // open | closed
    public string? Notes { get; set; }
}

public sealed class CashSessionReport : CashSession
{
    public int SalesCount { get; set; }
    public int ReturnsCount { get; set; }
    public int ExpensesCount { get; set; }
    public long NetSalesCents { get; set; }
    public long CogsCents { get; set; }
    public long GrossProfitCents { get; set; }
}

public sealed class ApplicationSettings
{
    public string StoreName { get; set; } = "OmniPOS Market";
    public string StoreAddress { get; set; } = "Alger, Algérie";
    public string StorePhone { get; set; } = "+213 550 00 00 00";
    public string StoreLogoUrl { get; set; } = string.Empty;
    public string Currency { get; set; } = "DZD";
    public string DefaultLanguage { get; set; } = "ar";
    public string ReceiptPaperWidth { get; set; } = "80mm";
    public string ReceiptFooterFr { get; set; } = "Merci pour votre visite ! À bientôt.";
    public string ReceiptFooterAr { get; set; } = "شكراً لزيارتكم! نرحب بكم دائماً.";
    public string AllowNegativeStock { get; set; } = "false";
    public string CostingPolicy { get; set; } = "last_cost";
    public string ExpiryAlertDays { get; set; } = "30";
    public string InvoicePrefix { get; set; } = "FAC";
    public string ReturnPrefix { get; set; } = "RET";
    public string PurchasePrefix { get; set; } = "ACH";
    public string AutoBackupEnabled { get; set; } = "true";
    public string AutoBackupIntervalHours { get; set; } = "24";
    public string UpdateManifestUrl { get; set; } = string.Empty;
}

public sealed class AuditLog
{
    public long Id { get; set; }
    public long? UserId { get; set; }
    public string UsernameSnapshot { get; set; } = string.Empty;
    public string Action { get; set; } = string.Empty;
    public string EntityType { get; set; } = string.Empty;
    public string? EntityId { get; set; }
    public string? DetailsJson { get; set; }
    public string CreatedAt { get; set; } = string.Empty;
}

public sealed class BackupEntry
{
    public long Id { get; set; }
    public string Filename { get; set; } = string.Empty;
    public string FilePath { get; set; } = string.Empty;
    public long SizeBytes { get; set; }
    public string CreatedBy { get; set; } = string.Empty;
    public string Status { get; set; } = string.Empty;
    public string CreatedAt { get; set; } = string.Empty;
}

public sealed class CsvImportError
{
    public int RowNumber { get; set; }
    public string Name { get; set; } = string.Empty;
    public string? Barcode { get; set; }
    public string Reason { get; set; } = string.Empty;
}

public sealed class CsvImportResult
{
    public int TotalRows { get; set; }
    public int Created { get; set; }
    public int Updated { get; set; }
    public int Skipped { get; set; }
    public int CategoriesCreated { get; set; }
    public int TotalErrors { get; set; }
    public List<CsvImportError> Errors { get; set; } = new();
}

public sealed class DashboardKpis
{
    public long TotalSalesCents { get; set; }
    public long TotalReturnsCents { get; set; }
    public long NetSalesCents { get; set; }
    public long TotalPurchaseCostCents { get; set; }
    public long PaidPurchaseCostCents { get; set; }
    public long CogsCents { get; set; }
    public long GrossProfitCents { get; set; }
    public long TotalExpensesCents { get; set; }
    public int SalesCount { get; set; }
    public int ReturnsCount { get; set; }
    public int TotalProducts { get; set; }
    public int LowStockCount { get; set; }
    public int OutOfStockCount { get; set; }
    public int ExpiringCount { get; set; }
}

public sealed class BestSellingItem
{
    public long ProductId { get; set; }
    public string ProductName { get; set; } = string.Empty;
    public string NameFr { get; set; } = string.Empty;
    public string NameAr { get; set; } = string.Empty;
    public double TotalUnits { get; set; }
    public long TotalRevenueCents { get; set; }
}

public sealed class LowStockAlertItem
{
    public long Id { get; set; }
    public string NameFr { get; set; } = string.Empty;
    public string NameAr { get; set; } = string.Empty;
    public double StockQty { get; set; }
    public double MinStockQty { get; set; }
}

public sealed class ExpiringAlertItem
{
    public long Id { get; set; }
    public string NameFr { get; set; } = string.Empty;
    public string NameAr { get; set; } = string.Empty;
    public string ExpirationDate { get; set; } = string.Empty;
    public double StockQty { get; set; }
}

public sealed class DailySalesPoint
{
    public string Day { get; set; } = string.Empty;
    public long SalesCents { get; set; }
    public int InvoiceCount { get; set; }
}

public sealed class MonthlySalesPoint
{
    public string Month { get; set; } = string.Empty;
    public long SalesCents { get; set; }
}

public sealed class DashboardMetrics
{
    public string Mode { get; set; } = "today";
    public string RangeStart { get; set; } = string.Empty;
    public string RangeEnd { get; set; } = string.Empty;
    public DashboardKpis Kpis { get; set; } = new();
    public List<LowStockAlertItem> LowStockProducts { get; set; } = new();
    public List<ExpiringAlertItem> ExpiringProducts { get; set; } = new();
    public List<BestSellingItem> BestSelling { get; set; } = new();
    public List<SaleInvoice> RecentSales { get; set; } = new();
    public List<DailySalesPoint> DailyChart { get; set; } = new();
    public List<MonthlySalesPoint> MonthlyChart { get; set; } = new();
    public CashSession? ActiveCashSession { get; set; }
}

public sealed class SalesByProductRow
{
    public long ProductId { get; set; }
    public string NameFr { get; set; } = string.Empty;
    public string NameAr { get; set; } = string.Empty;
    public string? CategoryFr { get; set; }
    public string? CategoryAr { get; set; }
    public double UnitsSold { get; set; }
    public long RevenueCents { get; set; }
    public long CogsCents { get; set; }
    public long ProfitCents { get; set; }
}

public sealed class SalesByCategoryRow
{
    public long CategoryId { get; set; }
    public string CategoryFr { get; set; } = string.Empty;
    public string CategoryAr { get; set; } = string.Empty;
    public double UnitsSold { get; set; }
    public long RevenueCents { get; set; }
}

public sealed class SalesByCashierRow
{
    public long UserId { get; set; }
    public string CashierName { get; set; } = string.Empty;
    public int InvoiceCount { get; set; }
    public long RevenueCents { get; set; }
}

public sealed class InventoryValuationRow
{
    public long Id { get; set; }
    public string NameFr { get; set; } = string.Empty;
    public string NameAr { get; set; } = string.Empty;
    public double StockQty { get; set; }
    public double DamagedQty { get; set; }
    public double MinStockQty { get; set; }
    public long PurchasePriceCents { get; set; }
    public long UnitSellingPriceCents { get; set; }
    public string? ExpirationDate { get; set; }
    public long CostValueCents { get; set; }
    public long RetailValueCents { get; set; }
}

public sealed class ExpenseCategorySummaryRow
{
    public string Category { get; set; } = string.Empty;
    public int ExpenseCount { get; set; }
    public long TotalCents { get; set; }
}

public sealed class ReportsBundle
{
    public DashboardKpis Summary { get; set; } = new();
    public List<SalesByProductRow> SalesByProduct { get; set; } = new();
    public List<SalesByCategoryRow> SalesByCategory { get; set; } = new();
    public List<SalesByCashierRow> SalesByCashier { get; set; } = new();
    public List<InventoryValuationRow> InventoryValuation { get; set; } = new();
    public List<PurchaseInvoice> PurchasesReport { get; set; } = new();
    public List<SupplierPayment> SupplierPaymentsReport { get; set; } = new();
    public List<Supplier> SupplierBalances { get; set; } = new();
    public List<CashSessionReport> CashSessions { get; set; } = new();
    public List<Expense> ExpensesReport { get; set; } = new();
    public List<ExpenseCategorySummaryRow> ExpensesByCategory { get; set; } = new();
}
