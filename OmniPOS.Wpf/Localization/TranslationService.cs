using System;
using System.Collections.Generic;
using System.Windows;
using OmniPOS.Wpf.Core;
using OmniPOS.Wpf.Models;

namespace OmniPOS.Wpf.Localization;

public sealed class TranslationBundle
{
    public string AppName { get; init; } = "OmniPOS";
    public string Tagline { get; init; } = "";
    public string InstalledDesktop { get; init; } = "";
    public string LanguageLabel { get; init; } = "";
    public string Arabic { get; init; } = "العربية";
    public string French { get; init; } = "Français";
    public string DarkMode { get; init; } = "";
    public string LightMode { get; init; } = "";
    public string EnterFullscreen { get; init; } = "";
    public string ExitFullscreen { get; init; } = "";
    public string Logout { get; init; } = "";
    public string Login { get; init; } = "";
    public string Username { get; init; } = "";
    public string Password { get; init; } = "";
    public string FullName { get; init; } = "";
    public string StoreName { get; init; } = "";
    public string SetupTitle { get; init; } = "";
    public string SetupSubtitle { get; init; } = "";
    public string SeedCatalogLabel { get; init; } = "";
    public string CreateAdminBtn { get; init; } = "";
    public string SignInBtn { get; init; } = "";
    public string RememberMe { get; init; } = "";
    public string ForgotPassword { get; init; } = "";
    public string WelcomeBack { get; init; } = "";
    public string WelcomeSub { get; init; } = "";
    public string ConfirmTitle { get; init; } = "";
    public string ConfirmBtn { get; init; } = "";
    public string CancelBtn { get; init; } = "";
    public string SaveBtn { get; init; } = "";
    public string CloseBtn { get; init; } = "";
    public string AddBtn { get; init; } = "";
    public string EditBtn { get; init; } = "";
    public string DeleteBtn { get; init; } = "";
    public string PrintBtn { get; init; } = "";
    public string ExportExcel { get; init; } = "";
    public string SearchPlaceholder { get; init; } = "";
    public string NoData { get; init; } = "";
    public string Loading { get; init; } = "";
    public string Actions { get; init; } = "";
    public string Date { get; init; } = "";
    public string Status { get; init; } = "";
    public string Notes { get; init; } = "";
    public string Total { get; init; } = "";
    public string Subtotal { get; init; } = "";
    public string Qty { get; init; } = "";
    public string Price { get; init; } = "";
    public string Active { get; init; } = "";
    public string Inactive { get; init; } = "";
    public string All { get; init; } = "";

    // Nav
    public string NavDashboard { get; init; } = "";
    public string NavPos { get; init; } = "";
    public string NavInvoices { get; init; } = "";
    public string NavProducts { get; init; } = "";
    public string NavInventory { get; init; } = "";
    public string NavReturns { get; init; } = "";
    public string NavSuppliers { get; init; } = "";
    public string NavPurchases { get; init; } = "";
    public string NavExpenses { get; init; } = "";
    public string NavCashRegister { get; init; } = "";
    public string NavReports { get; init; } = "";
    public string NavUsers { get; init; } = "";
    public string NavSettings { get; init; } = "";
    public string NavAbout { get; init; } = "";

    // Roles
    public string RoleAdmin { get; init; } = "";
    public string RoleManager { get; init; } = "";
    public string RoleCashier { get; init; } = "";
    public string RoleInventoryManager { get; init; } = "";

    // Dashboard
    public string DashToday { get; init; } = "";
    public string DashTodayStats { get; init; } = "";
    public string DashSessionStats { get; init; } = "";
    public string DashSessionResetNotice { get; init; } = "";
    public string DashSinceOpening { get; init; } = "";
    public string DashThisWeek { get; init; } = "";
    public string DashThisMonth { get; init; } = "";
    public string DashApplyRange { get; init; } = "";
    public string DashTotalSales { get; init; } = "";
    public string DashTotalReturns { get; init; } = "";
    public string DashNetSales { get; init; } = "";
    public string DashPurchaseCost { get; init; } = "";
    public string DashPaidPurchaseCost { get; init; } = "";
    public string DashTotalInvoiceCost { get; init; } = "";
    public string DashTotalExpenses { get; init; } = "";
    public string DashGrossProfit { get; init; } = "";
    public string DashSalesInvoices { get; init; } = "";
    public string DashReturnInvoices { get; init; } = "";
    public string DashProductsCount { get; init; } = "";
    public string DashLowStock { get; init; } = "";
    public string DashOutOfStock { get; init; } = "";
    public string DashExpiringSoon { get; init; } = "";
    public string DashCashStatus { get; init; } = "";
    public string DashSessionOpen { get; init; } = "";
    public string DashSessionClosed { get; init; } = "";
    public string DashOpenSessionNow { get; init; } = "";
    public string DashExpectedInDrawer { get; init; } = "";
    public string DashDailySalesChart { get; init; } = "";
    public string DashMonthlySalesChart { get; init; } = "";
    public string DashBestSelling { get; init; } = "";
    public string DashRecentTransactions { get; init; } = "";
    public string DashStockAlerts { get; init; } = "";
    public string DashUnitsSold { get; init; } = "";

    // POS
    public string PosScanOrSearch { get; init; } = "";
    public string PosBarcodeHint { get; init; } = "";
    public string PosNoBarcodePanel { get; init; } = "";
    public string PosCatalogQuickSearch { get; init; } = "";
    public string PosCartEmpty { get; init; } = "";
    public string PosClearCart { get; init; } = "";
    public string PosCheckout { get; init; } = "";
    public string PosAmountReceived { get; init; } = "";
    public string PosChangeDue { get; init; } = "";
    public string PosExactAmount { get; init; } = "";
    public string PosCompleteSale { get; init; } = "";
    public string PosSellWithoutPrint { get; init; } = "";
    public string PosSellWithPrint { get; init; } = "";
    public string PosCompleteWithoutPrint { get; init; } = "";
    public string PosCompleteWithPrint { get; init; } = "";
    public string PosPackBadge { get; init; } = "";
    public string PosUnitBadge { get; init; } = "";
    public string PosStockAvail { get; init; } = "";
    public string PosOpenSessionWarning { get; init; } = "";
    public string PosGoToCashRegister { get; init; } = "";
    public string PosBarcodeNotFound { get; init; } = "";
    public string PosSaleSuccess { get; init; } = "";
    public string PosShortcutsHint { get; init; } = "";
    public string PosCashierPriceLocked { get; init; } = "";
    public string PosAllCategories { get; init; } = "";
    public string PosUncategorized { get; init; } = "";
    public string PosKeypadTargetBarcode { get; init; } = "";
    public string PosKeypadTargetQty { get; init; } = "";
    public string PosKeypadSelectHint { get; init; } = "";
    public string PosKeypadScanDone { get; init; } = "";
    public string PosSalesInvoice { get; init; } = "";
    public string PosProductCol { get; init; } = "";
    public string PosUnitPriceShort { get; init; } = "";
    public string PosLineTotalShort { get; init; } = "";
    public string PosSortLabel { get; init; } = "";
    public string PosSortAlpha { get; init; } = "";
    public string PosSortPriceAsc { get; init; } = "";
    public string PosSortPriceDesc { get; init; } = "";
    public string PosSortStockDesc { get; init; } = "";
    public string PosArticlesCount { get; init; } = "";
    public string PosOnlineStatus { get; init; } = "";
    public string PosHoldInvoiceShortcut { get; init; } = "";
    public string PosWaitingQueue { get; init; } = "";
    public string PosWaitingQueueEmpty { get; init; } = "";
    public string PosHeldSuccess { get; init; } = "";
    public string PosResumedSuccess { get; init; } = "";
    public string PosAutoHeldNotice { get; init; } = "";
    public string PosResumeInvoice { get; init; } = "";
    public string PosDeleteHeldInvoice { get; init; } = "";
    public string PosCustomerNotePlaceholder { get; init; } = "";
    public string PosInvoiceTicket { get; init; } = "";

    // Keypad
    public string KeypadTitle { get; init; } = "";
    public string KeypadClear { get; init; } = "";
    public string KeypadBackspace { get; init; } = "";
    public string KeypadDone { get; init; } = "";

    // Receipt
    public string ReceiptTitle { get; init; } = "";
    public string ReceiptReturnTitle { get; init; } = "";
    public string ReceiptInvoiceNo { get; init; } = "";
    public string ReceiptReturnNo { get; init; } = "";
    public string ReceiptCashier { get; init; } = "";
    public string ReceiptPaymentMethod { get; init; } = "";
    public string ReceiptCashOnly { get; init; } = "";
    public string ReceiptReceived { get; init; } = "";
    public string ReceiptChange { get; init; } = "";
    public string ReceiptPaper58 { get; init; } = "";
    public string ReceiptPaper80 { get; init; } = "";
    public string ReceiptReprint { get; init; } = "";

