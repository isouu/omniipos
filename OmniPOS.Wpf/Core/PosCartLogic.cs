using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;
using OmniPOS.Wpf.Models;

namespace OmniPOS.Wpf.Core;

public sealed class PosCartLine
{
    public string Key { get; set; } = string.Empty;
    public Product Product { get; set; } = new();
    public bool IsPack { get; set; }
    public double Qty { get; set; }
    public long UnitPriceCents { get; set; }
    public string? BarcodeScanned { get; set; }
}

public sealed class TieredLinePricing
{
    public double Qty { get; set; }
    public int PacksCount { get; set; }
    public double RemainderUnits { get; set; }
    public int UnitsPerPack { get; set; }
    public long UnitPriceCents { get; set; }
    public long PackPriceCents { get; set; }
    public long LineTotalCents { get; set; }
    public bool HasPackPricing { get; set; }
}

public sealed class ProductCategoryGroup
{
    public string CategoryKey { get; set; } = string.Empty;
    public long? CategoryId { get; set; }
    public string CategoryName { get; set; } = string.Empty;
    public List<Product> Products { get; set; } = new();
}

public sealed class HeldInvoice
{
    public string Id { get; set; } = string.Empty;
    public int TicketNumber { get; set; }
    public string Label { get; set; } = string.Empty;
    public string CreatedAt { get; set; } = string.Empty;
    public List<PosCartLine> Items { get; set; } = new();
}

