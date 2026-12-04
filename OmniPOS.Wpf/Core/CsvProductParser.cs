using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;

namespace OmniPOS.Wpf.Core;

public enum CsvRowWarning
{
    MissingName,
    NegativeStock,
    PriceBelowCost,
    ExtremePrice,
    InvalidPrice,
    DuplicateBarcodeInFile
}

public sealed class ParsedCsvProductRow
{
    public int RowNumber { get; set; }
    public string Codeart { get; set; } = string.Empty;
    public string NameFr { get; set; } = string.Empty;
    public string NameAr { get; set; } = string.Empty;
    public string? UnitBarcode { get; set; }
    public string Reference { get; set; } = string.Empty;
    public long PurchasePriceCents { get; set; }
    public long UnitSellingPriceCents { get; set; }
    public string Family { get; set; } = string.Empty;
    public string Brand { get; set; } = string.Empty;
    public string SalesUnit { get; set; } = string.Empty;
    public double StockQuantity { get; set; }
    public double? MinStockQty { get; set; }
    public string? PackBarcode { get; set; }
    public long? PackSellingPriceCents { get; set; }
    public int? UnitsPerPack { get; set; }
    public string? Description { get; set; }
    public bool AllowDecimal { get; set; }
    public List<CsvRowWarning> Warnings { get; set; } = new();
}

public sealed class ParsedCsvResult
{
    public List<string> Headers { get; set; } = new();
    public char Delimiter { get; set; } = ',';
    public List<ParsedCsvProductRow> Rows { get; set; } = new();
    public int TotalRows { get; set; }
    public Dictionary<CsvRowWarning, int> WarningSummary { get; set; } = new();
}

public static class CsvProductParser
{
    private static readonly HashSet<string> DecimalUnits = new(StringComparer.OrdinalIgnoreCase)
    {
        "kg", "g", "gr", "l", "litre", "liter", "ml", "vrac", "m"
    };

    private static char DetectDelimiter(string text)
    {
        bool inQuotes = false;
        int commas = 0, semis = 0, tabs = 0;
        for (int i = 0; i < text.Length; i++)
        {
            char ch = text[i];
            if (ch == '"')
            {
                if (inQuotes && i + 1 < text.Length && text[i + 1] == '"') i++;
                else inQuotes = !inQuotes;
                continue;
            }
            if (!inQuotes)
            {
                if (ch == '\n' || ch == '\r') break;
                if (ch == ',') commas++;
                else if (ch == ';') semis++;
                else if (ch == '\t') tabs++;
            }
        }
        if (semis > commas && semis >= tabs) return ';';
        if (tabs > commas && tabs > semis) return '\t';
        return ',';
    }

    public static (char Delimiter, List<List<string>> Records) ParseCsvRows(string rawText)
    {
        string clean = rawText.TrimStart('\uFEFF');
        char delimiter = DetectDelimiter(clean);
        var records = new List<List<string>>();
        var currentRow = new List<string>();
        var currentField = new StringBuilder();
        bool inQuotes = false;

        for (int i = 0; i < clean.Length; i++)
        {
            char ch = clean[i];
            if (inQuotes)
            {
                if (ch == '"')
                {
                    if (i + 1 < clean.Length && clean[i + 1] == '"')
                    {
                        currentField.Append('"');
                        i++;
                    }
                    else
                    {
                        inQuotes = false;
                    }
                }
                else
                {
                    currentField.Append(ch);
                }
                continue;
            }

            if (ch == '"')
            {
                inQuotes = true;
            }
            else if (ch == delimiter)
            {
                currentRow.Add(currentField.ToString());
                currentField.Clear();
            }
            else if (ch == '\r')
            {
                if (i + 1 < clean.Length && clean[i + 1] == '\n') i++;
                currentRow.Add(currentField.ToString());
                records.Add(currentRow);
                currentRow = new List<string>();
                currentField.Clear();
            }
            else if (ch == '\n')
            {
                currentRow.Add(currentField.ToString());
                records.Add(currentRow);
                currentRow = new List<string>();
                currentField.Clear();
            }
            else
            {
                currentField.Append(ch);
            }
        }

        if (currentField.Length > 0 || currentRow.Count > 0)
        {
            currentRow.Add(currentField.ToString());
            records.Add(currentRow);
        }

        var nonEmpty = records.Where(r => r.Any(cell => !string.IsNullOrWhiteSpace(cell))).ToList();
        return (delimiter, nonEmpty);
    }

    private static string NormalizeHeader(string header)
    {
        string h = header.Trim().TrimStart('\uFEFF').ToLowerInvariant();
        return Regex.Replace(h, @"[\s\-./]+", "_");
    }