    // Products
    public string ProdNewProduct { get; init; } = "";
    public string ProdEditProduct { get; init; } = "";
    public string ProdCategories { get; init; } = "";
    public string ProdNewCategory { get; init; } = "";
    public string ProdNameFr { get; init; } = "";
    public string ProdNameAr { get; init; } = "";
    public string ProdCategory { get; init; } = "";
    public string ProdDescription { get; init; } = "";
    public string ProdUnitBarcode { get; init; } = "";
    public string ProdPurchasePrice { get; init; } = "";
    public string ProdSellingPrice { get; init; } = "";
    public string ProdHasPack { get; init; } = "";
    public string ProdPackBarcode { get; init; } = "";
    public string ProdPackSellingPrice { get; init; } = "";
    public string ProdUnitsPerPack { get; init; } = "";
    public string ProdMinStock { get; init; } = "";
    public string ProdInitialStock { get; init; } = "";
    public string ProdCurrentStock { get; init; } = "";
    public string ProdDamagedStock { get; init; } = "";
    public string ProdAllowDecimal { get; init; } = "";
    public string ProdExpirationDate { get; init; } = "";
    public string ProdNoBarcode { get; init; } = "";
    public string ProdPriceProtected { get; init; } = "";
    public string ProdImportCsv { get; init; } = "";
    public string ProdExportCsv { get; init; } = "";
    public string ProdExportSuccess { get; init; } = "";
    public string ProdCsvTitle { get; init; } = "";
    public string ProdCsvSubtitle { get; init; } = "";
    public string ProdChooseCsvFile { get; init; } = "";
    public string ProdDownloadTemplate { get; init; } = "";
    public string ProdDuplicatePolicy { get; init; } = "";
    public string ProdDuplicateUpdate { get; init; } = "";
    public string ProdDuplicateSkip { get; init; } = "";
    public string ProdUpdatePricesExisting { get; init; } = "";
    public string ProdImportStockQty { get; init; } = "";
    public string ProdClampNegativeStock { get; init; } = "";
    public string ProdAutoCreateCategories { get; init; } = "";
    public string ProdDefaultCategory { get; init; } = "";
    public string ProdTotalRowsFound { get; init; } = "";
    public string ProdWarningsDetected { get; init; } = "";
    public string ProdStartImport { get; init; } = "";
    public string ProdImportComplete { get; init; } = "";
    public string ProdCreatedCount { get; init; } = "";
    public string ProdUpdatedCount { get; init; } = "";
    public string ProdSkippedCount { get; init; } = "";
    public string ProdCategoriesCreatedCount { get; init; } = "";
    public string ProdErrorsCount { get; init; } = "";
    public string ProdPageOf { get; init; } = "";
    public string ProdPrevPage { get; init; } = "";
    public string ProdNextPage { get; init; } = "";
    public string ProdTotalItems { get; init; } = "";
    public string ProdBarcodeSearchPlaceholder { get; init; } = "";
    public string ProdFavorites { get; init; } = "";
    public string ProdAddToFavorites { get; init; } = "";
    public string ProdAdditionalBarcodes { get; init; } = "";
    public string ProdAddBarcodeBtn { get; init; } = "";
    public string ProdConfirmDeleteProduct { get; init; } = "";
    public string ProdProductDeleted { get; init; } = "";
    public string ProdProductInUseError { get; init; } = "";

    // Inventory
    public string InvAdjustStock { get; init; } = "";
    public string InvMovementType { get; init; } = "";
    public string InvQuantity { get; init; } = "";
    public string InvTargetStock { get; init; } = "";
    public string InvLedger { get; init; } = "";
    public string InvValuationCost { get; init; } = "";
    public string InvValuationRetail { get; init; } = "";
    public string InvPrevStock { get; init; } = "";
    public string InvNewStock { get; init; } = "";
    public string InvOperator { get; init; } = "";
    public string InvReference { get; init; } = "";
    public string InvAlertsOnly { get; init; } = "";
    public Dictionary<string, string> InvTypes { get; init; } = new();

    // Returns
    public string RetNewReturn { get; init; } = "";
    public string RetAddItem { get; init; } = "";
    public string RetCondition { get; init; } = "";
    public string RetSellable { get; init; } = "";
    public string RetDamaged { get; init; } = "";
    public string RetRefundTotal { get; init; } = "";
    public string RetSubmitReturn { get; init; } = "";
    public string RetHistory { get; init; } = "";

    // Suppliers & Purchases
    public string SupNewSupplier { get; init; } = "";
    public string SupEditSupplier { get; init; } = "";
    public string SupName { get; init; } = "";
    public string SupPhone { get; init; } = "";
    public string SupAddress { get; init; } = "";
    public string SupEmail { get; init; } = "";
    public string SupOpeningBalance { get; init; } = "";
    public string SupOutstandingDebt { get; init; } = "";
    public string SupRecordPayment { get; init; } = "";
    public string SupStatement { get; init; } = "";
    public string SupPaymentAmount { get; init; } = "";
    public string SupPayFromCash { get; init; } = "";

    public string PurNewPurchase { get; init; } = "";
    public string PurSupplier { get; init; } = "";
    public string PurSupplierRef { get; init; } = "";
    public string PurInvoiceDate { get; init; } = "";
    public string PurUnitCost { get; init; } = "";
    public string PurPaidAmount { get; init; } = "";
    public string PurRemainingDebt { get; init; } = "";
    public string PurPaid { get; init; } = "";
    public string PurPartial { get; init; } = "";
    public string PurUnpaid { get; init; } = "";
    public string PurSubmitPurchase { get; init; } = "";
    public string PurSearchPlaceholder { get; init; } = "";

    // Expenses
    public string ExpNewExpense { get; init; } = "";
    public string ExpCategory { get; init; } = "";
    public string ExpAmount { get; init; } = "";
    public string ExpDescription { get; init; } = "";
    public string ExpDeductCash { get; init; } = "";
    public string ExpSelectSupplier { get; init; } = "";
    public Dictionary<string, string> ExpCategories { get; init; } = new();

    // Cash Register
    public string CashOpenTitle { get; init; } = "";
    public string CashOpeningCash { get; init; } = "";
    public string CashOpeningFloat { get; init; } = "";
    public string CashOpenBtn { get; init; } = "";
    public string CashActiveSession { get; init; } = "";
    public string CashSales { get; init; } = "";
    public string CashReturns { get; init; } = "";
    public string CashExpenses { get; init; } = "";
    public string CashSupplierPayments { get; init; } = "";
    public string CashExpectedCash { get; init; } = "";
    public string CashCloseSession { get; init; } = "";
    public string CashActualCash { get; init; } = "";
    public string CashDifference { get; init; } = "";
    public string CashSurplus { get; init; } = "";
    public string CashShortage { get; init; } = "";
    public string CashBalanced { get; init; } = "";
    public string CashHistory { get; init; } = "";
    public string CashOpenedAt { get; init; } = "";
    public string CashClosedAt { get; init; } = "";

    // Reports
    public string RepSalesReport { get; init; } = "";
    public string RepProfitReport { get; init; } = "";
    public string RepInventoryReport { get; init; } = "";
    public string RepPurchaseReport { get; init; } = "";
    public string RepExpensesReport { get; init; } = "";
    public string RepCashReport { get; init; } = "";
    public string RepSessionsReport { get; init; } = "";
    public string RepSessionsCount { get; init; } = "";
    public string RepSessionNumber { get; init; } = "";
    public string RepSessionStatus { get; init; } = "";
    public string RepSessionDetails { get; init; } = "";
    public string RepInvoicesCount { get; init; } = "";
    public string RepReturnsCount { get; init; } = "";
    public string RepExpensesCountLabel { get; init; } = "";
    public string RepStillOpen { get; init; } = "";
    public string RepClosedStatus { get; init; } = "";
    public string RepByProduct { get; init; } = "";
    public string RepByCategory { get; init; } = "";
    public string RepByCashier { get; init; } = "";
    public string RepCogs { get; init; } = "";
    public string RepMargin { get; init; } = "";
    public string RepExpenseCount { get; init; } = "";
    public string RepSupplierPayments { get; init; } = "";
    public string RepClearFilters { get; init; } = "";
    public string RepAllCategories { get; init; } = "";
    public string RepAllSuppliers { get; init; } = "";
    public string RepSupplierBalances { get; init; } = "";
    public string RepTotalDebt { get; init; } = "";
    public string RepSessionDetailsTitle { get; init; } = "";

    // Users & Audit
    public string UsrNewUser { get; init; } = "";
    public string UsrEditUser { get; init; } = "";
    public string UsrRole { get; init; } = "";
    public string UsrResetPassword { get; init; } = "";
    public string UsrPermissionsMatrix { get; init; } = "";
    public string UsrAuditLogs { get; init; } = "";
    public string UsrAction { get; init; } = "";
    public string UsrEntity { get; init; } = "";
    public string UsrPermissionKey { get; init; } = "";

