using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.IO;
using System.Linq;
using System.Text;
using OmniPOS.Wpf.Core;
using OmniPOS.Wpf.Localization;
using OmniPOS.Wpf.Models;

namespace OmniPOS.Wpf.ViewModels;

public sealed class ProductsViewModel : ObservableObject
{
    private readonly MainViewModel _main;
    private List<Product> _allProducts = new();
    private List<Product> _filteredProducts = new();
    private const int PageSize = 40;

    public bool CanManage => _main.HasPerm(PermissionKeys.ProductsManage);
    public bool CanEditPrice => _main.HasPerm(PermissionKeys.ProductsEditPrice);

    private string _searchTerm = string.Empty;
    public string SearchTerm
    {
        get => _searchTerm;
        set { if (SetProperty(ref _searchTerm, value)) { CurrentPage = 1; ApplyFilter(); } }
    }

    private long? _filterCategoryId;
    public long? FilterCategoryId
    {
        get => _filterCategoryId;
        set { if (SetProperty(ref _filterCategoryId, value)) { CurrentPage = 1; ApplyFilter(); } }
    }

    private bool _favoritesOnly;
    public bool FavoritesOnly
    {
        get => _favoritesOnly;
        set { if (SetProperty(ref _favoritesOnly, value)) { CurrentPage = 1; ApplyFilter(); } }
    }

    private int _currentPage = 1;
    public int CurrentPage
    {
        get => _currentPage;
        private set { if (SetProperty(ref _currentPage, value)) OnPropertyChanged(nameof(PageDisplay)); }
    }

    private int _totalPages = 1;
    public int TotalPages
    {
        get => _totalPages;
        private set { if (SetProperty(ref _totalPages, value)) OnPropertyChanged(nameof(PageDisplay)); }
    }

    public string PageDisplay => $"{CurrentPage} / {TotalPages} ({_filteredProducts.Count})";

    // Product Modal State
    private bool _isProductModalOpen;
    public bool IsProductModalOpen { get => _isProductModalOpen; set => SetProperty(ref _isProductModalOpen, value); }
    public bool IsEditingProduct => _editingProductId.HasValue;
    private long? _editingProductId;

    private string _formNameFr = "";
    public string FormNameFr { get => _formNameFr; set => SetProperty(ref _formNameFr, value); }
    private string _formNameAr = "";
    public string FormNameAr { get => _formNameAr; set => SetProperty(ref _formNameAr, value); }
    private long? _formCategoryId;
    public long? FormCategoryId { get => _formCategoryId; set => SetProperty(ref _formCategoryId, value); }
    private string _formDescription = "";
    public string FormDescription { get => _formDescription; set => SetProperty(ref _formDescription, value); }
    private string _formUnitBarcode = "";
    public string FormUnitBarcode { get => _formUnitBarcode; set => SetProperty(ref _formUnitBarcode, value); }
    private string _formExtraBarcodes = "";
    public string FormExtraBarcodes { get => _formExtraBarcodes; set => SetProperty(ref _formExtraBarcodes, value); }
    private string _formPurchasePrice = "0";
    public string FormPurchasePrice { get => _formPurchasePrice; set => SetProperty(ref _formPurchasePrice, value); }
    private string _formSellingPrice = "0";
    public string FormSellingPrice { get => _formSellingPrice; set => SetProperty(ref _formSellingPrice, value); }
    private bool _formHasPack;
    public bool FormHasPack { get => _formHasPack; set => SetProperty(ref _formHasPack, value); }
    private string _formPackBarcode = "";
    public string FormPackBarcode { get => _formPackBarcode; set => SetProperty(ref _formPackBarcode, value); }
    private string _formPackPrice = "";
    public string FormPackPrice { get => _formPackPrice; set => SetProperty(ref _formPackPrice, value); }
    private string _formUnitsPerPack = "6";
    public string FormUnitsPerPack { get => _formUnitsPerPack; set => SetProperty(ref _formUnitsPerPack, value); }
    private string _formMinStock = "5";
    public string FormMinStock { get => _formMinStock; set => SetProperty(ref _formMinStock, value); }
    private string _formInitialStock = "0";
    public string FormInitialStock { get => _formInitialStock; set => SetProperty(ref _formInitialStock, value); }
    private bool _formAllowDecimal;
    public bool FormAllowDecimal { get => _formAllowDecimal; set => SetProperty(ref _formAllowDecimal, value); }
    private string _formExpirationDate = "";
    public string FormExpirationDate { get => _formExpirationDate; set => SetProperty(ref _formExpirationDate, value); }
    private bool _formIsActive = true;
    public bool FormIsActive { get => _formIsActive; set => SetProperty(ref _formIsActive, value); }
    private bool _formIsFavorite;
    public bool FormIsFavorite { get => _formIsFavorite; set => SetProperty(ref _formIsFavorite, value); }