    private static string CleanText(string? val)
    {
        if (string.IsNullOrEmpty(val)) return string.Empty;
        string singleLine = Regex.Replace(val, @"[\r\n]+", " ");
        return Regex.Replace(singleLine, @"\s{2,}", " ").Trim();
    }

    private static (double? Value, bool Invalid) ParseCsvNumber(string? raw)
    {
        if (string.IsNullOrWhiteSpace(raw)) return (null, false);
        string trimmed = Regex.Replace(raw.Trim(), @"\s+", "");
        if (trimmed.Length == 0) return (null, false);
        string normalized = !trimmed.Contains('.') && trimmed.Contains(',')
            ? trimmed.Replace(',', '.')
            : trimmed;
        if (double.TryParse(normalized, NumberStyles.Any, CultureInfo.InvariantCulture, out double num) && double.IsFinite(num))
        {
            return (num, false);
        }
        return (null, true);
    }

    public static ParsedCsvResult ParseProductCsv(string rawText)
    {
        var (delimiter, records) = ParseCsvRows(rawText);
        var summary = Enum.GetValues<CsvRowWarning>().ToDictionary(w => w, _ => 0);

        if (records.Count == 0)
        {
            return new ParsedCsvResult { Delimiter = delimiter, WarningSummary = summary };
        }

        var rawHeaders = records[0];
        var headers = rawHeaders.Select(NormalizeHeader).ToList();
        int IdxOf(params string[] aliases)
        {
            foreach (var a in aliases)
            {
                int idx = headers.IndexOf(a);
                if (idx >= 0) return idx;
            }
            return -1;
        }

        int colCodeart = IdxOf("codeart", "code_art", "code", "sku", "article_code");
        int colDesignation = IdxOf("designation", "name_fr", "name", "product_name", "libelle", "nom", "article");
        int colNameAr = IdxOf("name_ar", "designation_ar", "arabic_name", "nom_ar");
        int colBarcode = IdxOf("barcode", "unit_barcode", "code_barre", "code_barres", "ean", "gtin");
        int colReference = IdxOf("reference", "ref");
        int colPurchase = IdxOf("purchase_price", "cost_price", "cost", "prix_achat", "purchase_price_dzd", "pa");
        int colSale = IdxOf("sale_price", "selling_price", "unit_selling_price", "price", "prix_vente", "pv");
        int colFamily = IdxOf("family", "famille", "category", "categorie", "category_name");
        int colBrand = IdxOf("brand", "marque");
        int colSalesUnit = IdxOf("sales_unit", "unit", "unite", "uom");
        int colStock = IdxOf("stock_quantity", "stock_qty", "stock", "qty", "quantite", "qte");
        int colAvail = IdxOf("available_quantity", "available_qty", "qte_disponible");
        int colMinStock = IdxOf("min_stock_qty", "min_stock", "stock_min");
        int colPackBarcode = IdxOf("pack_barcode", "barcode_pack");
        int colPackPrice = IdxOf("pack_selling_price", "pack_price", "prix_pack");
        int colUnitsPerPack = IdxOf("units_per_pack", "pack_qty", "colisage");

        var seenBarcodes = new HashSet<string>(StringComparer.Ordinal);
        var rows = new List<ParsedCsvProductRow>();

        for (int r = 1; r < records.Count; r++)
        {
            var rec = records[r];
            string Get(int idx) => idx >= 0 && idx < rec.Count ? rec[idx] : string.Empty;

            string codeart = CleanText(Get(colCodeart));
            string designation = CleanText(Get(colDesignation));
            string explicitAr = CleanText(Get(colNameAr));
            string nameFr = !string.IsNullOrEmpty(designation) ? designation : explicitAr;
            string nameAr = !string.IsNullOrEmpty(explicitAr) ? explicitAr : designation;

            string rawBarcode = CleanText(Get(colBarcode));
            string? unitBarcode = string.IsNullOrEmpty(rawBarcode) ? null : rawBarcode;
            string reference = CleanText(Get(colReference));
            string family = CleanText(Get(colFamily));
            string brand = CleanText(Get(colBrand));
            string salesUnit = CleanText(Get(colSalesUnit));

            var warnings = new List<CsvRowWarning>();
            if (string.IsNullOrEmpty(nameFr)) warnings.Add(CsvRowWarning.MissingName);

            if (unitBarcode != null)
            {
                if (!seenBarcodes.Add(unitBarcode))
                    warnings.Add(CsvRowWarning.DuplicateBarcodeInFile);
            }

            var (purchaseVal, purchaseInvalid) = ParseCsvNumber(Get(colPurchase));
            var (saleVal, saleInvalid) = ParseCsvNumber(Get(colSale));
            if (purchaseInvalid || saleInvalid) warnings.Add(CsvRowWarning.InvalidPrice);
            if ((purchaseVal is < 0) || (saleVal is < 0)) warnings.Add(CsvRowWarning.InvalidPrice);

            double purchaseDzd = purchaseVal is >= 0 ? purchaseVal.Value : 0;
            double saleDzd = saleVal is >= 0 ? saleVal.Value : 0;

            long purchaseCents = (long)Math.Round(purchaseDzd * 100.0, MidpointRounding.AwayFromZero);
            long saleCents = (long)Math.Round(saleDzd * 100.0, MidpointRounding.AwayFromZero);

            if (purchaseCents > 100_000_000 || saleCents > 100_000_000) warnings.Add(CsvRowWarning.ExtremePrice);
            if (saleCents > 0 && purchaseCents > saleCents) warnings.Add(CsvRowWarning.PriceBelowCost);

            var (stockVal, _) = ParseCsvNumber(Get(colStock));
            double stockRaw = stockVal ?? ParseCsvNumber(Get(colAvail)).Value ?? 0;
            double stockQty = FormatHelper.RoundQty(stockRaw);
            if (stockQty < 0) warnings.Add(CsvRowWarning.NegativeStock);

            var (minVal, _) = ParseCsvNumber(Get(colMinStock));
            double? minStockQty = minVal is >= 0 ? FormatHelper.RoundQty(minVal.Value) : null;

            string rawPackBarcode = CleanText(Get(colPackBarcode));
            string? packBarcode = string.IsNullOrEmpty(rawPackBarcode) ? null : rawPackBarcode;
            var (packPriceVal, _) = ParseCsvNumber(Get(colPackPrice));
            long? packPriceCents = packPriceVal is >= 0
                ? (long)Math.Round(packPriceVal.Value * 100.0, MidpointRounding.AwayFromZero)
                : null;
            var (unitsPackVal, _) = ParseCsvNumber(Get(colUnitsPerPack));
            int? unitsPerPack = unitsPackVal is >= 2 ? (int)Math.Floor(unitsPackVal.Value) : null;

            bool allowDecimal =
                Math.Abs(Math.Abs(stockQty) - Math.Truncate(Math.Abs(stockQty))) > 1e-9 ||
                (!string.IsNullOrEmpty(salesUnit) && DecimalUnits.Contains(salesUnit)) ||
                Regex.IsMatch(nameFr, @"\bvrac\b", RegexOptions.IgnoreCase);

            var descParts = new List<string>();
            if (!string.IsNullOrEmpty(codeart)) descParts.Add($"Code: {codeart}");
            if (!string.IsNullOrEmpty(reference)) descParts.Add($"Ref: {reference}");
            if (!string.IsNullOrEmpty(brand)) descParts.Add($"Marque: {brand}");
            if (!string.IsNullOrEmpty(salesUnit)) descParts.Add($"Unité: {salesUnit}");
            string? description = descParts.Count > 0 ? string.Join(" · ", descParts) : null;

            foreach (var w in warnings) summary[w]++;

            rows.Add(new ParsedCsvProductRow
            {
                RowNumber = r,
                Codeart = codeart,
                NameFr = nameFr,
                NameAr = nameAr,
                UnitBarcode = unitBarcode,
                Reference = reference,
                PurchasePriceCents = purchaseCents,
                UnitSellingPriceCents = saleCents,
                Family = family,
                Brand = brand,
                SalesUnit = salesUnit,
                StockQuantity = stockQty,
                MinStockQty = minStockQty,
                PackBarcode = packBarcode,
                PackSellingPriceCents = packPriceCents,
                UnitsPerPack = unitsPerPack,
                Description = description,
                AllowDecimal = allowDecimal,
                Warnings = warnings,
            });
        }

        return new ParsedCsvResult
        {
            Headers = rawHeaders.Select(h => h.Trim()).ToList(),
            Delimiter = delimiter,
            Rows = rows,
            TotalRows = rows.Count,
            WarningSummary = summary,
        };
    }

    public static string GenerateSampleCsvTemplate()
    {
        return "\uFEFF" + string.Join("\r\n",
            "codeart,designation,barcode,reference,purchase_price,sale_price,family,brand,sales_unit,vat_rate,stock_quantity,available_quantity",
            "00001,DANETTE DANONE CHOCOLAT,6130646000745,,31.5,35,Produits Laitiers,Danone,,0,24,24",
            "00002,HUILE FLEURIAL 5L,6130112000112,,580,650,Epicerie,Cevital,,0,12,12"
        );
    }
}