public static class PosCartLogic
{
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        WriteIndented = false,
        PropertyNameCaseInsensitive = true
    };

    public static TieredLinePricing CalculateTieredLinePricing(Product product, double qty)
    {
        double cleanQty = Math.Max(0, FormatHelper.RoundQty(qty));
        long unitPriceCents = product.UnitSellingPriceCents;

        if (product.HasPack && product.UnitsPerPack >= 2)
        {
            int unitsPerPack = product.UnitsPerPack;
            long packPriceCents = product.PackSellingPriceCents ?? (unitPriceCents * unitsPerPack);
            int packsCount = (int)Math.Floor((cleanQty + 1e-9) / unitsPerPack);
            double remainderUnits = Math.Max(0, FormatHelper.RoundQty(cleanQty - packsCount * unitsPerPack));
            long lineTotalCents = packsCount * packPriceCents + (long)Math.Round(remainderUnits * unitPriceCents, MidpointRounding.AwayFromZero);

            return new TieredLinePricing
            {
                Qty = cleanQty,
                PacksCount = packsCount,
                RemainderUnits = remainderUnits,
                UnitsPerPack = unitsPerPack,
                UnitPriceCents = unitPriceCents,
                PackPriceCents = packPriceCents,
                LineTotalCents = lineTotalCents,
                HasPackPricing = packsCount > 0,
            };
        }

        return new TieredLinePricing
        {
            Qty = cleanQty,
            PacksCount = 0,
            RemainderUnits = cleanQty,
            UnitsPerPack = 1,
            UnitPriceCents = unitPriceCents,
            PackPriceCents = unitPriceCents,
            LineTotalCents = (long)Math.Round(cleanQty * unitPriceCents, MidpointRounding.AwayFromZero),
            HasPackPricing = false,
        };
    }

    public static List<ProductCategoryGroup> GroupProductsByCategory(
        IEnumerable<Product> products,
        AppLanguage lang,
        string uncategorizedLabel)
    {
        var groupsMap = new Dictionary<string, ProductCategoryGroup>();
        var comparer = StringComparer.Create(
            new System.Globalization.CultureInfo(lang == AppLanguage.Ar ? "ar-DZ" : "fr-DZ"),
            ignoreCase: true);

        foreach (var product in products)
        {
            bool hasCat = product.CategoryId != null;
            string categoryKey = hasCat ? product.CategoryId!.Value.ToString() : "uncategorized";
            string? rawName = lang == AppLanguage.Ar
                ? (!string.IsNullOrWhiteSpace(product.CategoryNameAr) ? product.CategoryNameAr : product.CategoryNameFr)
                : (!string.IsNullOrWhiteSpace(product.CategoryNameFr) ? product.CategoryNameFr : product.CategoryNameAr);
            string categoryName = hasCat && !string.IsNullOrWhiteSpace(rawName) ? rawName.Trim() : uncategorizedLabel;

            if (!groupsMap.TryGetValue(categoryKey, out var group))
            {
                group = new ProductCategoryGroup
                {
                    CategoryKey = categoryKey,
                    CategoryId = product.CategoryId,
                    CategoryName = categoryName,
                };
                groupsMap[categoryKey] = group;
            }
            group.Products.Add(product);
        }

        var groups = groupsMap.Values.ToList();
        foreach (var g in groups)
        {
            g.Products.Sort((a, b) =>
            {
                string nameA = lang == AppLanguage.Ar
                    ? (!string.IsNullOrWhiteSpace(a.NameAr) ? a.NameAr : a.NameFr)
                    : (!string.IsNullOrWhiteSpace(a.NameFr) ? a.NameFr : a.NameAr);
                string nameB = lang == AppLanguage.Ar
                    ? (!string.IsNullOrWhiteSpace(b.NameAr) ? b.NameAr : b.NameFr)
                    : (!string.IsNullOrWhiteSpace(b.NameFr) ? b.NameFr : b.NameAr);
                return comparer.Compare(nameA, nameB);
            });
        }

        groups.Sort((a, b) =>
        {
            if (a.CategoryKey == "uncategorized" && b.CategoryKey != "uncategorized") return 1;
            if (b.CategoryKey == "uncategorized" && a.CategoryKey != "uncategorized") return -1;
            return comparer.Compare(a.CategoryName, b.CategoryName);
        });

        return groups;
    }

    public static List<ProductCategoryGroup> GroupNoBarcodeProductsByCategory(
        IEnumerable<Product> products,
        AppLanguage lang,
        string uncategorizedLabel)
    {
        var noBarcode = products.Where(p =>
            string.IsNullOrWhiteSpace(p.UnitBarcode) &&
            string.IsNullOrWhiteSpace(p.PackBarcode) &&
            (p.ExtraBarcodes == null || p.ExtraBarcodes.Count == 0));
        return GroupProductsByCategory(noBarcode, lang, uncategorizedLabel);
    }

    public static List<PosCartLine> ReconcileCartWithProducts(List<PosCartLine> cart, IEnumerable<Product> latestProducts)
    {
        if (cart.Count == 0) return cart;
        var map = latestProducts.ToDictionary(p => p.Id);
        var result = new List<PosCartLine>();
        foreach (var line in cart)
        {
            if (!map.TryGetValue(line.Product.Id, out var latest)) continue;
            result.Add(new PosCartLine
            {
                Key = line.Key,
                Product = CloneProduct(latest),
                IsPack = line.IsPack,
                Qty = line.Qty,
                UnitPriceCents = latest.UnitSellingPriceCents,
                BarcodeScanned = line.BarcodeScanned,
            });
        }
        return result;
    }

    public static Product CloneProduct(Product source) => new()
    {
        Id = source.Id,
        NameFr = source.NameFr,
        NameAr = source.NameAr,
        CategoryId = source.CategoryId,
        CategoryNameFr = source.CategoryNameFr,
        CategoryNameAr = source.CategoryNameAr,
        Description = source.Description,
        UnitBarcode = source.UnitBarcode,
        ExtraBarcodes = source.ExtraBarcodes != null ? new List<string>(source.ExtraBarcodes) : new List<string>(),
        PurchasePriceCents = source.PurchasePriceCents,
        UnitSellingPriceCents = source.UnitSellingPriceCents,
        HasPack = source.HasPack,
        PackBarcode = source.PackBarcode,
        PackSellingPriceCents = source.PackSellingPriceCents,
        UnitsPerPack = source.UnitsPerPack,
        MinStockQty = source.MinStockQty,
        StockQty = source.StockQty,
        DamagedQty = source.DamagedQty,
        AllowDecimal = source.AllowDecimal,
        ExpirationDate = source.ExpirationDate,
        IsActive = source.IsActive,
        IsFavorite = source.IsFavorite,
        CreatedAt = source.CreatedAt,
        UpdatedAt = source.UpdatedAt,
    };

    public static (int LinesCount, double UnitsCount, long TotalCents) SummarizeHeldInvoice(HeldInvoice invoice)
    {
        double units = 0;
        long totalCents = 0;
        foreach (var line in invoice.Items)
        {
            units += line.Qty;
            totalCents += CalculateTieredLinePricing(line.Product, line.Qty).LineTotalCents;
        }
        return (invoice.Items.Count, FormatHelper.RoundQty(units), totalCents);
    }

    public static (List<HeldInvoice> Queue, HeldInvoice Held) HoldCartToQueue(
        List<HeldInvoice> queue,
        List<PosCartLine> cart,
        string label = "")
    {
        int maxTicket = queue.Count == 0 ? 0 : queue.Max(h => h.TicketNumber);
        var held = new HeldInvoice
        {
            Id = $"held-{DateTimeOffset.UtcNow.ToUnixTimeMilliseconds()}-{Guid.NewGuid().ToString("N")[..6]}",
            TicketNumber = maxTicket + 1,
            Label = (label ?? string.Empty).Trim(),
            CreatedAt = DateTime.UtcNow.ToString("o"),
            Items = cart.Select(l => new PosCartLine
            {
                Key = l.Key,
                Product = CloneProduct(l.Product),
                IsPack = l.IsPack,
                Qty = l.Qty,
                UnitPriceCents = l.UnitPriceCents,
                BarcodeScanned = l.BarcodeScanned,
            }).ToList(),
        };
        var nextQueue = new List<HeldInvoice>(queue) { held };
        return (nextQueue, held);
    }

    public static (List<HeldInvoice> Queue, List<PosCartLine> Cart, HeldInvoice? Resumed, HeldInvoice? AutoHeld) ResumeHeldInvoice(
        List<HeldInvoice> queue,
        string heldId,
        List<PosCartLine> currentCart,
        IEnumerable<Product> latestProducts)
    {
        var target = queue.FirstOrDefault(h => h.Id == heldId);
        if (target == null)
        {
            return (queue, currentCart, null, null);
        }

        var nextQueue = queue.Where(h => h.Id != heldId).ToList();
        HeldInvoice? autoHeld = null;
        if (currentCart.Count > 0)
        {
            var parked = HoldCartToQueue(nextQueue, currentCart);
            nextQueue = parked.Queue;
            autoHeld = parked.Held;
        }

        var prodMap = latestProducts.ToDictionary(p => p.Id);
        var restoredCart = target.Items.Select(line =>
        {
            var latest = prodMap.TryGetValue(line.Product.Id, out var p) ? CloneProduct(p) : CloneProduct(line.Product);
            return new PosCartLine
            {
                Key = line.Key,
                Product = latest,
                IsPack = line.IsPack,
                Qty = line.Qty,
                UnitPriceCents = latest.UnitSellingPriceCents,
                BarcodeScanned = line.BarcodeScanned,
            };
        }).ToList();

        return (nextQueue, restoredCart, target, autoHeld);
    }

    private static string GetStorageDir()
    {
        string dir = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
            "OmniPOS");
        Directory.CreateDirectory(dir);
        return dir;
    }

    public static List<PosCartLine> LoadActiveCart(long? userId)
    {
        try
        {
            string file = Path.Combine(GetStorageDir(), $"pos-active-cart-{userId?.ToString() ?? "guest"}.json");
            if (!File.Exists(file)) return new();
            var list = JsonSerializer.Deserialize<List<PosCartLine>>(File.ReadAllText(file), JsonOptions);
            return list?.Where(l => l.Qty > 0 && l.Product != null && l.Product.Id > 0).ToList() ?? new();
        }
        catch
        {
            return new();
        }
    }

    public static void SaveActiveCart(long? userId, List<PosCartLine> cart)
    {
        try
        {
            string file = Path.Combine(GetStorageDir(), $"pos-active-cart-{userId?.ToString() ?? "guest"}.json");
            if (cart.Count == 0)
            {
                if (File.Exists(file)) File.Delete(file);
            }
            else
            {
                File.WriteAllText(file, JsonSerializer.Serialize(cart, JsonOptions));
            }
        }
        catch
        {
            // ignore persistence errors
        }
    }

    public static List<HeldInvoice> LoadHeldInvoices(long? userId)
    {
        try
        {
            string file = Path.Combine(GetStorageDir(), $"pos-held-invoices-{userId?.ToString() ?? "guest"}.json");
            if (!File.Exists(file)) return new();
            var list = JsonSerializer.Deserialize<List<HeldInvoice>>(File.ReadAllText(file), JsonOptions);
            return list?.Where(h => h.Items != null && h.Items.Count > 0).ToList() ?? new();
        }
        catch
        {
            return new();
        }
    }

    public static void SaveHeldInvoices(long? userId, List<HeldInvoice> queue)
    {
        try
        {
            string file = Path.Combine(GetStorageDir(), $"pos-held-invoices-{userId?.ToString() ?? "guest"}.json");
            if (queue.Count == 0)
            {
                if (File.Exists(file)) File.Delete(file);
            }
            else
            {
                File.WriteAllText(file, JsonSerializer.Serialize(queue, JsonOptions));
            }
        }
        catch
        {
            // ignore persistence errors
        }
    }
}