    // Settings & Backup & Updates & Data Management
    public string SetStoreSection { get; init; } = "";
    public string SetReceiptSection { get; init; } = "";
    public string SetInventorySection { get; init; } = "";
    public string SetBackupSection { get; init; } = "";
    public string SetStorePhone { get; init; } = "";
    public string SetStoreAddress { get; init; } = "";
    public string SetPaperWidth { get; init; } = "";
    public string SetFooterFr { get; init; } = "";
    public string SetFooterAr { get; init; } = "";
    public string SetAllowNegativeStock { get; init; } = "";
    public string SetCostingPolicy { get; init; } = "";
    public string SetLastCost { get; init; } = "";
    public string SetWeightedAvg { get; init; } = "";
    public string SetKeepExisting { get; init; } = "";
    public string SetExpiryDays { get; init; } = "";
    public string SetCreateBackup { get; init; } = "";
    public string SetImportBackup { get; init; } = "";
    public string SetImportBackupConfirm { get; init; } = "";
    public string SetImportBackupSuccess { get; init; } = "";
    public string SetImportBackupInvalidExt { get; init; } = "";
    public string SetRestoreBtn { get; init; } = "";
    public string SetRestoreConfirm { get; init; } = "";
    public string SetAutoBackup { get; init; } = "";
    public string SetUpdateSection { get; init; } = "";
    public string SetUpdateDesc { get; init; } = "";
    public string SetUpdateManifestUrl { get; init; } = "";
    public string SetCurrentVersion { get; init; } = "";
    public string SetCheckUpdatesBtn { get; init; } = "";
    public string SetInstallUpdateBtn { get; init; } = "";
    public string SetInstallLocalUpdateBtn { get; init; } = "";
    public string SetUpdateUpToDate { get; init; } = "";
    public string SetUpdateAvailable { get; init; } = "";
    public string SetUpdateDownloading { get; init; } = "";
    public string SetUpdateConfirmInstall { get; init; } = "";
    public string SetDataManagementSection { get; init; } = "";
    public string SetDataManagementAdminOnly { get; init; } = "";
    public string SetDeleteAllProducts { get; init; } = "";
    public string SetDeleteAllProductsDesc { get; init; } = "";
    public string SetDeleteAllProductsConfirm { get; init; } = "";
    public string SetDeleteAllProductsSuccess { get; init; } = "";
    public string SetResetAllStock { get; init; } = "";
    public string SetResetAllStockDesc { get; init; } = "";
    public string SetResetAllStockConfirm { get; init; } = "";
    public string SetResetAllStockSuccess { get; init; } = "";
    public string SetResetNegativeStock { get; init; } = "";
    public string SetResetNegativeStockDesc { get; init; } = "";
    public string SetResetNegativeStockConfirm { get; init; } = "";
    public string SetResetNegativeStockSuccess { get; init; } = "";

    // About & Guided Tour
    public string AboutTitle { get; init; } = "";
    public string AboutSubtitle { get; init; } = "";
    public string AboutCompanyLabel { get; init; } = "";
    public string AboutCompanyName { get; init; } = "OmniFlare";
    public string AboutCompanyDesc { get; init; } = "";
    public string AboutFeaturesTitle { get; init; } = "";
    public IReadOnlyList<string> AboutFeatures { get; init; } = Array.Empty<string>();
    public string AboutRights { get; init; } = "";
    public string TourTitle { get; init; } = "";
    public string TourSubtitle { get; init; } = "";
    public string TourStartBtn { get; init; } = "";
    public string TourRestartBtn { get; init; } = "";
    public string TourResetBtn { get; init; } = "";
    public string TourNextBtn { get; init; } = "";
    public string TourPrevBtn { get; init; } = "";
    public string TourFinishBtn { get; init; } = "";
    public string TourCompletedBadge { get; init; } = "";

    public string GetRoleLabel(UserRole role) => role switch
    {
        UserRole.Admin => RoleAdmin,
        UserRole.Manager => RoleManager,
        UserRole.Cashier => RoleCashier,
        UserRole.InventoryManager => RoleInventoryManager,
        _ => RoleCashier
    };

    public string GetMovementTypeLabel(string type) =>
        InvTypes.TryGetValue(type ?? string.Empty, out var label) ? label : type ?? string.Empty;

    public string GetExpenseCategoryLabel(string cat) =>
        ExpCategories.TryGetValue(cat ?? string.Empty, out var label) ? label : cat ?? string.Empty;

    public string GetPurchaseStatusLabel(string status) => status switch
    {
        "paid" => PurPaid,
        "partial" => PurPartial,
        _ => PurUnpaid
    };
}

public sealed class TranslationService : ObservableObject
{
    public static TranslationService Instance { get; } = new();

    private AppLanguage _currentLanguage = AppLanguage.Ar;

    public AppLanguage CurrentLanguage
    {
        get => _currentLanguage;
        private set
        {
            if (SetProperty(ref _currentLanguage, value))
            {
                OnPropertyChanged(nameof(T));
                OnPropertyChanged(nameof(FlowDirection));
                OnPropertyChanged(nameof(IsArabic));
            }
        }
    }

    public TranslationBundle T => GetBundle(CurrentLanguage);
    public FlowDirection FlowDirection => CurrentLanguage == AppLanguage.Ar ? FlowDirection.RightToLeft : FlowDirection.LeftToRight;
    public bool IsArabic => CurrentLanguage == AppLanguage.Ar;

    public void SetLanguage(AppLanguage lang) => CurrentLanguage = lang;

    public void SwitchLanguage() =>
        CurrentLanguage = CurrentLanguage == AppLanguage.Ar ? AppLanguage.Fr : AppLanguage.Ar;

    public static TranslationBundle GetBundle(AppLanguage lang) => lang == AppLanguage.Ar ? ArabicBundle : FrenchBundle;

