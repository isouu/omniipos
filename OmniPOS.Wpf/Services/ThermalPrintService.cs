using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Documents;
using System.Windows.Media;
using OmniPOS.Wpf.Core;
using OmniPOS.Wpf.Localization;
using OmniPOS.Wpf.Models;

namespace OmniPOS.Wpf.Services;

public static class ThermalPrintService
{
    public static FlowDocument BuildReceiptDocument(
        ApplicationSettings settings,
        AppLanguage lang,
        SaleInvoice? sale,
        ReturnInvoice? returnInvoice,
        string paperWidth)
    {
        var t = TranslationService.GetBundle(lang);
        bool isReturn = returnInvoice != null;
        string currency = string.IsNullOrWhiteSpace(settings.Currency) ? "DZD" : settings.Currency;
        double widthDip = paperWidth == "58mm" ? 218 : 300;

        var doc = new FlowDocument
        {
            PageWidth = widthDip,
            PagePadding = new Thickness(8),
            FontFamily = new FontFamily("Consolas, Cairo, Segoe UI"),
            FontSize = 11,
            FlowDirection = lang == AppLanguage.Ar ? FlowDirection.RightToLeft : FlowDirection.LeftToRight,
            Background = Brushes.White,
            Foreground = Brushes.Black,
        };

        void AddCenter(string text, double size = 11, bool bold = false)
        {
            var p = new Paragraph(new Run(text))
            {
                TextAlignment = TextAlignment.Center,
                Margin = new Thickness(0, 1, 0, 1),
                FontSize = size,
                FontWeight = bold ? FontWeights.Bold : FontWeights.Normal,
            };
            doc.Blocks.Add(p);
        }

        void AddDivider()
        {
            doc.Blocks.Add(new Paragraph(new Run(paperWidth == "58mm" ? "------------------------" : "----------------------------------"))
            {
                TextAlignment = TextAlignment.Center,
                Margin = new Thickness(0, 3, 0, 3),
                Foreground = Brushes.Gray,
            });
        }

        void AddRow(string left, string right, bool bold = false, double fontSize = 11)
        {
            var table = new Table { CellSpacing = 0, Margin = new Thickness(0, 1, 0, 1) };
            table.Columns.Add(new TableColumn { Width = new GridLength(1, GridUnitType.Star) });
            table.Columns.Add(new TableColumn { Width = GridLength.Auto });
            var rg = new TableRowGroup();
            var tr = new TableRow();
            var c1 = new TableCell(new Paragraph(new Run(left))
            {
                Margin = new Thickness(0),
                FontSize = fontSize,
                FontWeight = bold ? FontWeights.Bold : FontWeights.Normal,
            });
            var c2 = new TableCell(new Paragraph(new Run(right))
            {
                Margin = new Thickness(0),
                TextAlignment = TextAlignment.Right,
                FontSize = fontSize,
                FontWeight = bold ? FontWeights.Bold : FontWeights.Normal,
            });
            tr.Cells.Add(c1);
            tr.Cells.Add(c2);
            rg.Rows.Add(tr);
            table.RowGroups.Add(rg);
            doc.Blocks.Add(table);
        }

        AddCenter(string.IsNullOrWhiteSpace(settings.StoreName) ? "OmniPOS Market" : settings.StoreName, 14, true);
        if (!string.IsNullOrWhiteSpace(settings.StoreAddress)) AddCenter(settings.StoreAddress, 10);
        if (!string.IsNullOrWhiteSpace(settings.StorePhone)) AddCenter(settings.StorePhone, 10);
        AddCenter(isReturn ? t.ReceiptReturnTitle : t.ReceiptTitle, 12, true);
        AddDivider();

        AddRow((isReturn ? t.ReceiptReturnNo : t.ReceiptInvoiceNo) + ":", sale?.InvoiceNumber ?? returnInvoice?.ReturnNumber ?? "");
        AddRow(t.Date + ":", FormatHelper.FormatDateTime(sale?.CreatedAt ?? returnInvoice?.CreatedAt, lang));
        AddRow(t.ReceiptCashier + ":", sale?.CashierNameSnapshot ?? returnInvoice?.UserNameSnapshot ?? "");
        AddDivider();

        AddRow(t.NavProducts, t.Total, true, 10);

        if (sale != null)
        {
            foreach (var item in sale.Items)
            {
                string title = item.ProductNameSnapshot + (item.IsPack ? $" ({t.PosPackBadge} x{item.UnitsPerPackSnapshot})" : "");
                doc.Blocks.Add(new Paragraph(new Run(title)) { Margin = new Thickness(0, 2, 0, 0), FontWeight = FontWeights.SemiBold, FontSize = 10.5 });

                bool isTieredPack = !item.IsPack &&
                    item.UnitsPerPackSnapshot >= 2 &&
                    item.Qty >= item.UnitsPerPackSnapshot &&
                    item.LineTotalCents != (long)Math.Round(item.Qty * item.UnitPriceCents);

                string qtyExpr;
                if (isTieredPack)
                {
                    int packs = (int)Math.Floor((item.Qty + 1e-9) / item.UnitsPerPackSnapshot);
                    double rem = Math.Max(0, FormatHelper.RoundQty(item.Qty - packs * item.UnitsPerPackSnapshot));
                    long packPrice = packs > 0
                        ? (long)Math.Round((item.LineTotalCents - Math.Round(rem * item.UnitPriceCents)) / packs)
                        : 0;
                    qtyExpr = $"{FormatHelper.FormatQty(item.Qty)} ({packs} {t.PosPackBadge} × {FormatHelper.FormatDzd(packPrice, lang, currency)}" +
                              (rem > 0 ? $" + {FormatHelper.FormatQty(rem)} × {FormatHelper.FormatDzd(item.UnitPriceCents, lang, currency)}" : "") + ")";
                }
                else
                {
                    qtyExpr = $"{FormatHelper.FormatQty(item.Qty)} × {FormatHelper.FormatDzd(item.UnitPriceCents, lang, currency)}";
                }

                AddRow(qtyExpr, FormatHelper.FormatDzd(item.LineTotalCents, lang, currency), false, 10);
            }
        }
        else if (returnInvoice != null)
        {
            foreach (var item in returnInvoice.Items)
            {
                string cond = item.Condition == "sellable" ? t.RetSellable : t.RetDamaged;
                doc.Blocks.Add(new Paragraph(new Run($"{item.ProductNameSnapshot} ({cond})")) { Margin = new Thickness(0, 2, 0, 0), FontWeight = FontWeights.SemiBold, FontSize = 10.5 });
                AddRow($"{FormatHelper.FormatQty(item.Qty)} × {FormatHelper.FormatDzd(item.UnitPriceCents, lang, currency)}",
                       "-" + FormatHelper.FormatDzd(item.LineTotalCents, lang, currency), false, 10);
            }
        }

        AddDivider();
        long total = sale?.TotalCents ?? returnInvoice?.TotalCents ?? 0;
        AddRow(t.Total + ":", FormatHelper.FormatDzd(total, lang, currency), true, 13);
        if (sale != null)
        {
            AddRow(t.ReceiptReceived + ":", FormatHelper.FormatDzd(sale.AmountReceivedCents, lang, currency), false, 10.5);
            AddRow(t.ReceiptChange + ":", FormatHelper.FormatDzd(sale.ChangeCents, lang, currency), false, 10.5);
            AddRow(t.ReceiptPaymentMethod + ":", t.ReceiptCashOnly, false, 10.5);
        }

        AddDivider();
        string footer = lang == AppLanguage.Ar
            ? (string.IsNullOrWhiteSpace(settings.ReceiptFooterAr) ? t.AppName : settings.ReceiptFooterAr)
            : (string.IsNullOrWhiteSpace(settings.ReceiptFooterFr) ? t.AppName : settings.ReceiptFooterFr);
        AddCenter(footer, 10);

        return doc;
    }

    public static void PrintReceipt(ApplicationSettings settings, AppLanguage lang, SaleInvoice? sale, ReturnInvoice? returnInvoice, string paperWidth, bool showDialog = true)
    {
        var doc = BuildReceiptDocument(settings, lang, sale, returnInvoice, paperWidth);
        var pd = new PrintDialog();
        if (!showDialog || pd.ShowDialog() == true)
        {
            IDocumentPaginatorSource paginator = doc;
            pd.PrintDocument(paginator.DocumentPaginator, sale?.InvoiceNumber ?? returnInvoice?.ReturnNumber ?? "OmniPOS Receipt");
        }
    }
}
