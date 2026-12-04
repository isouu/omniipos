using System;
using System.Collections.Generic;
using ClosedXML.Excel;
using OmniPOS.Wpf.Localization;
using OmniPOS.Wpf.Models;

namespace OmniPOS.Wpf.Services;

public static class ExcelExportService
{
    public static void ExportTable(string filePath, string sheetName, IReadOnlyList<string> headers, IReadOnlyList<IReadOnlyList<object?>> rows)
    {
        using var wb = new XLWorkbook();
        AddSheet(wb, sheetName, headers, rows);
        wb.SaveAs(filePath);
    }

    public static void ExportReportsWorkbook(string filePath, ReportsBundle data, AppLanguage lang, TranslationBundle t)
    {
        using var wb = new XLWorkbook();
        bool isAr = lang == AppLanguage.Ar;

        // 1. Sales & Profit
        var salesRows = new List<IReadOnlyList<object?>>();
        foreach (var x in data.SalesByProduct)
        {
            string name = isAr && !string.IsNullOrWhiteSpace(x.NameAr) ? x.NameAr : x.NameFr;
            string cat = isAr && !string.IsNullOrWhiteSpace(x.CategoryAr) ? x.CategoryAr! : (x.CategoryFr ?? "");
            salesRows.Add(new object?[]
            {
                name, cat, x.UnitsSold, x.RevenueCents / 100.0, x.CogsCents / 100.0, x.ProfitCents / 100.0
            });
        }
        AddSheet(wb, "Sales_And_Profit",
            new[] { t.PosProductCol, t.ProdCategory, t.Qty, t.Total, t.RepCogs, t.RepMargin },
            salesRows);

        // 2. Inventory Valuation
        var invRows = new List<IReadOnlyList<object?>>();
        foreach (var x in data.InventoryValuation)
        {
            string name = isAr && !string.IsNullOrWhiteSpace(x.NameAr) ? x.NameAr : x.NameFr;
            invRows.Add(new object?[]
            {
                name, x.StockQty, x.DamagedQty, x.MinStockQty,
                x.PurchasePriceCents / 100.0, x.UnitSellingPriceCents / 100.0,
                x.CostValueCents / 100.0, x.RetailValueCents / 100.0,
                x.ExpirationDate ?? ""
            });
        }
        AddSheet(wb, "Inventory",
            new[] { t.PosProductCol, t.ProdCurrentStock, t.RetDamaged, t.ProdMinStock, t.ProdPurchasePrice, t.ProdSellingPrice, t.InvValuationCost, t.InvValuationRetail, t.ProdExpirationDate },
            invRows);

        // 3. Purchases
        var purRows = new List<IReadOnlyList<object?>>();
        foreach (var x in data.PurchasesReport)
        {
            purRows.Add(new object?[]
            {
                x.InvoiceNumber, x.InvoiceDate, x.SupplierRef ?? "", x.SupplierName ?? "",
                x.TotalCents / 100.0, x.PaidCents / 100.0, x.RemainingCents / 100.0, t.GetPurchaseStatusLabel(x.Status)
            });
        }
        AddSheet(wb, "Purchases",
            new[] { "#", t.Date, t.PurSupplierRef, t.PurSupplier, t.Total, t.PurPaidAmount, t.PurRemainingDebt, t.Status },
            purRows);

        // 4. Supplier Payments
        var spRows = new List<IReadOnlyList<object?>>();
        foreach (var x in data.SupplierPaymentsReport)
        {
            spRows.Add(new object?[]
            {
                x.PaymentDate, x.SupplierName ?? "", x.InvoiceNumber ?? "",
                x.AmountCents / 100.0, x.UserName ?? "", x.Notes ?? ""
            });
        }
        AddSheet(wb, "Supplier_Payments",
            new[] { t.Date, t.PurSupplier, "#", t.ExpAmount, t.InvOperator, t.Notes },
            spRows);

        // 5. Expenses
        var expRows = new List<IReadOnlyList<object?>>();
        foreach (var x in data.ExpensesReport)
        {
            expRows.Add(new object?[]
            {
                x.ExpenseDate, t.GetExpenseCategoryLabel(x.Category), x.Description,
                x.AmountCents / 100.0, x.UserName ?? ""
            });
        }
        AddSheet(wb, "Expenses",
            new[] { t.Date, t.ExpCategory, t.ExpDescription, t.ExpAmount, t.InvOperator },
            expRows);

        // 6. Cash Sessions
        var sessRows = new List<IReadOnlyList<object?>>();
        foreach (var x in data.CashSessions)
        {
            sessRows.Add(new object?[]
            {
                x.Id, x.UserNameSnapshot, x.OpenedAt, x.ClosedAt ?? "",
                x.Status == "open" ? t.RepStillOpen : t.RepClosedStatus,
                x.SalesCount, x.ReturnsCount, x.ExpensesCount,
                x.CashSalesCents / 100.0, x.CashReturnsCents / 100.0, x.CashExpensesCents / 100.0,
                x.ExpectedCashCents / 100.0, (x.ActualCashCents ?? 0) / 100.0, (x.DifferenceCents ?? 0) / 100.0,
                x.NetSalesCents / 100.0, x.CogsCents / 100.0, x.GrossProfitCents / 100.0
            });
        }
        AddSheet(wb, "Cash_Sessions",
            new[] { "#", t.ReceiptCashier, t.CashOpenedAt, t.CashClosedAt, t.RepSessionStatus, t.RepInvoicesCount, t.RepReturnsCount, t.RepExpensesCountLabel, t.CashSales, t.CashReturns, t.CashExpenses, t.CashExpectedCash, t.CashActualCash, t.CashDifference, t.DashNetSales, t.RepCogs, t.RepMargin },
            sessRows);

        wb.SaveAs(filePath);
    }

    private static void AddSheet(XLWorkbook wb, string sheetName, IReadOnlyList<string> headers, IReadOnlyList<IReadOnlyList<object?>> rows)
    {
        string safeName = string.IsNullOrWhiteSpace(sheetName) ? "Export" : sheetName[..Math.Min(31, sheetName.Length)];
        var ws = wb.Worksheets.Add(safeName);

        for (int c = 0; c < headers.Count; c++)
        {
            var cell = ws.Cell(1, c + 1);
            cell.Value = headers[c];
            cell.Style.Font.Bold = true;
            cell.Style.Fill.BackgroundColor = XLColor.FromHtml("#174A83");
            cell.Style.Font.FontColor = XLColor.White;
        }

        for (int r = 0; r < rows.Count; r++)
        {
            var row = rows[r];
            for (int c = 0; c < row.Count; c++)
            {
                object? val = row[c];
                var cell = ws.Cell(r + 2, c + 1);
                if (val == null) cell.Value = "";
                else if (val is int iv) cell.Value = iv;
                else if (val is long lv) cell.Value = lv;
                else if (val is double dv) cell.Value = dv;
                else if (val is decimal dec) cell.Value = dec;
                else cell.Value = val.ToString();
            }
        }

        ws.Columns().AdjustToContents();
    }
}