    private static readonly TranslationBundle FrenchBundle = new()
    {
        AppName = "OmniPOS",
        Tagline = "Point de Vente & Gestion de Stock",
        InstalledDesktop = "Application Bureau Windows",
        LanguageLabel = "Langue",
        Arabic = "العربية",
        French = "Français",
        DarkMode = "Mode sombre",
        LightMode = "Mode clair",
        EnterFullscreen = "Plein écran",
        ExitFullscreen = "Quitter plein écran",
        Logout = "Déconnexion",
        Login = "Connexion",
        Username = "Nom d'utilisateur",
        Password = "Mot de passe",
        FullName = "Nom complet",
        StoreName = "Nom du magasin",
        SetupTitle = "Configuration initiale du magasin",
        SetupSubtitle = "Créez le compte Administrateur principal pour démarrer votre base de données locale SQLite.",
        SeedCatalogLabel = "Charger un catalogue de démarrage (produits alimentaires algériens)",
        CreateAdminBtn = "Créer le compte & Démarrer",
        SignInBtn = "Se connecter",
        RememberMe = "Se souvenir de moi",
        ForgotPassword = "Mot de passe oublié ?",
        WelcomeBack = "Connexion",
        WelcomeSub = "Bienvenue sur le système OmniPOS",
        ConfirmTitle = "Confirmation requise",
        ConfirmBtn = "Confirmer",
        CancelBtn = "Annuler",
        SaveBtn = "Enregistrer",
        CloseBtn = "Fermer",
        AddBtn = "Ajouter",
        EditBtn = "Modifier",
        DeleteBtn = "Supprimer",
        PrintBtn = "Imprimer",
        ExportExcel = "Exporter Excel (.xlsx)",
        SearchPlaceholder = "Rechercher...",
        NoData = "Aucune donnée enregistrée",
        Loading = "Chargement...",
        Actions = "Actions",
        Date = "Date",
        Status = "Statut",
        Notes = "Notes",
        Total = "Total",
        Subtotal = "Sous-total",
        Qty = "Qté",
        Price = "Prix",
        Active = "Actif",
        Inactive = "Inactif",
        All = "Tous",

        NavDashboard = "Tableau de bord",
        NavPos = "Caisse (POS)",
        NavInvoices = "Factures de vente",
        NavProducts = "Produits",
        NavInventory = "Inventaire & Stock",
        NavReturns = "Retours",
        NavSuppliers = "Fournisseurs",
        NavPurchases = "Achats",
        NavExpenses = "Dépenses",
        NavCashRegister = "Caisse & Sessions",
        NavReports = "Rapports & Analyses",
        NavUsers = "Utilisateurs & Audit",
        NavSettings = "Paramètres & Sauvegarde",
        NavAbout = "À propos & Aide",

        RoleAdmin = "Administrateur",
        RoleManager = "Gérant",
        RoleCashier = "Caissier",
        RoleInventoryManager = "Gestionnaire Stock",

        DashToday = "Aujourd'hui",
        DashTodayStats = "Statistiques du jour",
        DashSessionStats = "Depuis l'ouverture de session",
        DashSessionResetNotice = "Session fermée — les statistiques sont à zéro",
        DashSinceOpening = "Ouverte le",
        DashThisWeek = "7 derniers jours",
        DashThisMonth = "Ce mois",
        DashApplyRange = "Filtrer",
        DashTotalSales = "Ventes totales",
        DashTotalReturns = "Retours totaux",
        DashNetSales = "Ventes nettes",
        DashPurchaseCost = "Coût d'achat (période)",
        DashPaidPurchaseCost = "Achats payés",
        DashTotalInvoiceCost = "Total factures",
        DashTotalExpenses = "Total dépenses",
        DashGrossProfit = "Bénéfice brut",
        DashSalesInvoices = "Factures de vente",
        DashReturnInvoices = "Factures de retour",
        DashProductsCount = "Produits actifs",
        DashLowStock = "Stock faible",
        DashOutOfStock = "Rupture de stock",
        DashExpiringSoon = "Expiration proche",
        DashCashStatus = "État de la caisse",
        DashSessionOpen = "Session ouverte",
        DashSessionClosed = "Aucune session ouverte",
        DashOpenSessionNow = "Ouvrir une session",
        DashExpectedInDrawer = "Espèces attendues en caisse",
        DashDailySalesChart = "Évolution des ventes (14 jours)",
        DashMonthlySalesChart = "Ventes mensuelles",
        DashBestSelling = "Meilleures ventes",
        DashRecentTransactions = "Transactions récentes",
        DashStockAlerts = "Alertes de stock & péremption",
        DashUnitsSold = "Unités",

        PosScanOrSearch = "Scanner code-barres ou chercher produit (F1)...",
        PosBarcodeHint = "Lecteur USB actif · Entrée pour scanner",
        PosNoBarcodePanel = "Produits sans code-barres",
        PosCatalogQuickSearch = "Recherche rapide catalogue",
        PosCartEmpty = "Le panier est vide. Scannez un article ou sélectionnez un produit.",
        PosClearCart = "Vider [F4]",
        PosCheckout = "Encaisser (Espèces) [F2]",
        PosAmountReceived = "Montant reçu (DA)",
        PosChangeDue = "Monnaie à rendre",
        PosExactAmount = "Montant exact",
        PosCompleteSale = "Valider la vente",
        PosSellWithoutPrint = "Sans impression [F8]",
        PosSellWithPrint = "Avec impression [F9]",
        PosCompleteWithoutPrint = "Valider sans imprimer [F8]",
        PosCompleteWithPrint = "Valider & Imprimer [F9]",
        PosPackBadge = "Pack",
        PosUnitBadge = "Unité",
        PosStockAvail = "Stock",
        PosOpenSessionWarning = "Vous devez ouvrir une session de caisse avant de réaliser des ventes.",
        PosGoToCashRegister = "Ouvrir la caisse",
        PosBarcodeNotFound = "Code-barres introuvable dans le catalogue actif.",
        PosSaleSuccess = "Vente enregistrée avec succès !",
        PosShortcutsHint = "Raccourcis : F1 Recherche · F2 Encaisser · F4 Vider · F6 Attente · F7 File · F8 Sans impr. · F9 Avec impr. · Échap Fermer",
        PosCashierPriceLocked = "Prix verrouillés (mode caissier)",
        PosAllCategories = "Toutes les catégories",
        PosUncategorized = "Sans catégorie",
        PosKeypadTargetBarcode = "Code-barres",
        PosKeypadTargetQty = "Quantité",
        PosKeypadSelectHint = "Sélectionnez un article du panier pour modifier sa quantité, ou choisissez Code-barres",
        PosKeypadScanDone = "Scanner",
        PosSalesInvoice = "Facture de vente",
        PosProductCol = "Produit",
        PosUnitPriceShort = "Prix",
        PosLineTotalShort = "Total",
        PosSortLabel = "Trier par",
        PosSortAlpha = "Alphabétique",
        PosSortPriceAsc = "Prix croissant",
        PosSortPriceDesc = "Prix décroissant",
        PosSortStockDesc = "Stock disponible",
        PosArticlesCount = "articles",
        PosOnlineStatus = "Connecté",
        PosHoldInvoiceShortcut = "Attente [F6]",
        PosWaitingQueue = "File d’attente",
        PosWaitingQueueEmpty = "Aucune facture en attente.",
        PosHeldSuccess = "Facture enregistrée dans la file d’attente !",
        PosResumedSuccess = "Facture en attente reprise !",
        PosAutoHeldNotice = "La facture en cours a été placée en attente.",
        PosResumeInvoice = "Reprendre",
        PosDeleteHeldInvoice = "Supprimer",
        PosCustomerNotePlaceholder = "Nom du client ou note (optionnel)...",
        PosInvoiceTicket = "Facture",

        KeypadTitle = "Pavé numérique",
        KeypadClear = "Effacer",
        KeypadBackspace = "Retour",
        KeypadDone = "Valider",

        ReceiptTitle = "Ticket de caisse",
        ReceiptReturnTitle = "Reçu de retour",
        ReceiptInvoiceNo = "N° Facture",
        ReceiptReturnNo = "N° Retour",
        ReceiptCashier = "Caissier",
        ReceiptPaymentMethod = "Mode de paiement",
        ReceiptCashOnly = "Espèces",
        ReceiptReceived = "Reçu",
        ReceiptChange = "Rendu",
        ReceiptPaper58 = "58 mm",
        ReceiptPaper80 = "80 mm",
        ReceiptReprint = "Réimprimer",

        ProdNewProduct = "Nouveau produit",
        ProdEditProduct = "Modifier produit",
        ProdCategories = "Catégories",
        ProdNewCategory = "Nouvelle catégorie",
        ProdNameFr = "Désignation (FR)",
        ProdNameAr = "Désignation (AR)",
        ProdCategory = "Catégorie",
        ProdDescription = "Description",
        ProdUnitBarcode = "Code-barres unité",
        ProdPurchasePrice = "Prix d'achat (DA)",
        ProdSellingPrice = "Prix de vente unité (DA)",
        ProdHasPack = "Vente par pack / carton",
        ProdPackBarcode = "Code-barres pack",
        ProdPackSellingPrice = "Prix de vente pack (DA)",
        ProdUnitsPerPack = "Unités par pack",
        ProdMinStock = "Stock minimum",
        ProdInitialStock = "Stock initial",
        ProdCurrentStock = "Stock actuel",
        ProdDamagedStock = "Stock endommagé",
        ProdAllowDecimal = "Autoriser quantités décimales (poids/vrac)",
        ProdExpirationDate = "Date d'expiration",
        ProdNoBarcode = "Sans code-barres",
        ProdPriceProtected = "Modification des prix restreinte",
        ProdImportCsv = "Importer CSV",
        ProdExportCsv = "Exporter CSV",
        ProdExportSuccess = "Produits exportés avec succès",
        ProdCsvTitle = "Importer des produits depuis un fichier CSV",
        ProdCsvSubtitle = "Format pris en charge : codeart, designation, barcode, reference, purchase_price, sale_price, family, stock_quantity...",
        ProdChooseCsvFile = "Choisir un fichier .csv",
        ProdDownloadTemplate = "Télécharger modèle CSV",
        ProdDuplicatePolicy = "Si le code-barres existe déjà",
        ProdDuplicateUpdate = "Mettre à jour le produit et les prix",
        ProdDuplicateSkip = "Ignorer (conserver existant)",
        ProdUpdatePricesExisting = "Mettre à jour les prix des produits existants",
        ProdImportStockQty = "Importer les quantités en stock",
        ProdClampNegativeStock = "Convertir les stocks négatifs en 0",
        ProdAutoCreateCategories = "Créer automatiquement les catégories manquantes (colonne family)",
        ProdDefaultCategory = "Catégorie par défaut (si vide)",
        ProdTotalRowsFound = "Lignes détectées",
        ProdWarningsDetected = "Alertes détectées",
        ProdStartImport = "Lancer l’importation",
        ProdImportComplete = "Importation terminée avec succès",
        ProdCreatedCount = "Créés",
        ProdUpdatedCount = "Mis à jour",
        ProdSkippedCount = "Ignorés",
        ProdCategoriesCreatedCount = "Catégories créées",
        ProdErrorsCount = "Erreurs",
        ProdPageOf = "Page",
        ProdPrevPage = "Précédent",
        ProdNextPage = "Suivant",
        ProdTotalItems = "produits",
        ProdBarcodeSearchPlaceholder = "Scanner ou chercher code-barres...",
        ProdFavorites = "Favoris",
        ProdAddToFavorites = "Ajouter aux favoris",
        ProdAdditionalBarcodes = "Codes-barres supplémentaires (séparés par virgule)",
        ProdAddBarcodeBtn = "Ajouter",
        ProdConfirmDeleteProduct = "Voulez-vous vraiment supprimer ce produit ?",
        ProdProductDeleted = "Produit supprimé avec succès.",
        ProdProductInUseError = "Impossible de supprimer ce produit car il est lié à des ventes, achats ou retours existants.",

        InvAdjustStock = "Mouvement / Ajustement de stock",
        InvMovementType = "Type de mouvement",
        InvQuantity = "Quantité",
        InvTargetStock = "Nouveau stock exact",
        InvLedger = "Journal permanent des mouvements",
        InvValuationCost = "Valeur (Coût)",
        InvValuationRetail = "Valeur (Vente)",
        InvPrevStock = "Stock préc.",
        InvNewStock = "Nouv. stock",
        InvOperator = "Opérateur",
        InvReference = "Référence",
        InvAlertsOnly = "Alertes uniquement",
        InvTypes = new Dictionary<string, string>
        {
            ["initial"] = "Stock initial",
            ["addition"] = "Entrée / Ajout",
            ["reduction"] = "Sortie / Réduction",
            ["adjustment"] = "Correction inventaire",
            ["purchase"] = "Achat fournisseur",
            ["sale"] = "Vente POS",
            ["return_sellable"] = "Retour vendable",
            ["return_damaged"] = "Retour endommagé",
            ["damaged"] = "Produit endommagé",
            ["lost"] = "Perte / Casse",
            ["transfer"] = "Transfert inter-dépôt",
        },

        RetNewReturn = "Nouveau retour client",
        RetAddItem = "Ajouter au retour",
        RetCondition = "État du produit",
        RetSellable = "Vendable (réintègre le stock)",
        RetDamaged = "Endommagé (stock avarié)",
        RetRefundTotal = "Montant remboursé (Espèces)",
        RetSubmitReturn = "Valider le retour",
        RetHistory = "Historique des retours",

        SupNewSupplier = "Nouveau fournisseur",
        SupEditSupplier = "Modifier fournisseur",
        SupName = "Raison sociale / Nom",
        SupPhone = "Téléphone",
        SupAddress = "Adresse",
        SupEmail = "Email",
        SupOpeningBalance = "Solde initial (DA)",
        SupOutstandingDebt = "Dette actuelle",
        SupRecordPayment = "Enregistrer paiement",
        SupStatement = "Relevé de compte",
        SupPaymentAmount = "Montant payé (DA)",
        SupPayFromCash = "Déduire de la caisse ouverte",

        PurNewPurchase = "Nouvelle facture d'achat",
        PurSupplier = "Fournisseur",
        PurSupplierRef = "Réf. facture fournisseur",
        PurInvoiceDate = "Date facture",
        PurUnitCost = "Coût unitaire (DA)",
        PurPaidAmount = "Montant payé (DA)",
        PurRemainingDebt = "Reste à payer",
        PurPaid = "Payée",
        PurPartial = "Partielle",
        PurUnpaid = "Impayée",
        PurSubmitPurchase = "Enregistrer l'achat & Mettre à jour stock",
        PurSearchPlaceholder = "Chercher par nom ou code-barres...",

        ExpNewExpense = "Nouvelle dépense",
        ExpCategory = "Catégorie",
        ExpAmount = "Montant (DA)",
        ExpDescription = "Libellé / Description",
        ExpDeductCash = "Déduire du tiroir-caisse actuel",
        ExpSelectSupplier = "Fournisseur concerné",
        ExpCategories = new Dictionary<string, string>
        {
            ["rent"] = "Loyer",
            ["electricity"] = "Électricité",
            ["water"] = "Eau",
            ["transport"] = "Transport",
            ["maintenance"] = "Maintenance",
            ["salaries"] = "Salaires",
            ["supplier_payment"] = "Paiement fournisseur",
            ["other"] = "Autres dépenses",
        },

        CashOpenTitle = "Ouvrir une session de caisse",
        CashOpeningCash = "Fond de caisse initial (DA)",
        CashOpeningFloat = "Appoint supplémentaire (DA)",
        CashOpenBtn = "Ouvrir la session",
        CashActiveSession = "Session en cours",
        CashSales = "Ventes espèces (+)",
        CashReturns = "Retours espèces (-)",
        CashExpenses = "Dépenses espèces (-)",
        CashSupplierPayments = "Paiements fournisseurs (-)",
        CashExpectedCash = "Espèces attendues",
        CashCloseSession = "Clôturer la caisse",
        CashActualCash = "Espèces comptées réelles (DA)",
        CashDifference = "Écart de caisse",
        CashSurplus = "Excédent",
        CashShortage = "Manquant",
        CashBalanced = "Équilibrée",
        CashHistory = "Historique des sessions",
        CashOpenedAt = "Ouverture",
        CashClosedAt = "Clôture",

        RepSalesReport = "Rapports Ventes",
        RepProfitReport = "Rapports Bénéfices",
        RepInventoryReport = "Rapports Stock",
        RepPurchaseReport = "Rapports Achats",
        RepExpensesReport = "Rapports Dépenses",
        RepCashReport = "Rapports Caisse",
        RepSessionsReport = "Rapports des sessions",
        RepSessionsCount = "Nombre de sessions",
        RepSessionNumber = "Session",
        RepSessionStatus = "Statut",
        RepSessionDetails = "Détails de la session",
        RepInvoicesCount = "Factures",
        RepReturnsCount = "Retours",
        RepExpensesCountLabel = "Dépenses",
        RepStillOpen = "En cours",
        RepClosedStatus = "Fermée",
        RepByProduct = "Par produit",
        RepByCategory = "Par catégorie",
        RepByCashier = "Par caissier",
        RepCogs = "Coût des marchandises vendues",
        RepMargin = "Marge brute",
        RepExpenseCount = "Opérations",
        RepSupplierPayments = "Paiements fournisseurs",
        RepClearFilters = "Réinitialiser",
        RepAllCategories = "Toutes les catégories",
        RepAllSuppliers = "Tous les fournisseurs",
        RepSupplierBalances = "Soldes fournisseurs",
        RepTotalDebt = "Dettes fournisseurs",
        RepSessionDetailsTitle = "Détails de la session de caisse",

        UsrNewUser = "Nouvel utilisateur",
        UsrEditUser = "Modifier utilisateur",
        UsrRole = "Rôle",
        UsrResetPassword = "Nouveau mot de passe (laisser vide pour conserver)",
        UsrPermissionsMatrix = "Matrice des permissions",
        UsrAuditLogs = "Journal d'audit",
        UsrAction = "Action",
        UsrEntity = "Entité",
        UsrPermissionKey = "Clé de permission",

        SetStoreSection = "Identité du magasin",
        SetReceiptSection = "Ticket thermique & Facturation",
        SetInventorySection = "Règles de stock & Coûts",
        SetBackupSection = "Sauvegarde & Restauration SQLite",
        SetStorePhone = "Téléphone",
        SetStoreAddress = "Adresse",
        SetPaperWidth = "Largeur papier thermique",
        SetFooterFr = "Pied de ticket (FR)",
        SetFooterAr = "Pied de ticket (AR)",
        SetAllowNegativeStock = "Autoriser la vente avec stock négatif",
        SetCostingPolicy = "Méthode de coût achat",
        SetLastCost = "Dernier coût achat",
        SetWeightedAvg = "Coût moyen pondéré",
        SetKeepExisting = "Conserver le coût actuel",
        SetExpiryDays = "Alerte péremption (jours)",
        SetCreateBackup = "Créer une sauvegarde vérifiée",
        SetImportBackup = "Importer une sauvegarde (.db)",
        SetImportBackupConfirm = "Importer et restaurer ce fichier de sauvegarde ? La base actuelle sera remplacée après une sauvegarde de sécurité.",
        SetImportBackupSuccess = "Sauvegarde importée et restaurée avec succès.",
        SetImportBackupInvalidExt = "Veuillez sélectionner un fichier SQLite valide (.db).",
        SetRestoreBtn = "Restaurer",
        SetRestoreConfirm = "Restaurer cette sauvegarde ? Une sauvegarde de sécurité sera créée automatiquement avant le remplacement.",
        SetAutoBackup = "Sauvegarde automatique activée",
        SetUpdateSection = "Mises à jour logicielles (sur place)",
        SetUpdateDesc = "Mettez à niveau OmniPOS sans désinstaller l'ancienne version et sans perdre votre base de données locale.",
        SetUpdateManifestUrl = "URL ou chemin réseau du manifeste (update-manifest.json)",
        SetCurrentVersion = "Version installée",
        SetCheckUpdatesBtn = "Vérifier les mises à jour",
        SetInstallUpdateBtn = "Télécharger & Mettre à jour",
        SetInstallLocalUpdateBtn = "Installer un package local (.exe / .zip)",
        SetUpdateUpToDate = "Vous utilisez déjà la dernière version disponible.",
        SetUpdateAvailable = "Nouvelle version disponible",
        SetUpdateDownloading = "Téléchargement et vérification SHA-256 en cours...",
        SetUpdateConfirmInstall = "L'application va se fermer temporairement pour appliquer la mise à jour sur place tout en conservant vos données. Continuer ?",
        SetDataManagementSection = "Gestion des données",
        SetDataManagementAdminOnly = "Opérations sensibles réservées à l’administrateur uniquement.",
        SetDeleteAllProducts = "Supprimer tous les produits",
        SetDeleteAllProductsDesc = "Supprime définitivement tous les produits du stock tout en conservant les anciennes factures.",
        SetDeleteAllProductsConfirm = "Attention : cette action supprimera définitivement tous les produits du stock tout en conservant les factures précédentes. Voulez-vous continuer ?",
        SetDeleteAllProductsSuccess = "Tous les produits ont été supprimés avec conservation des factures.",
        SetResetAllStock = "Réinitialiser tout le stock à 0",
        SetResetAllStockDesc = "Remet la quantité en stock de tous les produits à 0.",
        SetResetAllStockConfirm = "Confirmer la réinitialisation du stock de tous les produits à 0 ?",
        SetResetAllStockSuccess = "Le stock de tous les produits a été remis à 0.",
        SetResetNegativeStock = "Réinitialiser le stock négatif à 0",
        SetResetNegativeStockDesc = "Remet à 0 uniquement les produits dont le stock est négatif.",
        SetResetNegativeStockConfirm = "Confirmer la remise à 0 des produits ayant un stock négatif ?",
        SetResetNegativeStockSuccess = "Les stocks négatifs ont été remis à 0.",

        AboutTitle = "À propos de OmniPOS",
        AboutSubtitle = "Système intelligent de Point de Vente & Gestion de Stock pour commerces et supérettes",
        AboutCompanyLabel = "Développé et édité par",
        AboutCompanyName = "OmniFlare",
        AboutCompanyDesc = "Solutions logicielles professionnelles dédiées à la gestion commerciale, la caisse rapide et le suivi d’inventaire.",
        AboutFeaturesTitle = "Modules principaux",
        AboutFeatures = new[]
        {
            "Caisse rapide (POS) avec lecteur code-barres USB et gestion unité / pack",
            "Gestion complète du stock, inventaire permanent et import CSV",
            "Suivi des fournisseurs, factures d’achat, retours et dépenses",
            "Sessions de caisse, rapports analytiques, export Excel et sauvegarde SQLite",
        },
        AboutRights = "Tous droits réservés",
        TourTitle = "Visites guidées interactives",
        TourSubtitle = "Démarrez une visite pas-à-pas selon votre rôle ou consultez les raccourcis.",
        TourStartBtn = "Démarrer la visite",
        TourRestartBtn = "Relancer",
        TourResetBtn = "Réinitialiser l'avancement",
        TourNextBtn = "Suivant →",
        TourPrevBtn = "← Précédent",
        TourFinishBtn = "Terminer ✓",
        TourCompletedBadge = "Terminé ✓",
    };