    // Category Modal State
    private bool _isCategoryModalOpen;
    public bool IsCategoryModalOpen { get => _isCategoryModalOpen; set => SetProperty(ref _isCategoryModalOpen, value); }
    private string _newCatFr = "";
    public string NewCatFr { get => _newCatFr; set => SetProperty(ref _newCatFr, value); }
    private string _newCatAr = "";
    public string NewCatAr { get => _newCatAr; set => SetProperty(ref _newCatAr, value); }

    // CSV Import Modal State
    private bool _isCsvModalOpen;
    public bool IsCsvModalOpen { get => _isCsvModalOpen; set => SetProperty(ref _isCsvModalOpen, value); }
    private string _csvRawText = "";
    private ParsedCsvResult? _csvPreview;
    public ParsedCsvResult? CsvPreview
    {
        get => _csvPreview;
        private set
        {
            if (SetProperty(ref _csvPreview, value))
            {
                OnPropertyChanged(nameof(HasCsvPreview));
                OnPropertyChanged(nameof(CsvSummaryLine));
            }
        }
    }
    public bool HasCsvPreview => CsvPreview != null;
    public string CsvSummaryLine => CsvPreview == null
        ? ""
        : $"{TranslationService.Instance.T.ProdTotalRowsFound}: {CsvPreview.TotalRows} · {TranslationService.Instance.T.ProdWarningsDetected}: {CsvPreview.WarningSummary.Values.Sum()}";

    private string _csvDuplicateStrategy = "update";
    public string CsvDuplicateStrategy { get => _csvDuplicateStrategy; set => SetProperty(ref _csvDuplicateStrategy, value); }
    private bool _csvUpdatePrices = true;
    public bool CsvUpdatePrices { get => _csvUpdatePrices; set => SetProperty(ref _csvUpdatePrices, value); }
    private bool _csvImportStock = true;
    public bool CsvImportStock { get => _csvImportStock; set => SetProperty(ref _csvImportStock, value); }
    private bool _csvClampNegative = true;
    public bool CsvClampNegative { get => _csvClampNegative; set => SetProperty(ref _csvClampNegative, value); }
    private bool _csvAutoCreateCat = true;
    public bool CsvAutoCreateCat { get => _csvAutoCreateCat; set => SetProperty(ref _csvAutoCreateCat, value); }
    private CsvImportResult? _csvImportResult;
    public CsvImportResult? CsvImportResult
    {
        get => _csvImportResult;
        private set { if (SetProperty(ref _csvImportResult, value)) OnPropertyChanged(nameof(HasCsvImportResult)); }
    }
    public bool HasCsvImportResult => CsvImportResult != null;

    public ObservableCollection<Category> Categories { get; } = new();
    public ObservableCollection<Product> Products { get; } = new();
    public ObservableCollection<ParsedCsvProductRow> CsvPreviewRows { get; } = new();

    public RelayCommand RefreshCommand { get; }
    public RelayCommand OpenNewProductCommand { get; }
    public RelayCommand<Product> EditProductCommand { get; }
    public RelayCommand<Product> DeleteProductCommand { get; }
    public RelayCommand SaveProductCommand { get; }
    public RelayCommand CloseProductModalCommand { get; }
    public RelayCommand OpenCategoryModalCommand { get; }
    public RelayCommand CloseCategoryModalCommand { get; }
    public RelayCommand CreateCategoryCommand { get; }
    public RelayCommand<Category> DeleteCategoryCommand { get; }
    public RelayCommand OpenCsvModalCommand { get; }
    public RelayCommand CloseCsvModalCommand { get; }
    public RelayCommand ChooseCsvFileCommand { get; }
    public RelayCommand DownloadCsvTemplateCommand { get; }
    public RelayCommand RunCsvImportCommand { get; }
    public RelayCommand ExportCsvCommand { get; }
    public RelayCommand PrevPageCommand { get; }
    public RelayCommand NextPageCommand { get; }