    private static readonly TranslationBundle ArabicBundle = new()
    {
        AppName = "OmniPOS",
        Tagline = "نظام نقاط البيع وإدارة المخزون",
        InstalledDesktop = "تطبيق سطح المكتب Windows",
        LanguageLabel = "اللغة",
        Arabic = "العربية",
        French = "Français",
        DarkMode = "الوضع الليلي",
        LightMode = "الوضع النهاري",
        EnterFullscreen = "ملء الشاشة",
        ExitFullscreen = "إنهاء ملء الشاشة",
        Logout = "تسجيل الخروج",
        Login = "تسجيل الدخول",
        Username = "اسم المستخدم",
        Password = "كلمة المرور",
        FullName = "الاسم الكامل",
        StoreName = "اسم المتجر",
        SetupTitle = "الإعداد الأولي للمتجر",
        SetupSubtitle = "أنشئ حساب المدير العام لتشغيل قاعدة البيانات المحلية SQLite.",
        SeedCatalogLabel = "تحميل قائمة منتجات أولية للتجربة (مواد غذائية)",
        CreateAdminBtn = "إنشاء الحساب والبدء",
        SignInBtn = "تسجيل الدخول",
        RememberMe = "تذكرني",
        ForgotPassword = "نسيت كلمة المرور؟",
        WelcomeBack = "تسجيل الدخول",
        WelcomeSub = "مرحباً بك في نظام OmniPOS",
        ConfirmTitle = "تأكيد العملية",
        ConfirmBtn = "تأكيد",
        CancelBtn = "إلغاء",
        SaveBtn = "حفظ",
        CloseBtn = "إغلاق",
        AddBtn = "إضافة",
        EditBtn = "تعديل",
        DeleteBtn = "حذف",
        PrintBtn = "طباعة",
        ExportExcel = "تصدير Excel (.xlsx)",
        SearchPlaceholder = "بحث...",
        NoData = "لا توجد بيانات مسجلة",
        Loading = "جاري التحميل...",
        Actions = "الإجراءات",
        Date = "التاريخ",
        Status = "الحالة",
        Notes = "ملاحظات",
        Total = "المجموع",
        Subtotal = "المجموع الفرعي",
        Qty = "الكمية",
        Price = "السعر",
        Active = "نشط",
        Inactive = "معطل",
        All = "الكل",

        NavDashboard = "لوحة التحكم",
        NavPos = "نقطة البيع (الكاشير)",
        NavInvoices = "فواتير البيع",
        NavProducts = "المنتجات",
        NavInventory = "المخزون والحركات",
        NavReturns = "المرتجعات",
        NavSuppliers = "الموردون",
        NavPurchases = "المشتريات",
        NavExpenses = "المصاريف",
        NavCashRegister = "الصندوق والجلسات",
        NavReports = "التقارير والتحليلات",
        NavUsers = "المستخدمون والتدقيق",
        NavSettings = "الإعدادات والنسخ الاحتياطي",
        NavAbout = "حول النظام والمساعدة",

        RoleAdmin = "مدير النظام",
        RoleManager = "مسير",
        RoleCashier = "أمين صندوق (كاشير)",
        RoleInventoryManager = "مسؤول المخزون",

        DashToday = "اليوم",
        DashTodayStats = "إحصائيات اليوم",
        DashSessionStats = "منذ فتح الجلسة",
        DashSessionResetNotice = "الجلسة مغلقة — الإحصائيات مصفّرة",
        DashSinceOpening = "مفتوحة منذ",
        DashThisWeek = "آخر 7 أيام",
        DashThisMonth = "هذا الشهر",
        DashApplyRange = "تصفية",
        DashTotalSales = "إجمالي المبيعات",
        DashTotalReturns = "إجمالي المرتجعات",
        DashNetSales = "صافي المبيعات",
        DashPurchaseCost = "تكلفة المشتريات (الفترة)",
        DashPaidPurchaseCost = "تكلفة المشتريات المدفوعة",
        DashTotalInvoiceCost = "إجمالي الفواتير",
        DashTotalExpenses = "إجمالي المصاريف",
        DashGrossProfit = "الربح الإجمالي",
        DashSalesInvoices = "فواتير البيع",
        DashReturnInvoices = "فواتير الإرجاع",
        DashProductsCount = "المنتجات النشطة",
        DashLowStock = "مخزون منخفض",
        DashOutOfStock = "نفاد المخزون",
        DashExpiringSoon = "قريب الانتهاء",
        DashCashStatus = "حالة الصندوق",
        DashSessionOpen = "الجلسة مفتوحة",
        DashSessionClosed = "لا توجد جلسة مفتوحة",
        DashOpenSessionNow = "فتح جلسة صندوق",
        DashExpectedInDrawer = "النقد المتوقع في الصندوق",
        DashDailySalesChart = "تطور المبيعات اليومية (14 يوماً)",
        DashMonthlySalesChart = "المبيعات الشهرية",
        DashBestSelling = "الأكثر مبيعاً",
        DashRecentTransactions = "أحدث المعاملات",
        DashStockAlerts = "تنبيهات المخزون والصلاحية",
        DashUnitsSold = "وحدة",

        PosScanOrSearch = "امسح الباركود أو ابحث عن منتج (F1)...",
        PosBarcodeHint = "قارئ USB جاهز · اضغط Enter للمسح",
        PosNoBarcodePanel = "منتجات بدون باركود",
        PosCatalogQuickSearch = "بحث سريع في الكتالوج",
        PosCartEmpty = "السلة فارغة. امسح باركود المنتج أو اختره من القائمة.",
        PosClearCart = "إفراغ [F4]",
        PosCheckout = "دفع نقدي [F2]",
        PosAmountReceived = "المبلغ المستلم (د.ج)",
        PosChangeDue = "الباقي للزبون",
        PosExactAmount = "المبلغ المضبوط",
        PosCompleteSale = "تأكيد البيع وطباعة الوصل",
        PosSellWithoutPrint = "بيع بدون طباعة [F8]",
        PosSellWithPrint = "بيع مع الطباعة [F9]",
        PosCompleteWithoutPrint = "تأكيد بدون طباعة [F8]",
        PosCompleteWithPrint = "تأكيد مع الطباعة [F9]",
        PosPackBadge = "حزمة/علبة",
        PosUnitBadge = "وحدة",
        PosStockAvail = "المتوفر",
        PosOpenSessionWarning = "يجب فتح جلسة صندوق قبل إجراء عمليات البيع.",
        PosGoToCashRegister = "فتح الصندوق",
        PosBarcodeNotFound = "الباركود غير مسجل في قاعدة المنتجات النشطة.",
        PosSaleSuccess = "تم تسجيل الفاتورة وتحديث المخزون بنجاح!",
        PosShortcutsHint = "اختصارات: F1 بحث · F2 دفع · F4 إفراغ · F6 تعليق · F7 الانتظار · F8 بدون طباعة · F9 مع الطباعة · Esc إغلاق",
        PosCashierPriceLocked = "الأسعار مقفلة (صلاحية كاشير)",
        PosAllCategories = "كل الفئات",
        PosUncategorized = "بدون فئة",
        PosKeypadTargetBarcode = "الباركود",
        PosKeypadTargetQty = "الكمية",
        PosKeypadSelectHint = "اختر منتجاً من السلة لتغيير كميته أو اختر حقل الباركود",
        PosKeypadScanDone = "إدخال",
        PosSalesInvoice = "فاتورة المبيعات",
        PosProductCol = "المنتج",
        PosUnitPriceShort = "السعر",
        PosLineTotalShort = "المجموع",
        PosSortLabel = "ترتيب حسب",
        PosSortAlpha = "أبجدياً",
        PosSortPriceAsc = "الأقل سعراً",
        PosSortPriceDesc = "الأعلى سعراً",
        PosSortStockDesc = "الأكثر توفراً",
        PosArticlesCount = "منتجات",
        PosOnlineStatus = "متصل",
        PosHoldInvoiceShortcut = "تعليق [F6]",
        PosWaitingQueue = "قائمة الانتظار",
        PosWaitingQueueEmpty = "لا توجد فواتير في قائمة الانتظار.",
        PosHeldSuccess = "تم حفظ الفاتورة في قائمة الانتظار!",
        PosResumedSuccess = "تم استكمال الفاتورة المعلّقة بنجاح!",
        PosAutoHeldNotice = "تم نقل الفاتورة الحالية إلى قائمة الانتظار تلقائياً.",
        PosResumeInvoice = "استكمال",
        PosDeleteHeldInvoice = "حذف",
        PosCustomerNotePlaceholder = "اسم الزبون أو ملاحظة (اختياري)...",
        PosInvoiceTicket = "فاتورة",

        KeypadTitle = "لوحة الأرقام",
        KeypadClear = "مسح",
        KeypadBackspace = "حذف",
        KeypadDone = "تم",

        ReceiptTitle = "وصل البيع",
        ReceiptReturnTitle = "وصل إرجاع",
        ReceiptInvoiceNo = "رقم الفاتورة",
        ReceiptReturnNo = "رقم الإرجاع",
        ReceiptCashier = "أمين الصندوق",
        ReceiptPaymentMethod = "طريقة الدفع",
        ReceiptCashOnly = "نقداً",
        ReceiptReceived = "المستلم",
        ReceiptChange = "الباقي",
        ReceiptPaper58 = "58 مم",
        ReceiptPaper80 = "80 مم",
        ReceiptReprint = "إعادة الطباعة",

        ProdNewProduct = "منتج جديد",
        ProdEditProduct = "تعديل منتج",
        ProdCategories = "الفئات",
        ProdNewCategory = "فئة جديدة",
        ProdNameFr = "الاسم بالفرنسية",
        ProdNameAr = "الاسم بالعربية",
        ProdCategory = "الفئة",
        ProdDescription = "الوصف",
        ProdUnitBarcode = "باركود الوحدة",
        ProdPurchasePrice = "سعر الشراء (د.ج)",
        ProdSellingPrice = "سعر البيع للوحدة (د.ج)",
        ProdHasPack = "البيع بالحزمة / الكرتون",
        ProdPackBarcode = "باركود الحزمة",
        ProdPackSellingPrice = "سعر بيع الحزمة (د.ج)",
        ProdUnitsPerPack = "عدد الوحدات في الحزمة",
        ProdMinStock = "الحد الأدنى للمخزون",
        ProdInitialStock = "الرصيد الافتتاحي",
        ProdCurrentStock = "الكمية الحالية",
        ProdDamagedStock = "المخزون التالف",
        ProdAllowDecimal = "السماح بالكميات العشرية (الوزن)",
        ProdExpirationDate = "تاريخ انتهاء الصلاحية",
        ProdNoBarcode = "بدون باركود",
        ProdPriceProtected = "تعديل الأسعار مقيد بصلاحية الإدارة",
        ProdImportCsv = "استيراد CSV",
        ProdExportCsv = "تصدير CSV",
        ProdExportSuccess = "تم تصدير المنتجات بنجاح",
        ProdCsvTitle = "استيراد المنتجات والأسعار من ملف CSV",
        ProdCsvSubtitle = "الأعمدة المدعومة: codeart, designation, barcode, reference, purchase_price, sale_price, family, stock_quantity...",
        ProdChooseCsvFile = "اختيار ملف CSV",
        ProdDownloadTemplate = "تحميل نموذج CSV",
        ProdDuplicatePolicy = "عند وجود الباركود مسبقاً",
        ProdDuplicateUpdate = "تحديث بيانات المنتج والأسعار",
        ProdDuplicateSkip = "تجاهل الموجود (عدم التعديل)",
        ProdUpdatePricesExisting = "تحديث أسعار المنتجات الموجودة",
        ProdImportStockQty = "استيراد كميات المخزون",
        ProdClampNegativeStock = "تحويل الكميات السالبة في المخزون إلى 0",
        ProdAutoCreateCategories = "إنشاء الفئات تلقائياً من عمود family",
        ProdDefaultCategory = "الفئة الافتراضية (عند عدم تحديد فئة)",
        ProdTotalRowsFound = "عدد المنتجات المكتشفة",
        ProdWarningsDetected = "تنبيهات البيانات",
        ProdStartImport = "بدء الاستيراد",
        ProdImportComplete = "تم الاستيراد بنجاح",
        ProdCreatedCount = "منتجات جديدة",
        ProdUpdatedCount = "منتجات محدثة",
        ProdSkippedCount = "تم تجاوزها",
        ProdCategoriesCreatedCount = "فئات جديدة",
        ProdErrorsCount = "أخطاء",
        ProdPageOf = "صفحة",
        ProdPrevPage = "السابق",
        ProdNextPage = "التالي",
        ProdTotalItems = "منتج",
        ProdBarcodeSearchPlaceholder = "امسح أو ابحث بالباركود...",
        ProdFavorites = "المفضلة",
        ProdAddToFavorites = "إضافة إلى المفضلة",
        ProdAdditionalBarcodes = "باركودات إضافية (مفصولة بفاصلة)",
        ProdAddBarcodeBtn = "إضافة",
        ProdConfirmDeleteProduct = "هل أنت متأكد من حذف هذا المنتج نهائياً؟",
        ProdProductDeleted = "تم حذف المنتج بنجاح.",
        ProdProductInUseError = "لا يمكن حذف هذا المنتج لارتباطه بفواتير مبيعات أو مشتريات أو مرتجعات سابقة.",

        InvAdjustStock = "تسجيل حركة / تعديل مخزون",
        InvMovementType = "نوع الحركة",
        InvQuantity = "الكمية",
        InvTargetStock = "الرصيد الجديد الدقيق",
        InvLedger = "السجل الدائم لحركات المخزون",
        InvValuationCost = "القيمة (بسعر الشراء)",
        InvValuationRetail = "القيمة (بسعر البيع)",
        InvPrevStock = "الرصيد السابق",
        InvNewStock = "الرصيد الجديد",
        InvOperator = "المستخدم",
        InvReference = "المرجع",
        InvAlertsOnly = "التنبيهات فقط",
        InvTypes = new Dictionary<string, string>
        {
            ["initial"] = "رصيد ابتدائي",
            ["addition"] = "إضافة للمخزون",
            ["reduction"] = "سحب / تخفيض",
            ["adjustment"] = "جرد وتصحيح",
            ["purchase"] = "شراء من مورد",
            ["sale"] = "بيع POS",
            ["return_sellable"] = "إرجاع صالح للبيع",
            ["return_damaged"] = "إرجاع تالف",
            ["damaged"] = "منتج تالف",
            ["lost"] = "فقدان / ضياع",
            ["transfer"] = "تحويل بين الفروع",
        },

        RetNewReturn = "فاتورة إرجاع جديدة",
        RetAddItem = "إضافة للإرجاع",
        RetCondition = "حالة المنتج المرجع",
        RetSellable = "صالح للبيع (يعود للمخزون)",
        RetDamaged = "تالف (يسجل في مخزون التوالف)",
        RetRefundTotal = "المبلغ المسترد نقداً",
        RetSubmitReturn = "تأكيد الإرجاع",
        RetHistory = "سجل المرتجعات",

        SupNewSupplier = "مورد جديد",
        SupEditSupplier = "تعديل مورد",
        SupName = "اسم المورد / الشركة",
        SupPhone = "رقم الهاتف",
        SupAddress = "العنوان",
        SupEmail = "البريد الإلكتروني",
        SupOpeningBalance = "الرصيد الافتتاحي (د.ج)",
        SupOutstandingDebt = "الدين المستحق",
        SupRecordPayment = "تسجيل دفعة مالية",
        SupStatement = "كشف حساب المورد",
        SupPaymentAmount = "المبلغ المدفوع (د.ج)",
        SupPayFromCash = "الخصم من الصندوق المفتوح",

        PurNewPurchase = "فاتورة شراء جديدة",
        PurSupplier = "المورد",
        PurSupplierRef = "مرجع فاتورة المورد",
        PurInvoiceDate = "تاريخ الفاتورة",
        PurUnitCost = "سعر الشراء (د.ج)",
        PurPaidAmount = "المبلغ المدفوع (د.ج)",
        PurRemainingDebt = "الباقي ديناً",
        PurPaid = "مدفوعة",
        PurPartial = "مدفوعة جزئياً",
        PurUnpaid = "غير مدفوعة",
        PurSubmitPurchase = "حفظ المشتريات وتحديث المخزون",
        PurSearchPlaceholder = "ابحث باسم المنتج أو امسح الباركود...",

        ExpNewExpense = "تسجيل مصروف جديد",
        ExpCategory = "فئة المصروف",
        ExpAmount = "المبلغ (د.ج)",
        ExpDescription = "البيان / الوصف",
        ExpDeductCash = "خصم من رصيد الصندوق الحالي",
        ExpSelectSupplier = "المورد المعني",
        ExpCategories = new Dictionary<string, string>
        {
            ["rent"] = "إيجار",
            ["electricity"] = "كهرباء",
            ["water"] = "ماء",
            ["transport"] = "نقل",
            ["maintenance"] = "صيانة",
            ["salaries"] = "رواتب",
            ["supplier_payment"] = "دفعة مورد",
            ["other"] = "مصاريف أخرى",
        },

        CashOpenTitle = "فتح جلسة صندوق جديدة",
        CashOpeningCash = "الرصيد الافتتاحي (د.ج)",
        CashOpeningFloat = "صرف إضافي (د.ج)",
        CashOpenBtn = "فتح الجلسة",
        CashActiveSession = "الجلسة الحالية المفتوحة",
        CashSales = "المبيعات النقدية (+)",
        CashReturns = "المرتجعات النقدية (-)",
        CashExpenses = "المصاريف النقدية (-)",
        CashSupplierPayments = "دفعات الموردين (-)",
        CashExpectedCash = "النقد المتوقع في الصندوق",
        CashCloseSession = "إغلاق الصندوق",
        CashActualCash = "المبلغ الفعلي المعدود (د.ج)",
        CashDifference = "فرق الصندوق",
        CashSurplus = "فائض",
        CashShortage = "عجز",
        CashBalanced = "مطابق",
        CashHistory = "سجل الجلسات السابقة",
        CashOpenedAt = "وقت الفتح",
        CashClosedAt = "وقت الإغلاق",

        RepSalesReport = "تقارير المبيعات",
        RepProfitReport = "تقارير الأرباح",
        RepInventoryReport = "تقارير المخزون",
        RepPurchaseReport = "تقارير المشتريات",
        RepExpensesReport = "تقارير المصاريف",
        RepCashReport = "تقارير الصندوق",
        RepSessionsReport = "تقارير الجلسات",
        RepSessionsCount = "عدد الجلسات",
        RepSessionNumber = "الجلسة",
        RepSessionStatus = "الحالة",
        RepSessionDetails = "تفاصيل الجلسة",
        RepInvoicesCount = "الفواتير",
        RepReturnsCount = "المرتجعات",
        RepExpensesCountLabel = "المصاريف",
        RepStillOpen = "مفتوحة حالياً",
        RepClosedStatus = "مغلقة",
        RepByProduct = "حسب المنتج",
        RepByCategory = "حسب الفئة",
        RepByCashier = "حسب الكاشير",
        RepCogs = "تكلفة البضاعة المباعة",
        RepMargin = "الربح الإجمالي",
        RepExpenseCount = "عدد العمليات",
        RepSupplierPayments = "مدفوعات الموردين",
        RepClearFilters = "مسح الفلاتر",
        RepAllCategories = "جميع الفئات",
        RepAllSuppliers = "جميع الموردين",
        RepSupplierBalances = "أرصدة وديون الموردين",
        RepTotalDebt = "إجمالي ديون الموردين",
        RepSessionDetailsTitle = "تفاصيل جلسة الصندوق",

        UsrNewUser = "مستخدم جديد",
        UsrEditUser = "تعديل مستخدم",
        UsrRole = "الدور والصلاحية",
        UsrResetPassword = "كلمة مرور جديدة (اتركها فارغة للإبقاء)",
        UsrPermissionsMatrix = "مصفوفة الصلاحيات",
        UsrAuditLogs = "سجل التدقيق الأمني",
        UsrAction = "العملية",
        UsrEntity = "السجل",
        UsrPermissionKey = "مفتاح الصلاحية",

        SetStoreSection = "معلومات المتجر",
        SetReceiptSection = "الوصل الحراري والترقيم",
        SetInventorySection = "قواعد المخزون والتكلفة",
        SetBackupSection = "النسخ الاحتياطي والاستعادة SQLite",
        SetStorePhone = "الهاتف",
        SetStoreAddress = "العنوان",
        SetPaperWidth = "عرض ورق الطابعة الحرارية",
        SetFooterFr = "تذييل الوصل (FR)",
        SetFooterAr = "تذييل الوصل (AR)",
        SetAllowNegativeStock = "السماح بالبيع عند نفاد المخزون (سالب)",
        SetCostingPolicy = "سياسة تحديث تكلفة الشراء",
        SetLastCost = "آخر سعر شراء",
        SetWeightedAvg = "متوسط التكلفة المرجح",
        SetKeepExisting = "الإبقاء على التكلفة الحالية",
        SetExpiryDays = "تنبيه الصلاحية قبل (يوم)",
        SetCreateBackup = "إنشاء نسخة احتياطية موثقة",
        SetImportBackup = "استيراد نسخة احتياطية (.db)",
        SetImportBackupConfirm = "هل تريد استيراد واستعادة هذا الملف؟ سيتم استبدال قاعدة البيانات الحالية بعد إنشاء نسخة أمان تلقائية.",
        SetImportBackupSuccess = "تم استيراد النسخة الاحتياطية واستعادتها بنجاح.",
        SetImportBackupInvalidExt = "يرجى اختيار ملف قاعدة بيانات صالح بصيغة (.db).",
        SetRestoreBtn = "استعادة",
        SetRestoreConfirm = "هل تريد استعادة هذه النسخة؟ سيتم إنشاء نسخة أمان تلقائية للبيانات الحالية قبل الاستبدال.",
        SetAutoBackup = "النسخ الاحتياطي التلقائي مفعل",
        SetUpdateSection = "تحديثات البرنامج (دون إلغاء التثبيت)",
        SetUpdateDesc = "حدّث برنامج OmniPOS مباشرة دون حذف النسخة السابقة ودون المساس بقاعدة البيانات المحلية.",
        SetUpdateManifestUrl = "رابط أو مسار ملف التحديث (update-manifest.json)",
        SetCurrentVersion = "الإصدار الحالي المثبت",
        SetCheckUpdatesBtn = "البحث عن تحديثات",
        SetInstallUpdateBtn = "تنزيل وتثبيت التحديث",
        SetInstallLocalUpdateBtn = "تثبيت حزمة تحديث محلية (.exe / .zip)",
        SetUpdateUpToDate = "البرنامج محدّث بالفعل إلى أحدث إصدار.",
        SetUpdateAvailable = "يتوفر إصدار جديد",
        SetUpdateDownloading = "جاري تنزيل الحزمة والتحقق من SHA-256...",
        SetUpdateConfirmInstall = "سيتم إغلاق البرنامج مؤقتاً لتطبيق التحديث مع الحفاظ على جميع بياناتك ثم إعادة تشغيله. هل تريد المتابعة؟",
        SetDataManagementSection = "إدارة البيانات (Gestion des données)",
        SetDataManagementAdminOnly = "عمليات حساسة متاحة للمسؤول فقط.",
        SetDeleteAllProducts = "حذف جميع المنتجات",
        SetDeleteAllProductsDesc = "حذف كل المنتجات من المخزون نهائياً مع الحفاظ على الفواتير السابقة.",
        SetDeleteAllProductsConfirm = "تحذير: سيتم حذف جميع المنتجات من المخزون نهائياً مع الحفاظ على الفواتير السابقة. هل أنت متأكد من المتابعة؟",
        SetDeleteAllProductsSuccess = "تم حذف جميع المنتجات مع الحفاظ على الفواتير السابقة.",
        SetResetAllStock = "إعادة ضبط مخزون كل المنتجات إلى 0",
        SetResetAllStockDesc = "تعيين كمية المخزون لجميع المنتجات إلى 0.",
        SetResetAllStockConfirm = "هل تريد تأكيد إعادة ضبط مخزون كل المنتجات إلى 0؟",
        SetResetAllStockSuccess = "تمت إعادة ضبط مخزون كل المنتجات إلى 0.",
        SetResetNegativeStock = "إعادة ضبط مخزون المنتجات التي مخزونها بالسالب إلى 0",
        SetResetNegativeStockDesc = "تصفير مخزون المنتجات التي قيمتها أقل من 0 فقط.",
        SetResetNegativeStockConfirm = "هل تريد تأكيد إعادة ضبط مخزون المنتجات السالب إلى 0؟",
        SetResetNegativeStockSuccess = "تمت إعادة ضبط المخزون السالب إلى 0.",

        AboutTitle = "حول برنامج OmniPOS",
        AboutSubtitle = "نظام ذكي لنقاط البيع وإدارة المخزون للمحلات التجارية والسوبرماركت",
        AboutCompanyLabel = "الشركة المصنعة والمطورة",
        AboutCompanyName = "OmniFlare",
        AboutCompanyDesc = "حلول برمجية احترافية متخصصة في أنظمة البيع السريع، إدارة المخزون، والعمليات التجارية اليومية.",
        AboutFeaturesTitle = "المزايا الأساسية للنظام",
        AboutFeatures = new[]
        {
            "نقطة بيع سريعة تدعم قارئ الباركود USB والبيع بالوحدة والحزمة تلقائياً",
            "إدارة شاملة للمنتجات والمخزون مع استيراد قوائم CSV الكبيرة",
            "متابعة الموردين وفواتير المشتريات والمرتجعات والمصاريف",
            "جلسات الصندوق، التقارير المالية التفصيلية، والتصدير والنسخ الاحتياطي",
        },
        AboutRights = "جميع الحقوق محفوظة",
        TourTitle = "الجولات الإرشادية التفاعلية",
        TourSubtitle = "ابدأ جولة خطوة بخطوة حسب صلاحيات حسابك أو استعرض اختصارات العمل.",
        TourStartBtn = "بدء الجولة",
        TourRestartBtn = "إعادة التشغيل",
        TourResetBtn = "إعادة ضبط التقدم",
        TourNextBtn = "التالي →",
        TourPrevBtn = "← السابق",
        TourFinishBtn = "إنهاء ✓",
        TourCompletedBadge = "مكتملة ✓",
    };
}