    public ProductsViewModel(MainViewModel main)
    {
        _main = main;
        RefreshCommand = new RelayCommand(Load);
        OpenNewProductCommand = new RelayCommand(OpenNewProduct);
        EditProductCommand = new RelayCommand<Product>(OpenEditProduct);
        DeleteProductCommand = new RelayCommand<Product>(DeleteProduct);
        SaveProductCommand = new RelayCommand(SaveProduct);
        CloseProductModalCommand = new RelayCommand(() => IsProductModalOpen = false);
        OpenCategoryModalCommand = new RelayCommand(() => IsCategoryModalOpen = true);
        CloseCategoryModalCommand = new RelayCommand(() => IsCategoryModalOpen = false);
        CreateCategoryCommand = new RelayCommand(CreateCategory);
        DeleteCategoryCommand = new RelayCommand<Category>(DeleteCategory);
        OpenCsvModalCommand = new RelayCommand(() =>
        {
            _csvRawText = "";
            CsvPreview = null;
            CsvPreviewRows.Clear();
            CsvImportResult = null;
            IsCsvModalOpen = true;
        });
        CloseCsvModalCommand = new RelayCommand(() => IsCsvModalOpen = false);
        ChooseCsvFileCommand = new RelayCommand(ChooseCsvFile);
        DownloadCsvTemplateCommand = new RelayCommand(DownloadCsvTemplate);
        RunCsvImportCommand = new RelayCommand(RunCsvImport);
        ExportCsvCommand = new RelayCommand(ExportProductsCsv);
        PrevPageCommand = new RelayCommand(() => { if (CurrentPage > 1) { CurrentPage--; ApplyFilter(); } });
        NextPageCommand = new RelayCommand(() => { if (CurrentPage < TotalPages) { CurrentPage++; ApplyFilter(); } });

        Load();
    }

    public void Load()
    {
        Categories.Clear();
        foreach (var c in _main.Service.ListCategories()) Categories.Add(c);
        _allProducts = _main.Service.ListProducts(includeInactive: true);
        ApplyFilter();
    }

    private void ApplyFilter()
    {
        IEnumerable<Product> q = _allProducts;
        if (FilterCategoryId.HasValue) q = q.Where(p => p.CategoryId == FilterCategoryId.Value);
        if (FavoritesOnly) q = q.Where(p => p.IsFavorite);
        string term = (SearchTerm ?? string.Empty).Trim();
        if (!string.IsNullOrEmpty(term))
        {
            q = q.Where(p =>
                p.NameFr.Contains(term, StringComparison.OrdinalIgnoreCase) ||
                p.NameAr.Contains(term, StringComparison.OrdinalIgnoreCase) ||
                (p.UnitBarcode != null && p.UnitBarcode.Contains(term, StringComparison.OrdinalIgnoreCase)) ||
                (p.PackBarcode != null && p.PackBarcode.Contains(term, StringComparison.OrdinalIgnoreCase)) ||
                (p.ExtraBarcodes != null && p.ExtraBarcodes.Any(b => b.Contains(term, StringComparison.OrdinalIgnoreCase))));
        }

        _filteredProducts = q.ToList();
        TotalPages = Math.Max(1, (int)Math.Ceiling(_filteredProducts.Count / (double)PageSize));
        if (CurrentPage > TotalPages) CurrentPage = TotalPages;

        Products.Clear();
        foreach (var p in _filteredProducts.Skip((CurrentPage - 1) * PageSize).Take(PageSize)) Products.Add(p);
        OnPropertyChanged(nameof(PageDisplay));
    }

    private void OpenNewProduct()
    {
        if (!CanManage) return;
        _editingProductId = null;
        OnPropertyChanged(nameof(IsEditingProduct));
        FormNameFr = "";
        FormNameAr = "";
        FormCategoryId = Categories.FirstOrDefault()?.Id;
        FormDescription = "";
        FormUnitBarcode = "";
        FormExtraBarcodes = "";
        FormPurchasePrice = "0";
        FormSellingPrice = "0";
        FormHasPack = false;
        FormPackBarcode = "";
        FormPackPrice = "";
        FormUnitsPerPack = "6";
        FormMinStock = "5";
        FormInitialStock = "0";
        FormAllowDecimal = false;
        FormExpirationDate = "";
        FormIsActive = true;
        FormIsFavorite = false;
        IsProductModalOpen = true;
    }

    private void OpenEditProduct(Product? p)
    {
        if (p == null || !CanManage) return;
        _editingProductId = p.Id;
        OnPropertyChanged(nameof(IsEditingProduct));
        FormNameFr = p.NameFr;
        FormNameAr = p.NameAr;
        FormCategoryId = p.CategoryId;
        FormDescription = p.Description ?? "";
        FormUnitBarcode = p.UnitBarcode ?? "";
        FormExtraBarcodes = p.ExtraBarcodes != null ? string.Join(", ", p.ExtraBarcodes) : "";
        FormPurchasePrice = FormatHelper.CentsToInput(p.PurchasePriceCents);
        FormSellingPrice = FormatHelper.CentsToInput(p.UnitSellingPriceCents);
        FormHasPack = p.HasPack;
        FormPackBarcode = p.PackBarcode ?? "";
        FormPackPrice = FormatHelper.CentsToInput(p.PackSellingPriceCents);
        FormUnitsPerPack = p.UnitsPerPack.ToString();
        FormMinStock = FormatHelper.FormatQty(p.MinStockQty);
        FormInitialStock = FormatHelper.FormatQty(p.StockQty);
        FormAllowDecimal = p.AllowDecimal;
        FormExpirationDate = p.ExpirationDate ?? "";
        FormIsActive = p.IsActive;
        FormIsFavorite = p.IsFavorite;
        IsProductModalOpen = true;
    }

    private void SaveProduct()
    {
        if (_main.CurrentUser == null) return;
        try
        {
            var extras = FormExtraBarcodes
                .Split(new[] { ',', ';', '\n' }, StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
                .ToList();
            int upp = int.TryParse(FormUnitsPerPack, out int u) ? u : 6;
            double minStock = FormatHelper.TryParseDouble(FormMinStock, out double ms) ? ms : 5;
            double initStock = FormatHelper.TryParseDouble(FormInitialStock, out double init) ? init : 0;

            var input = new ProductInput
            {
                NameFr = FormNameFr,
                NameAr = FormNameAr,
                CategoryId = FormCategoryId,
                Description = FormDescription,
                UnitBarcode = FormUnitBarcode,
                ExtraBarcodes = extras,
                PurchasePriceCents = FormatHelper.InputToCents(FormPurchasePrice),
                UnitSellingPriceCents = FormatHelper.InputToCents(FormSellingPrice),
                HasPack = FormHasPack,
                PackBarcode = FormPackBarcode,
                PackSellingPriceCents = FormHasPack ? FormatHelper.InputToCents(FormPackPrice) : null,
                UnitsPerPack = upp,
                MinStockQty = minStock,
                InitialStockQty = initStock,
                AllowDecimal = FormAllowDecimal,
                ExpirationDate = string.IsNullOrWhiteSpace(FormExpirationDate) ? null : FormExpirationDate.Trim(),
                IsActive = FormIsActive,
                IsFavorite = FormIsFavorite,
            };

            if (_editingProductId.HasValue)
            {
                _main.Service.UpdateProduct(_main.CurrentUser, _editingProductId.Value, input, CanEditPrice);
            }
            else
            {
                _main.Service.CreateProduct(_main.CurrentUser, input);
            }

            IsProductModalOpen = false;
            Load();
            _main.ShowToast(TranslationService.Instance.T.SaveBtn);
        }
        catch (Exception ex)
        {
            _main.ShowToast(ex.Message, isError: true);
        }
    }

    private void DeleteProduct(Product? p)
    {
        if (p == null || _main.CurrentUser == null || !CanManage) return;
        if (!_main.Dialogs.Confirm(TranslationService.Instance.T.ProdConfirmDeleteProduct, TranslationService.Instance.T.ConfirmTitle))
            return;

        try
        {
            _main.Service.DeleteProduct(_main.CurrentUser, p.Id);
            Load();
            _main.ShowToast(TranslationService.Instance.T.ProdProductDeleted);
        }
        catch (Exception ex)
        {
            _main.ShowToast(ex.Message, isError: true);
        }
    }

    private void CreateCategory()
    {
        if (_main.CurrentUser == null || !CanManage) return;
        try
        {
            _main.Service.CreateCategory(_main.CurrentUser, NewCatFr, NewCatAr);
            NewCatFr = "";
            NewCatAr = "";
            Load();
        }
        catch (Exception ex)
        {
            _main.ShowToast(ex.Message, isError: true);
        }
    }

    private void DeleteCategory(Category? c)
    {
        if (c == null || _main.CurrentUser == null || !CanManage) return;
        try
        {
            _main.Service.DeleteCategory(_main.CurrentUser, c.Id);
            Load();
        }
        catch (Exception ex)
        {
            _main.ShowToast(ex.Message, isError: true);
        }
    }

    private void ChooseCsvFile()
    {
        string? file = _main.Dialogs.OpenFile("CSV files (*.csv;*.txt)|*.csv;*.txt|All files (*.*)|*.*");
        if (string.IsNullOrWhiteSpace(file)) return;

        _csvRawText = File.ReadAllText(file, Encoding.UTF8);
        CsvImportResult = null;
        var parsed = CsvProductParser.ParseProductCsv(_csvRawText);
        CsvPreview = parsed;
        CsvPreviewRows.Clear();
        foreach (var row in parsed.Rows.Take(20)) CsvPreviewRows.Add(row);
    }

    private void DownloadCsvTemplate()
    {
        string? file = _main.Dialogs.SaveFile("omnipos_products_template.csv", "CSV file (*.csv)|*.csv");
        if (string.IsNullOrWhiteSpace(file)) return;
        File.WriteAllText(file, CsvProductParser.GenerateSampleCsvTemplate(), Encoding.UTF8);
        _main.ShowToast(TranslationService.Instance.T.ProdExportSuccess);
    }

    private void RunCsvImport()
    {
        if (_main.CurrentUser == null || string.IsNullOrWhiteSpace(_csvRawText)) return;
        try
        {
            var result = _main.Service.ImportProductsFromCsv(
                _main.CurrentUser,
                _csvRawText,
                CanEditPrice,
                CsvDuplicateStrategy,
                CsvUpdatePrices,
                CsvImportStock,
                CsvClampNegative,
                CsvAutoCreateCat);
            CsvImportResult = result;
            Load();
            _main.ShowToast(TranslationService.Instance.T.ProdImportComplete);
        }
        catch (Exception ex)
        {
            _main.ShowToast(ex.Message, isError: true);
        }
    }

    private void ExportProductsCsv()
    {
        string? file = _main.Dialogs.SaveFile($"omnipos_products_{FormatHelper.TodayIso()}.csv", "CSV file (*.csv)|*.csv");
        if (string.IsNullOrWhiteSpace(file)) return;

        var sb = new StringBuilder();
        sb.AppendLine("name_fr,name_ar,category,unit_barcode,purchase_price,sale_price,has_pack,pack_barcode,pack_price,units_per_pack,stock_quantity,min_stock");
        foreach (var p in _allProducts)
        {
            string Esc(string? s) => "\"" + (s ?? "").Replace("\"", "\"\"") + "\"";
            sb.AppendLine(string.Join(",",
                Esc(p.NameFr),
                Esc(p.NameAr),
                Esc(p.CategoryNameFr),
                Esc(p.UnitBarcode),
                FormatHelper.CentsToInput(p.PurchasePriceCents),
                FormatHelper.CentsToInput(p.UnitSellingPriceCents),
                p.HasPack ? "1" : "0",
                Esc(p.PackBarcode),
                FormatHelper.CentsToInput(p.PackSellingPriceCents),
                p.UnitsPerPack.ToString(),
                FormatHelper.FormatQty(p.StockQty),
                FormatHelper.FormatQty(p.MinStockQty)));
        }
        File.WriteAllText(file, "\uFEFF" + sb, Encoding.UTF8);
        _main.ShowToast(TranslationService.Instance.T.ProdExportSuccess);
    }
}
