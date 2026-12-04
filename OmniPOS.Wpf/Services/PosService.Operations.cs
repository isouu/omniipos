using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Microsoft.Data.Sqlite;
using OmniPOS.Wpf.Core;
using OmniPOS.Wpf.Data;
using OmniPOS.Wpf.Models;

namespace OmniPOS.Wpf.Services;

public sealed partial class PosService
{
    // =========================================================================
    // CASH REGISTER SESSIONS
    // =========================================================================

    public static long ComputeExpectedCash(CashSession s) =>
        s.OpeningCashCents +
        s.OpeningFloatCents +
        s.CashSalesCents -
        s.CashReturnsCents -
        s.CashExpensesCents -
        s.SupplierPaymentsCents;

    private static CashSession ReadCashSession(SqliteDataReader r) => new()
    {
        Id = r.GetInt64(0),
        UserId = r.GetInt64(1),
        UserNameSnapshot = r.GetString(2),
        OpenedAt = r.GetString(3),
        ClosedAt = r.IsDBNull(4) ? null : r.GetString(4),
        OpeningCashCents = r.GetInt64(5),
        OpeningFloatCents = r.GetInt64(6),
        CashSalesCents = r.GetInt64(7),
        CashReturnsCents = r.GetInt64(8),
        CashExpensesCents = r.GetInt64(9),
        SupplierPaymentsCents = r.GetInt64(10),
        ExpectedCashCents = r.GetInt64(11),
        ActualCashCents = r.IsDBNull(12) ? null : r.GetInt64(12),
        DifferenceCents = r.IsDBNull(13) ? null : r.GetInt64(13),
        Status = r.GetString(14),
        Notes = r.IsDBNull(15) ? null : r.GetString(15),
    };

    private const string CashSessionSelectCols = @"
id, user_id, user_name_snapshot, opened_at, closed_at,
opening_cash_cents, opening_float_cents, cash_sales_cents, cash_returns_cents,
cash_expenses_cents, supplier_payments_cents, expected_cash_cents,
actual_cash_cents, difference_cents, status, notes ";

    public CashSession? GetActiveCashSession()
    {
        lock (_sync)
        {
            return GetActiveCashSessionCore(_db);
        }
    }

    private static CashSession? GetActiveCashSessionCore(SqliteConnection conn, SqliteTransaction? tx = null)
    {
        using var cmd = conn.CreateCommand();
        cmd.Transaction = tx;
        cmd.CommandText = $"SELECT {CashSessionSelectCols} FROM cash_sessions WHERE status = 'open' ORDER BY id DESC LIMIT 1;";
        using var r = cmd.ExecuteReader();
        if (!r.Read()) return null;
        var s = ReadCashSession(r);
        s.ExpectedCashCents = ComputeExpectedCash(s);
        return s;
    }

    public List<CashSession> ListCashSessions(int limit = 100)
    {
        lock (_sync)
        {
            var list = new List<CashSession>();
            using var cmd = _db.CreateCommand();
            cmd.CommandText = $"SELECT {CashSessionSelectCols} FROM cash_sessions ORDER BY id DESC LIMIT @lim;";
            cmd.Parameters.AddWithValue("@lim", limit);
            using var r = cmd.ExecuteReader();
            while (r.Read()) list.Add(ReadCashSession(r));
            return list;
        }
    }

    public CashSession OpenCashSession(User actor, long openingCashCents, long openingFloatCents = 0, string? notes = null)
    {
        if (openingCashCents < 0 || openingFloatCents < 0)
            throw new AppException(400, "Opening balances cannot be negative");

        lock (_sync)
        {
            return DatabaseInitializer.RunTransaction(_db, tx =>
            {
                if (GetActiveCashSessionCore(_db, tx) != null)
                    throw new AppException(409, "A cash register session is already open", "SESSION_ALREADY_OPEN");

                long expected = openingCashCents + openingFloatCents;
                using (var ins = _db.CreateCommand())
                {
                    ins.Transaction = tx;
                    ins.CommandText = @"
INSERT INTO cash_sessions (
  user_id, user_name_snapshot, opening_cash_cents, opening_float_cents, expected_cash_cents, status, notes
) VALUES (@uid, @uname, @oc, @of, @exp, 'open', @notes);";
                    ins.Parameters.AddWithValue("@uid", actor.Id);
                    ins.Parameters.AddWithValue("@uname", actor.FullName);
                    ins.Parameters.AddWithValue("@oc", openingCashCents);
                    ins.Parameters.AddWithValue("@of", openingFloatCents);
                    ins.Parameters.AddWithValue("@exp", expected);
                    ins.Parameters.AddWithValue("@notes", DbVal(notes));
                    ins.ExecuteNonQuery();
                }

                long sessionId = GetLastInsertId(_db, tx);
                using (var cm = _db.CreateCommand())
                {
                    cm.Transaction = tx;
                    cm.CommandText = @"
INSERT INTO cash_movements (cash_session_id, movement_type, amount_cents, reference_type, reference_id, user_id, notes)
VALUES (@sid, 'opening', @amt, 'cash_session', @sid, @uid, @notes);";
                    cm.Parameters.AddWithValue("@sid", sessionId);
                    cm.Parameters.AddWithValue("@amt", expected);
                    cm.Parameters.AddWithValue("@uid", actor.Id);
                    cm.Parameters.AddWithValue("@notes", string.IsNullOrWhiteSpace(notes) ? "Opening session" : notes.Trim());
                    cm.ExecuteNonQuery();
                }

                LogAudit(_db, tx, actor.Id, actor.Username, "OPEN_CASH_SESSION", "cash_session", sessionId.ToString(), new { openingCashCents, openingFloatCents });
                return GetActiveCashSessionCore(_db, tx)!;
            });
        }
    }

    public CashSession CloseCashSession(User actor, long sessionId, long actualCashCents, string? notes = null)
    {
        if (actualCashCents < 0) throw new AppException(400, "Actual counted cash must be zero or positive");

        lock (_sync)
        {
            return DatabaseInitializer.RunTransaction(_db, tx =>
            {
                CashSession? session = null;
                using (var cmd = _db.CreateCommand())
                {
                    cmd.Transaction = tx;
                    cmd.CommandText = $"SELECT {CashSessionSelectCols} FROM cash_sessions WHERE id = @id;";
                    cmd.Parameters.AddWithValue("@id", sessionId);
                    using var r = cmd.ExecuteReader();
                    if (r.Read()) session = ReadCashSession(r);
                }

                if (session == null) throw new AppException(404, "Cash session not found");
                if (session.Status != "open") throw new AppException(400, "Cash session is already closed");

                long expected = ComputeExpectedCash(session);
                long difference = actualCashCents - expected;

                using (var up = _db.CreateCommand())
                {
                    up.Transaction = tx;
                    up.CommandText = @"
UPDATE cash_sessions SET
  expected_cash_cents = @exp, actual_cash_cents = @act, difference_cents = @diff,
  status = 'closed', closed_at = datetime('now'), notes = COALESCE(@notes, notes)
WHERE id = @id;";
                    up.Parameters.AddWithValue("@exp", expected);
                    up.Parameters.AddWithValue("@act", actualCashCents);
                    up.Parameters.AddWithValue("@diff", difference);
                    up.Parameters.AddWithValue("@notes", DbVal(notes));
                    up.Parameters.AddWithValue("@id", sessionId);
                    up.ExecuteNonQuery();
                }

                using (var cm = _db.CreateCommand())
                {
                    cm.Transaction = tx;
                    cm.CommandText = @"
INSERT INTO cash_movements (cash_session_id, movement_type, amount_cents, reference_type, reference_id, user_id, notes)
VALUES (@sid, 'closing', @amt, 'cash_session', @sid, @uid, @notes);";
                    cm.Parameters.AddWithValue("@sid", sessionId);
                    cm.Parameters.AddWithValue("@amt", actualCashCents);
                    cm.Parameters.AddWithValue("@uid", actor.Id);
                    cm.Parameters.AddWithValue("@notes", $"Expected {expected}, Actual {actualCashCents}, Diff {difference}");
                    cm.ExecuteNonQuery();
                }

                LogAudit(_db, tx, actor.Id, actor.Username, "CLOSE_CASH_SESSION", "cash_session", sessionId.ToString(), new { expected, actualCashCents, difference });

                using var sel = _db.CreateCommand();
                sel.Transaction = tx;
                sel.CommandText = $"SELECT {CashSessionSelectCols} FROM cash_sessions WHERE id = @id;";
                sel.Parameters.AddWithValue("@id", sessionId);
                using var r2 = sel.ExecuteReader();
                r2.Read();
                return ReadCashSession(r2);
            });
        }
    }

    // =========================================================================
    // POS SALES
    // =========================================================================

    public sealed class SaleLineInput
    {
        public long ProductId { get; set; }
        public double Qty { get; set; }
        public bool IsPack { get; set; }
        public string? BarcodeScanned { get; set; }
    }

    public SaleInvoice CreateSale(User actor, List<SaleLineInput> items, long amountReceivedCents, AppLanguage lang = AppLanguage.Fr)
    {
        if (items == null || items.Count == 0) throw new AppException(400, "Cart is empty");

        lock (_sync)
        {
            return DatabaseInitializer.RunTransaction(_db, tx =>
            {
                var activeSession = GetActiveCashSessionCore(_db, tx)
                    ?? throw new AppException(400, "Open a cash register session before completing sales", "NO_OPEN_CASH_SESSION");

                var settings = GetSettingsCore(_db, tx);
                bool allowNegative = settings.AllowNegativeStock == "true";
                string prefix = string.IsNullOrWhiteSpace(settings.InvoicePrefix) ? "FAC" : settings.InvoicePrefix;

                var requiredByProduct = new Dictionary<long, double>();
                var prepared = new List<(Product Product, double Qty, bool IsPack, int UnitsPerPack, double BaseUnits, long UnitPrice, long LineTotal, string? Barcode)>();
                long totalCents = 0;

                foreach (var item in items)
                {
                    double qty = FormatHelper.RoundQty(item.Qty);
                    if (double.IsNaN(qty) || qty <= 0) throw new AppException(400, "Quantity must be positive");

                    var product = GetProductByIdCore(_db, tx, item.ProductId);
                    if (product == null || !product.IsActive)
                        throw new AppException(404, $"Product #{item.ProductId} not found or inactive");

                    if (item.IsPack && !product.HasPack)
                        throw new AppException(400, $"Product \"{product.NameFr}\" is not configured for pack sales");

                    bool isWhole = Math.Abs(qty - Math.Truncate(qty)) < 1e-9;
                    if (!item.IsPack && !product.AllowDecimal && !isWhole)
                        throw new AppException(400, $"Product \"{product.NameFr}\" does not allow decimal quantities");
                    if (item.IsPack && !isWhole)
                        throw new AppException(400, "Pack quantity must be a whole number");

                    int uppSnapshot = product.HasPack ? Math.Max(1, product.UnitsPerPack) : 1;
                    double baseUnits = item.IsPack ? FormatHelper.RoundQty(qty * Math.Max(1, product.UnitsPerPack)) : qty;

                    long unitPrice;
                    long lineTotal;
                    if (item.IsPack)
                    {
                        int packUnits = Math.Max(1, product.UnitsPerPack);
                        unitPrice = product.PackSellingPriceCents ?? (product.UnitSellingPriceCents * packUnits);
                        lineTotal = (long)Math.Round(qty * unitPrice, MidpointRounding.AwayFromZero);
                    }
                    else
                    {
                        var pricing = PosCartLogic.CalculateTieredLinePricing(product, qty);
                        unitPrice = pricing.UnitPriceCents;
                        lineTotal = pricing.LineTotalCents;
                    }

                    requiredByProduct[product.Id] = FormatHelper.RoundQty(requiredByProduct.GetValueOrDefault(product.Id) + baseUnits);
                    totalCents += lineTotal;
                    prepared.Add((product, qty, item.IsPack, uppSnapshot, baseUnits, unitPrice, lineTotal, item.BarcodeScanned));
                }

                if (!allowNegative)
                {
                    foreach (var kv in requiredByProduct)
                    {
                        var prod = GetProductByIdCore(_db, tx, kv.Key)!;
                        if (FormatHelper.RoundQty(prod.StockQty) < kv.Value)
                            throw new AppException(400, $"Insufficient stock for {prod.NameFr}: available {prod.StockQty}, requested {kv.Value}", "INSUFFICIENT_STOCK");
                    }
                }

                if (amountReceivedCents < totalCents)
                    throw new AppException(400, "Amount received is less than total", "INSUFFICIENT_PAYMENT");
                long changeCents = amountReceivedCents - totalCents;

                string invoiceNumber = NextSequenceNumber(_db, tx, "sales", "invoice_number", prefix);
                using (var sIns = _db.CreateCommand())
                {
                    sIns.Transaction = tx;
                    sIns.CommandText = @"
INSERT INTO sales (invoice_number, user_id, cashier_name_snapshot, cash_session_id, total_cents, amount_received_cents, change_cents, payment_method)
VALUES (@num, @uid, @cname, @sid, @tot, @rec, @chg, 'cash');";
                    sIns.Parameters.AddWithValue("@num", invoiceNumber);
                    sIns.Parameters.AddWithValue("@uid", actor.Id);
                    sIns.Parameters.AddWithValue("@cname", actor.FullName);
                    sIns.Parameters.AddWithValue("@sid", activeSession.Id);
                    sIns.Parameters.AddWithValue("@tot", totalCents);
                    sIns.Parameters.AddWithValue("@rec", amountReceivedCents);
                    sIns.Parameters.AddWithValue("@chg", changeCents);
                    sIns.ExecuteNonQuery();
                }

                long saleId = GetLastInsertId(_db, tx);

                foreach (var line in prepared)
                {
                    var latest = GetProductByIdCore(_db, tx, line.Product.Id)!;
                    double prevStock = FormatHelper.RoundQty(latest.StockQty);
                    double newStock = FormatHelper.RoundQty(prevStock - line.BaseUnits);
                    string snapshotName = lang == AppLanguage.Ar ? line.Product.NameAr : line.Product.NameFr;

                    using (var li = _db.CreateCommand())
                    {
                        li.Transaction = tx;
                        li.CommandText = @"
INSERT INTO sale_items (
  sale_id, product_id, product_name_snapshot, barcode_scanned, is_pack,
  units_per_pack_snapshot, qty, base_units_deducted, unit_price_cents,
  unit_cost_cents_snapshot, line_total_cents
) VALUES (@sid, @pid, @pname, @bc, @ip, @upp, @qty, @bud, @up, @uc, @lt);";
                        li.Parameters.AddWithValue("@sid", saleId);
                        li.Parameters.AddWithValue("@pid", line.Product.Id);
                        li.Parameters.AddWithValue("@pname", snapshotName);
                        li.Parameters.AddWithValue("@bc", DbVal(line.Barcode));
                        li.Parameters.AddWithValue("@ip", line.IsPack ? 1 : 0);
                        li.Parameters.AddWithValue("@upp", line.UnitsPerPack);
                        li.Parameters.AddWithValue("@qty", line.Qty);
                        li.Parameters.AddWithValue("@bud", line.BaseUnits);
                        li.Parameters.AddWithValue("@up", line.UnitPrice);
                        li.Parameters.AddWithValue("@uc", line.Product.PurchasePriceCents);
                        li.Parameters.AddWithValue("@lt", line.LineTotal);
                        li.ExecuteNonQuery();
                    }

                    using (var up = _db.CreateCommand())
                    {
                        up.Transaction = tx;
                        up.CommandText = "UPDATE products SET stock_qty = @ns, updated_at = datetime('now') WHERE id = @pid;";
                        up.Parameters.AddWithValue("@ns", newStock);
                        up.Parameters.AddWithValue("@pid", line.Product.Id);
                        up.ExecuteNonQuery();
                    }

                    using (var mv = _db.CreateCommand())
                    {
                        mv.Transaction = tx;
                        mv.CommandText = @"
INSERT INTO stock_movements (
  product_id, movement_type, quantity_delta, previous_stock, new_stock,
  reference_type, reference_id, user_id, user_name_snapshot, notes
) VALUES (@pid, 'sale', @d, @ps, @ns, 'sale', @rid, @uid, @uname, @notes);";
                        mv.Parameters.AddWithValue("@pid", line.Product.Id);
                        mv.Parameters.AddWithValue("@d", -line.BaseUnits);
                        mv.Parameters.AddWithValue("@ps", prevStock);
                        mv.Parameters.AddWithValue("@ns", newStock);
                        mv.Parameters.AddWithValue("@rid", saleId);
                        mv.Parameters.AddWithValue("@uid", actor.Id);
                        mv.Parameters.AddWithValue("@uname", actor.FullName);
                        mv.Parameters.AddWithValue("@notes", $"{invoiceNumber} ({(line.IsPack ? $"{line.Qty} pack x {line.UnitsPerPack}" : $"{line.Qty} unit")})");
                        mv.ExecuteNonQuery();
                    }
                }

                long nextSales = activeSession.CashSalesCents + totalCents;
                activeSession.CashSalesCents = nextSales;
                long nextExpected = ComputeExpectedCash(activeSession);

                using (var csUp = _db.CreateCommand())
                {
                    csUp.Transaction = tx;
                    csUp.CommandText = "UPDATE cash_sessions SET cash_sales_cents = @cs, expected_cash_cents = @ex WHERE id = @sid;";
                    csUp.Parameters.AddWithValue("@cs", nextSales);
                    csUp.Parameters.AddWithValue("@ex", nextExpected);
                    csUp.Parameters.AddWithValue("@sid", activeSession.Id);
                    csUp.ExecuteNonQuery();
                }

                using (var cm = _db.CreateCommand())
                {
                    cm.Transaction = tx;
                    cm.CommandText = @"
INSERT INTO cash_movements (cash_session_id, movement_type, amount_cents, reference_type, reference_id, user_id, notes)
VALUES (@sid, 'sale', @amt, 'sale', @rid, @uid, @notes);";
                    cm.Parameters.AddWithValue("@sid", activeSession.Id);
                    cm.Parameters.AddWithValue("@amt", totalCents);
                    cm.Parameters.AddWithValue("@rid", saleId);
                    cm.Parameters.AddWithValue("@uid", actor.Id);
                    cm.Parameters.AddWithValue("@notes", invoiceNumber);
                    cm.ExecuteNonQuery();
                }

                LogAudit(_db, tx, actor.Id, actor.Username, "CREATE_SALE", "sale", saleId.ToString(), new { invoiceNumber, totalCents });
                return GetSaleByIdCore(_db, tx, saleId)!;
            });
        }
    }

    public List<SaleInvoice> ListSales(int limit = 150)
    {
        lock (_sync)
        {
            var list = new List<SaleInvoice>();
            using var cmd = _db.CreateCommand();
            cmd.CommandText = "SELECT id, invoice_number, user_id, cashier_name_snapshot, cash_session_id, total_cents, amount_received_cents, change_cents, payment_method, created_at FROM sales ORDER BY id DESC LIMIT @lim;";
            cmd.Parameters.AddWithValue("@lim", limit);
            using var r = cmd.ExecuteReader();
            while (r.Read())
            {
                list.Add(new SaleInvoice
                {
                    Id = r.GetInt64(0),
                    InvoiceNumber = r.GetString(1),
                    UserId = r.GetInt64(2),
                    CashierNameSnapshot = r.GetString(3),
                    CashSessionId = r.IsDBNull(4) ? null : r.GetInt64(4),
                    TotalCents = r.GetInt64(5),
                    AmountReceivedCents = r.GetInt64(6),
                    ChangeCents = r.GetInt64(7),
                    PaymentMethod = r.GetString(8),
                    CreatedAt = r.GetString(9),
                });
            }
            return list;
        }
    }

    public SaleInvoice GetSaleById(long saleId)
    {
        lock (_sync)
        {
            return GetSaleByIdCore(_db, null, saleId) ?? throw new AppException(404, "Sale invoice not found");
        }
    }

    private static SaleInvoice? GetSaleByIdCore(SqliteConnection conn, SqliteTransaction? tx, long saleId)
    {
        SaleInvoice? sale = null;
        using (var cmd = conn.CreateCommand())
        {
            cmd.Transaction = tx;
            cmd.CommandText = "SELECT id, invoice_number, user_id, cashier_name_snapshot, cash_session_id, total_cents, amount_received_cents, change_cents, payment_method, created_at FROM sales WHERE id = @id;";
            cmd.Parameters.AddWithValue("@id", saleId);
            using var r = cmd.ExecuteReader();
            if (r.Read())
            {
                sale = new SaleInvoice
                {
                    Id = r.GetInt64(0),
                    InvoiceNumber = r.GetString(1),
                    UserId = r.GetInt64(2),
                    CashierNameSnapshot = r.GetString(3),
                    CashSessionId = r.IsDBNull(4) ? null : r.GetInt64(4),
                    TotalCents = r.GetInt64(5),
                    AmountReceivedCents = r.GetInt64(6),
                    ChangeCents = r.GetInt64(7),
                    PaymentMethod = r.GetString(8),
                    CreatedAt = r.GetString(9),
                };
            }
        }
        if (sale == null) return null;

        using var iCmd = conn.CreateCommand();
        iCmd.Transaction = tx;
        iCmd.CommandText = "SELECT id, sale_id, product_id, product_name_snapshot, barcode_scanned, is_pack, units_per_pack_snapshot, qty, base_units_deducted, unit_price_cents, unit_cost_cents_snapshot, line_total_cents FROM sale_items WHERE sale_id = @sid;";
        iCmd.Parameters.AddWithValue("@sid", saleId);
        using var ir = iCmd.ExecuteReader();
        while (ir.Read())
        {
            sale.Items.Add(new SaleItem
            {
                Id = ir.GetInt64(0),
                SaleId = ir.GetInt64(1),
                ProductId = ir.IsDBNull(2) ? null : ir.GetInt64(2),
                ProductNameSnapshot = ir.GetString(3),
                BarcodeScanned = ir.IsDBNull(4) ? null : ir.GetString(4),
                IsPack = ir.GetInt32(5) == 1,
                UnitsPerPackSnapshot = ir.GetInt32(6),
                Qty = ir.GetDouble(7),
                BaseUnitsDeducted = ir.GetDouble(8),
                UnitPriceCents = ir.GetInt64(9),
                UnitCostCentsSnapshot = ir.GetInt64(10),
                LineTotalCents = ir.GetInt64(11),
            });
        }
        return sale;
    }

    // =========================================================================
    // RETURNS
    // =========================================================================

    public ReturnInvoice CreateReturn(User actor, List<(long ProductId, double Qty, string Condition)> items, string? notes = null, AppLanguage lang = AppLanguage.Fr)
    {
        if (items == null || items.Count == 0) throw new AppException(400, "Return items list cannot be empty");

        lock (_sync)
        {
            return DatabaseInitializer.RunTransaction(_db, tx =>
            {
                var activeSession = GetActiveCashSessionCore(_db, tx)
                    ?? throw new AppException(400, "Open a cash register session before processing returns", "NO_OPEN_CASH_SESSION");

                var settings = GetSettingsCore(_db, tx);
                string prefix = string.IsNullOrWhiteSpace(settings.ReturnPrefix) ? "RET" : settings.ReturnPrefix;
                string returnNumber = NextSequenceNumber(_db, tx, "return_invoices", "return_number", prefix);

                long totalCents = 0;
                var prepared = new List<(Product Product, double Qty, string Condition, long UnitPriceCents, long LineTotalCents)>();

                foreach (var item in items)
                {
                    double qty = FormatHelper.RoundQty(item.Qty);
                    if (double.IsNaN(qty) || qty <= 0) throw new AppException(400, "Return quantity must be positive");
                    if (item.Condition != "sellable" && item.Condition != "damaged")
                        throw new AppException(400, "Invalid return condition");

                    var product = GetProductByIdCore(_db, tx, item.ProductId)
                        ?? throw new AppException(404, $"Product #{item.ProductId} not found");

                    if (!product.AllowDecimal && Math.Abs(qty - Math.Truncate(qty)) > 1e-9)
                        throw new AppException(400, $"Product \"{product.NameFr}\" does not allow decimal quantities");

                    long lineTotal = (long)Math.Round(qty * product.UnitSellingPriceCents, MidpointRounding.AwayFromZero);
                    totalCents += lineTotal;
                    prepared.Add((product, qty, item.Condition, product.UnitSellingPriceCents, lineTotal));
                }

                using (var rIns = _db.CreateCommand())
                {
                    rIns.Transaction = tx;
                    rIns.CommandText = @"
INSERT INTO return_invoices (return_number, user_id, user_name_snapshot, cash_session_id, total_cents, notes)
VALUES (@num, @uid, @uname, @sid, @tot, @notes);";
                    rIns.Parameters.AddWithValue("@num", returnNumber);
                    rIns.Parameters.AddWithValue("@uid", actor.Id);
                    rIns.Parameters.AddWithValue("@uname", actor.FullName);
                    rIns.Parameters.AddWithValue("@sid", activeSession.Id);
                    rIns.Parameters.AddWithValue("@tot", totalCents);
                    rIns.Parameters.AddWithValue("@notes", DbVal(notes));
                    rIns.ExecuteNonQuery();
                }

                long returnId = GetLastInsertId(_db, tx);

                foreach (var line in prepared)
                {
                    var latest = GetProductByIdCore(_db, tx, line.Product.Id)!;
                    double prevStock = FormatHelper.RoundQty(latest.StockQty);
                    string snapName = lang == AppLanguage.Ar ? line.Product.NameAr : line.Product.NameFr;

                    using (var li = _db.CreateCommand())
                    {
                        li.Transaction = tx;
                        li.CommandText = @"
INSERT INTO return_items (return_invoice_id, product_id, product_name_snapshot, qty, unit_price_cents, line_total_cents, condition)
VALUES (@rid, @pid, @pname, @qty, @up, @lt, @cond);";
                        li.Parameters.AddWithValue("@rid", returnId);
                        li.Parameters.AddWithValue("@pid", line.Product.Id);
                        li.Parameters.AddWithValue("@pname", snapName);
                        li.Parameters.AddWithValue("@qty", line.Qty);
                        li.Parameters.AddWithValue("@up", line.UnitPriceCents);
                        li.Parameters.AddWithValue("@lt", line.LineTotalCents);
                        li.Parameters.AddWithValue("@cond", line.Condition);
                        li.ExecuteNonQuery();
                    }

                    if (line.Condition == "sellable")
                    {
                        double newStock = FormatHelper.RoundQty(prevStock + line.Qty);
                        using (var up = _db.CreateCommand())
                        {
                            up.Transaction = tx;
                            up.CommandText = "UPDATE products SET stock_qty = @ns, updated_at = datetime('now') WHERE id = @pid;";
                            up.Parameters.AddWithValue("@ns", newStock);
                            up.Parameters.AddWithValue("@pid", line.Product.Id);
                            up.ExecuteNonQuery();
                        }
                        using (var mv = _db.CreateCommand())
                        {
                            mv.Transaction = tx;
                            mv.CommandText = @"
INSERT INTO stock_movements (product_id, movement_type, quantity_delta, previous_stock, new_stock, reference_type, reference_id, user_id, user_name_snapshot, notes)
VALUES (@pid, 'return_sellable', @q, @ps, @ns, 'return', @rid, @uid, @uname, @notes);";
                            mv.Parameters.AddWithValue("@pid", line.Product.Id);
                            mv.Parameters.AddWithValue("@q", line.Qty);
                            mv.Parameters.AddWithValue("@ps", prevStock);
                            mv.Parameters.AddWithValue("@ns", newStock);
                            mv.Parameters.AddWithValue("@rid", returnId);
                            mv.Parameters.AddWithValue("@uid", actor.Id);
                            mv.Parameters.AddWithValue("@uname", actor.FullName);
                            mv.Parameters.AddWithValue("@notes", $"{returnNumber} (sellable)");
                            mv.ExecuteNonQuery();
                        }
                    }
                    else
                    {
                        double newDamaged = FormatHelper.RoundQty(latest.DamagedQty + line.Qty);
                        using (var up = _db.CreateCommand())
                        {
                            up.Transaction = tx;
                            up.CommandText = "UPDATE products SET damaged_qty = @nd, updated_at = datetime('now') WHERE id = @pid;";
                            up.Parameters.AddWithValue("@nd", newDamaged);
                            up.Parameters.AddWithValue("@pid", line.Product.Id);
                            up.ExecuteNonQuery();
                        }
                        using (var mv = _db.CreateCommand())
                        {
                            mv.Transaction = tx;
                            mv.CommandText = @"
INSERT INTO stock_movements (product_id, movement_type, quantity_delta, previous_stock, new_stock, reference_type, reference_id, user_id, user_name_snapshot, notes)
VALUES (@pid, 'return_damaged', 0, @ps, @ps, 'return', @rid, @uid, @uname, @notes);";
                            mv.Parameters.AddWithValue("@pid", line.Product.Id);
                            mv.Parameters.AddWithValue("@ps", prevStock);
                            mv.Parameters.AddWithValue("@rid", returnId);
                            mv.Parameters.AddWithValue("@uid", actor.Id);
                            mv.Parameters.AddWithValue("@uname", actor.FullName);
                            mv.Parameters.AddWithValue("@notes", $"{returnNumber} (damaged +{line.Qty} to damaged stock)");
                            mv.ExecuteNonQuery();
                        }
                    }
                }

                long nextReturns = activeSession.CashReturnsCents + totalCents;
                activeSession.CashReturnsCents = nextReturns;
                long nextExpected = ComputeExpectedCash(activeSession);

                using (var csUp = _db.CreateCommand())
                {
                    csUp.Transaction = tx;
                    csUp.CommandText = "UPDATE cash_sessions SET cash_returns_cents = @cr, expected_cash_cents = @ex WHERE id = @sid;";
                    csUp.Parameters.AddWithValue("@cr", nextReturns);
                    csUp.Parameters.AddWithValue("@ex", nextExpected);
                    csUp.Parameters.AddWithValue("@sid", activeSession.Id);
                    csUp.ExecuteNonQuery();
                }

                using (var cm = _db.CreateCommand())
                {
                    cm.Transaction = tx;
                    cm.CommandText = @"
INSERT INTO cash_movements (cash_session_id, movement_type, amount_cents, reference_type, reference_id, user_id, notes)
VALUES (@sid, 'return', @amt, 'return', @rid, @uid, @notes);";
                    cm.Parameters.AddWithValue("@sid", activeSession.Id);
                    cm.Parameters.AddWithValue("@amt", -totalCents);
                    cm.Parameters.AddWithValue("@rid", returnId);
                    cm.Parameters.AddWithValue("@uid", actor.Id);
                    cm.Parameters.AddWithValue("@notes", returnNumber);
                    cm.ExecuteNonQuery();
                }

                LogAudit(_db, tx, actor.Id, actor.Username, "CREATE_RETURN", "return", returnId.ToString(), new { returnNumber, totalCents });
                return GetReturnByIdCore(_db, tx, returnId)!;
            });
        }
    }

    public List<ReturnInvoice> ListReturns(int limit = 150)
    {
        lock (_sync)
        {
            var list = new List<ReturnInvoice>();
            using var cmd = _db.CreateCommand();
            cmd.CommandText = "SELECT id, return_number, user_id, user_name_snapshot, cash_session_id, total_cents, notes, created_at FROM return_invoices ORDER BY id DESC LIMIT @lim;";
            cmd.Parameters.AddWithValue("@lim", limit);
            using var r = cmd.ExecuteReader();
            while (r.Read())
            {
                list.Add(new ReturnInvoice
                {
                    Id = r.GetInt64(0),
                    ReturnNumber = r.GetString(1),
                    UserId = r.GetInt64(2),
                    UserNameSnapshot = r.GetString(3),
                    CashSessionId = r.IsDBNull(4) ? null : r.GetInt64(4),
                    TotalCents = r.GetInt64(5),
                    Notes = r.IsDBNull(6) ? null : r.GetString(6),
                    CreatedAt = r.GetString(7),
                });
            }
            return list;
        }
    }

    public ReturnInvoice GetReturnById(long id)
    {
        lock (_sync)
        {
            return GetReturnByIdCore(_db, null, id) ?? throw new AppException(404, "Return invoice not found");
        }
    }

    private static ReturnInvoice? GetReturnByIdCore(SqliteConnection conn, SqliteTransaction? tx, long id)
    {
        ReturnInvoice? ret = null;
        using (var cmd = conn.CreateCommand())
        {
            cmd.Transaction = tx;
            cmd.CommandText = "SELECT id, return_number, user_id, user_name_snapshot, cash_session_id, total_cents, notes, created_at FROM return_invoices WHERE id = @id;";
            cmd.Parameters.AddWithValue("@id", id);
            using var r = cmd.ExecuteReader();
            if (r.Read())
            {
                ret = new ReturnInvoice
                {
                    Id = r.GetInt64(0),
                    ReturnNumber = r.GetString(1),
                    UserId = r.GetInt64(2),
                    UserNameSnapshot = r.GetString(3),
                    CashSessionId = r.IsDBNull(4) ? null : r.GetInt64(4),
                    TotalCents = r.GetInt64(5),
                    Notes = r.IsDBNull(6) ? null : r.GetString(6),
                    CreatedAt = r.GetString(7),
                };
            }
        }
        if (ret == null) return null;

        using var iCmd = conn.CreateCommand();
        iCmd.Transaction = tx;
        iCmd.CommandText = "SELECT id, return_invoice_id, product_id, product_name_snapshot, qty, unit_price_cents, line_total_cents, condition FROM return_items WHERE return_invoice_id = @id;";
        iCmd.Parameters.AddWithValue("@id", id);
        using var ir = iCmd.ExecuteReader();
        while (ir.Read())
        {
            ret.Items.Add(new ReturnItem
            {
                Id = ir.GetInt64(0),
                ReturnInvoiceId = ir.GetInt64(1),
                ProductId = ir.IsDBNull(2) ? null : ir.GetInt64(2),
                ProductNameSnapshot = ir.GetString(3),
                Qty = ir.GetDouble(4),
                UnitPriceCents = ir.GetInt64(5),
                LineTotalCents = ir.GetInt64(6),
                Condition = ir.GetString(7),
            });
        }
        return ret;
    }

    // =========================================================================
    // SUPPLIERS & PURCHASES
    // =========================================================================

    public List<Supplier> ListSuppliers()
    {
        lock (_sync)
        {
            var list = new List<Supplier>();
            using var cmd = _db.CreateCommand();
            cmd.CommandText = "SELECT id, name, phone, address, email, notes, opening_balance_cents, current_balance_cents, is_active, created_at FROM suppliers ORDER BY id DESC;";
            using var r = cmd.ExecuteReader();
            while (r.Read())
            {
                list.Add(new Supplier
                {
                    Id = r.GetInt64(0),
                    Name = r.GetString(1),
                    Phone = r.IsDBNull(2) ? null : r.GetString(2),
                    Address = r.IsDBNull(3) ? null : r.GetString(3),
                    Email = r.IsDBNull(4) ? null : r.GetString(4),
                    Notes = r.IsDBNull(5) ? null : r.GetString(5),
                    OpeningBalanceCents = r.GetInt64(6),
                    CurrentBalanceCents = r.GetInt64(7),
                    IsActive = r.GetInt32(8) == 1,
                    CreatedAt = r.GetString(9),
                });
            }
            return list;
        }
    }

    public Supplier CreateSupplier(User actor, string name, string? phone = null, string? address = null, string? email = null, string? notes = null, long openingBalanceCents = 0)
    {
        string cleanName = (name ?? string.Empty).Trim();
        if (string.IsNullOrEmpty(cleanName)) throw new AppException(400, "Supplier name is required");

        lock (_sync)
        {
            return DatabaseInitializer.RunTransaction(_db, tx =>
            {
                using var ins = _db.CreateCommand();
                ins.Transaction = tx;
                ins.CommandText = @"
INSERT INTO suppliers (name, phone, address, email, notes, opening_balance_cents, current_balance_cents)
VALUES (@n, @p, @a, @e, @no, @ob, @ob);";
                ins.Parameters.AddWithValue("@n", cleanName);
                ins.Parameters.AddWithValue("@p", DbVal(phone));
                ins.Parameters.AddWithValue("@a", DbVal(address));
                ins.Parameters.AddWithValue("@e", DbVal(email));
                ins.Parameters.AddWithValue("@no", DbVal(notes));
                ins.Parameters.AddWithValue("@ob", openingBalanceCents);
                ins.ExecuteNonQuery();

                long id = GetLastInsertId(_db, tx);
                LogAudit(_db, tx, actor.Id, actor.Username, "CREATE_SUPPLIER", "supplier", id.ToString(), new { name = cleanName });
                return GetSupplierByIdCore(_db, tx, id)!;
            });
        }
    }

    public Supplier UpdateSupplier(User actor, long supplierId, string name, string? phone, string? address, string? email, string? notes, bool isActive = true)
    {
        lock (_sync)
        {
            return DatabaseInitializer.RunTransaction(_db, tx =>
            {
                var existing = GetSupplierByIdCore(_db, tx, supplierId) ?? throw new AppException(404, "Supplier not found");
                string cleanName = string.IsNullOrWhiteSpace(name) ? existing.Name : name.Trim();

                using var upd = _db.CreateCommand();
                upd.Transaction = tx;
                upd.CommandText = "UPDATE suppliers SET name = @n, phone = @p, address = @a, email = @e, notes = @no, is_active = @ia WHERE id = @id;";
                upd.Parameters.AddWithValue("@n", cleanName);
                upd.Parameters.AddWithValue("@p", DbVal(phone));
                upd.Parameters.AddWithValue("@a", DbVal(address));
                upd.Parameters.AddWithValue("@e", DbVal(email));
                upd.Parameters.AddWithValue("@no", DbVal(notes));
                upd.Parameters.AddWithValue("@ia", isActive ? 1 : 0);
                upd.Parameters.AddWithValue("@id", supplierId);
                upd.ExecuteNonQuery();

                LogAudit(_db, tx, actor.Id, actor.Username, "UPDATE_SUPPLIER", "supplier", supplierId.ToString(), new { name = cleanName });
                return GetSupplierByIdCore(_db, tx, supplierId)!;
            });
        }
    }

    private static Supplier? GetSupplierByIdCore(SqliteConnection conn, SqliteTransaction? tx, long id)
    {
        using var cmd = conn.CreateCommand();
        cmd.Transaction = tx;
        cmd.CommandText = "SELECT id, name, phone, address, email, notes, opening_balance_cents, current_balance_cents, is_active, created_at FROM suppliers WHERE id = @id;";
        cmd.Parameters.AddWithValue("@id", id);
        using var r = cmd.ExecuteReader();
        if (!r.Read()) return null;
        return new Supplier
        {
            Id = r.GetInt64(0),
            Name = r.GetString(1),
            Phone = r.IsDBNull(2) ? null : r.GetString(2),
            Address = r.IsDBNull(3) ? null : r.GetString(3),
            Email = r.IsDBNull(4) ? null : r.GetString(4),
            Notes = r.IsDBNull(5) ? null : r.GetString(5),
            OpeningBalanceCents = r.GetInt64(6),
            CurrentBalanceCents = r.GetInt64(7),
            IsActive = r.GetInt32(8) == 1,
            CreatedAt = r.GetString(9),
        };
    }

    public SupplierStatement GetSupplierStatement(long supplierId)
    {
        lock (_sync)
        {
            var sup = GetSupplierByIdCore(_db, null, supplierId) ?? throw new AppException(404, "Supplier not found");
            var invoices = new List<PurchaseInvoice>();
            using (var ic = _db.CreateCommand())
            {
                ic.CommandText = @"
SELECT id, invoice_number, supplier_id, supplier_ref, user_id, total_cents, paid_cents, remaining_cents, costing_policy, status, invoice_date, notes, created_at
FROM purchase_invoices WHERE supplier_id = @sid ORDER BY invoice_date DESC, id DESC;";
                ic.Parameters.AddWithValue("@sid", supplierId);
                using var r = ic.ExecuteReader();
                while (r.Read())
                {
                    invoices.Add(new PurchaseInvoice
                    {
                        Id = r.GetInt64(0),
                        InvoiceNumber = r.GetString(1),
                        SupplierId = r.GetInt64(2),
                        SupplierName = sup.Name,
                        SupplierRef = r.IsDBNull(3) ? null : r.GetString(3),
                        UserId = r.GetInt64(4),
                        TotalCents = r.GetInt64(5),
                        PaidCents = r.GetInt64(6),
                        RemainingCents = r.GetInt64(7),
                        CostingPolicy = r.GetString(8),
                        Status = r.GetString(9),
                        InvoiceDate = r.GetString(10),
                        Notes = r.IsDBNull(11) ? null : r.GetString(11),
                        CreatedAt = r.GetString(12),
                    });
                }
            }

            var payments = new List<SupplierPayment>();
            using (var pc = _db.CreateCommand())
            {
                pc.CommandText = @"
SELECT id, supplier_id, purchase_invoice_id, user_id, cash_session_id, amount_cents, payment_date, notes, created_at
FROM supplier_payments WHERE supplier_id = @sid ORDER BY payment_date DESC, id DESC;";
                pc.Parameters.AddWithValue("@sid", supplierId);
                using var r = pc.ExecuteReader();
                while (r.Read())
                {
                    payments.Add(new SupplierPayment
                    {
                        Id = r.GetInt64(0),
                        SupplierId = r.GetInt64(1),
                        SupplierName = sup.Name,
                        PurchaseInvoiceId = r.IsDBNull(2) ? null : r.GetInt64(2),
                        UserId = r.GetInt64(3),
                        CashSessionId = r.IsDBNull(4) ? null : r.GetInt64(4),
                        AmountCents = r.GetInt64(5),
                        PaymentDate = r.GetString(6),
                        Notes = r.IsDBNull(7) ? null : r.GetString(7),
                        CreatedAt = r.GetString(8),
                    });
                }
            }

            return new SupplierStatement { Supplier = sup, Invoices = invoices, Payments = payments };
        }
    }

    public PurchaseInvoice CreatePurchaseInvoice(
        User actor,
        long supplierId,
        List<(long ProductId, double Qty, long UnitCostCents)> items,
        long paidCents,
        string? supplierRef = null,
        string? invoiceDate = null,
        bool payFromCashRegister = true,
        string? notes = null)
    {
        if (items == null || items.Count == 0) throw new AppException(400, "Purchase invoice must contain at least one item");

        lock (_sync)
        {
            return DatabaseInitializer.RunTransaction(_db, tx =>
            {
                var supplier = GetSupplierByIdCore(_db, tx, supplierId) ?? throw new AppException(404, "Supplier not found");
                string? cleanRef = string.IsNullOrWhiteSpace(supplierRef) ? null : supplierRef.Trim();
                if (cleanRef != null)
                {
                    using var dc = _db.CreateCommand();
                    dc.Transaction = tx;
                    dc.CommandText = "SELECT id FROM purchase_invoices WHERE supplier_id = @sid AND supplier_ref = @ref;";
                    dc.Parameters.AddWithValue("@sid", supplier.Id);
                    dc.Parameters.AddWithValue("@ref", cleanRef);
                    if (dc.ExecuteScalar() != null)
                        throw new AppException(409, "Duplicate supplier invoice reference", "DUPLICATE_PURCHASE_REF");
                }

                var settings = GetSettingsCore(_db, tx);
                string prefix = string.IsNullOrWhiteSpace(settings.PurchasePrefix) ? "ACH" : settings.PurchasePrefix;
                string costingPolicy = string.IsNullOrWhiteSpace(settings.CostingPolicy) ? "last_cost" : settings.CostingPolicy;
                string invoiceNumber = NextSequenceNumber(_db, tx, "purchase_invoices", "invoice_number", prefix);
                string date = !string.IsNullOrWhiteSpace(invoiceDate) && invoiceDate.Length >= 10 ? invoiceDate[..10] : FormatHelper.TodayIso();

                long totalCents = 0;
                var prepared = new List<(Product Product, double Qty, long UnitCost, long LineTotal)>();
                foreach (var item in items)
                {
                    double qty = FormatHelper.RoundQty(item.Qty);
                    if (double.IsNaN(qty) || qty <= 0) throw new AppException(400, "Purchase quantity must be positive");
                    if (item.UnitCostCents < 0) throw new AppException(400, "Purchase cost cannot be negative");

                    var prod = GetProductByIdCore(_db, tx, item.ProductId) ?? throw new AppException(404, $"Product #{item.ProductId} not found");
                    long lineTotal = (long)Math.Round(qty * item.UnitCostCents, MidpointRounding.AwayFromZero);
                    totalCents += lineTotal;
                    prepared.Add((prod, qty, item.UnitCostCents, lineTotal));
                }

                if (paidCents < 0 || paidCents > totalCents)
                    throw new AppException(400, "Paid amount must be between 0 and invoice total");

                long remainingCents = totalCents - paidCents;
                string status = remainingCents == 0 ? "paid" : paidCents > 0 ? "partial" : "unpaid";
                var activeSession = paidCents > 0 && payFromCashRegister ? GetActiveCashSessionCore(_db, tx) : null;

                using (var pi = _db.CreateCommand())
                {
                    pi.Transaction = tx;
                    pi.CommandText = @"
INSERT INTO purchase_invoices (invoice_number, supplier_id, supplier_ref, user_id, total_cents, paid_cents, remaining_cents, costing_policy, status, invoice_date, notes)
VALUES (@num, @sid, @ref, @uid, @tot, @paid, @rem, @cp, @st, @dt, @notes);";
                    pi.Parameters.AddWithValue("@num", invoiceNumber);
                    pi.Parameters.AddWithValue("@sid", supplier.Id);
                    pi.Parameters.AddWithValue("@ref", DbVal(cleanRef));
                    pi.Parameters.AddWithValue("@uid", actor.Id);
                    pi.Parameters.AddWithValue("@tot", totalCents);
                    pi.Parameters.AddWithValue("@paid", paidCents);
                    pi.Parameters.AddWithValue("@rem", remainingCents);
                    pi.Parameters.AddWithValue("@cp", costingPolicy);
                    pi.Parameters.AddWithValue("@st", status);
                    pi.Parameters.AddWithValue("@dt", date);
                    pi.Parameters.AddWithValue("@notes", DbVal(notes));
                    pi.ExecuteNonQuery();
                }

                long purchaseId = GetLastInsertId(_db, tx);

                foreach (var line in prepared)
                {
                    var latest = GetProductByIdCore(_db, tx, line.Product.Id)!;
                    double prevStock = FormatHelper.RoundQty(latest.StockQty);
                    double newStock = FormatHelper.RoundQty(prevStock + line.Qty);

                    long nextCost = latest.PurchasePriceCents;
                    if (costingPolicy == "last_cost")
                    {
                        nextCost = line.UnitCost;
                    }
                    else if (costingPolicy == "weighted_average")
                    {
                        double existingQty = Math.Max(0, prevStock);
                        double totalUnits = existingQty + line.Qty;
                        nextCost = totalUnits > 0
                            ? (long)Math.Round((existingQty * latest.PurchasePriceCents + line.Qty * line.UnitCost) / totalUnits, MidpointRounding.AwayFromZero)
                            : line.UnitCost;
                    }

                    using (var li = _db.CreateCommand())
                    {
                        li.Transaction = tx;
                        li.CommandText = @"
INSERT INTO purchase_items (purchase_invoice_id, product_id, product_name_snapshot, qty, unit_cost_cents, line_total_cents)
VALUES (@pid, @prid, @pname, @qty, @uc, @lt);";
                        li.Parameters.AddWithValue("@pid", purchaseId);
                        li.Parameters.AddWithValue("@prid", line.Product.Id);
                        li.Parameters.AddWithValue("@pname", line.Product.NameFr);
                        li.Parameters.AddWithValue("@qty", line.Qty);
                        li.Parameters.AddWithValue("@uc", line.UnitCost);
                        li.Parameters.AddWithValue("@lt", line.LineTotal);
                        li.ExecuteNonQuery();
                    }

                    using (var up = _db.CreateCommand())
                    {
                        up.Transaction = tx;
                        up.CommandText = "UPDATE products SET stock_qty = @ns, purchase_price_cents = @nc, updated_at = datetime('now') WHERE id = @id;";
                        up.Parameters.AddWithValue("@ns", newStock);
                        up.Parameters.AddWithValue("@nc", nextCost);
                        up.Parameters.AddWithValue("@id", line.Product.Id);
                        up.ExecuteNonQuery();
                    }

                    using (var mv = _db.CreateCommand())
                    {
                        mv.Transaction = tx;
                        mv.CommandText = @"
INSERT INTO stock_movements (product_id, movement_type, quantity_delta, previous_stock, new_stock, reference_type, reference_id, user_id, user_name_snapshot, notes)
VALUES (@prid, 'purchase', @q, @ps, @ns, 'purchase', @rid, @uid, @uname, @notes);";
                        mv.Parameters.AddWithValue("@prid", line.Product.Id);
                        mv.Parameters.AddWithValue("@q", line.Qty);
                        mv.Parameters.AddWithValue("@ps", prevStock);
                        mv.Parameters.AddWithValue("@ns", newStock);
                        mv.Parameters.AddWithValue("@rid", purchaseId);
                        mv.Parameters.AddWithValue("@uid", actor.Id);
                        mv.Parameters.AddWithValue("@uname", actor.FullName);
                        mv.Parameters.AddWithValue("@notes", $"{invoiceNumber} ({supplier.Name})");
                        mv.ExecuteNonQuery();
                    }
                }

                if (remainingCents > 0)
                {
                    using var supUp = _db.CreateCommand();
                    supUp.Transaction = tx;
                    supUp.CommandText = "UPDATE suppliers SET current_balance_cents = current_balance_cents + @rem WHERE id = @sid;";
                    supUp.Parameters.AddWithValue("@rem", remainingCents);
                    supUp.Parameters.AddWithValue("@sid", supplier.Id);
                    supUp.ExecuteNonQuery();
                }

                if (paidCents > 0)
                {
                    using var spIns = _db.CreateCommand();
                    spIns.Transaction = tx;
                    spIns.CommandText = @"
INSERT INTO supplier_payments (supplier_id, purchase_invoice_id, user_id, cash_session_id, amount_cents, payment_date, notes)
VALUES (@sid, @pid, @uid, @csid, @amt, @dt, @notes);";
                    spIns.Parameters.AddWithValue("@sid", supplier.Id);
                    spIns.Parameters.AddWithValue("@pid", purchaseId);
                    spIns.Parameters.AddWithValue("@uid", actor.Id);
                    spIns.Parameters.AddWithValue("@csid", DbVal(activeSession?.Id));
                    spIns.Parameters.AddWithValue("@amt", paidCents);
                    spIns.Parameters.AddWithValue("@dt", date);
                    spIns.Parameters.AddWithValue("@notes", $"Initial payment for {invoiceNumber}");
                    spIns.ExecuteNonQuery();

                    long payId = GetLastInsertId(_db, tx);
                    if (activeSession != null)
                    {
                        activeSession.SupplierPaymentsCents += paidCents;
                        long nextExpected = ComputeExpectedCash(activeSession);
                        using (var csUp = _db.CreateCommand())
                        {
                            csUp.Transaction = tx;
                            csUp.CommandText = "UPDATE cash_sessions SET supplier_payments_cents = @sp, expected_cash_cents = @ex WHERE id = @csid;";
                            csUp.Parameters.AddWithValue("@sp", activeSession.SupplierPaymentsCents);
                            csUp.Parameters.AddWithValue("@ex", nextExpected);
                            csUp.Parameters.AddWithValue("@csid", activeSession.Id);
                            csUp.ExecuteNonQuery();
                        }
                        using (var cm = _db.CreateCommand())
                        {
                            cm.Transaction = tx;
                            cm.CommandText = @"
INSERT INTO cash_movements (cash_session_id, movement_type, amount_cents, reference_type, reference_id, user_id, notes)
VALUES (@csid, 'supplier_payment', @amt, 'supplier_payment', @rid, @uid, @notes);";
                            cm.Parameters.AddWithValue("@csid", activeSession.Id);
                            cm.Parameters.AddWithValue("@amt", -paidCents);
                            cm.Parameters.AddWithValue("@rid", payId);
                            cm.Parameters.AddWithValue("@uid", actor.Id);
                            cm.Parameters.AddWithValue("@notes", $"{invoiceNumber} ({supplier.Name})");
                            cm.ExecuteNonQuery();
                        }
                    }
                }

                LogAudit(_db, tx, actor.Id, actor.Username, "CREATE_PURCHASE", "purchase_invoice", purchaseId.ToString(), new { invoiceNumber, supplierId, totalCents, paidCents, remainingCents });
                return GetPurchaseByIdCore(_db, tx, purchaseId)!;
            });
        }
    }

    public List<PurchaseInvoice> ListPurchases(int limit = 150)
    {
        lock (_sync)
        {
            var list = new List<PurchaseInvoice>();
            using var cmd = _db.CreateCommand();
            cmd.CommandText = @"
SELECT pi.id, pi.invoice_number, pi.supplier_id, s.name, pi.supplier_ref, pi.user_id, u.full_name,
       pi.total_cents, pi.paid_cents, pi.remaining_cents, pi.costing_policy, pi.status, pi.invoice_date, pi.notes, pi.created_at
FROM purchase_invoices pi
JOIN suppliers s ON s.id = pi.supplier_id
JOIN users u ON u.id = pi.user_id
ORDER BY pi.id DESC LIMIT @lim;";
            cmd.Parameters.AddWithValue("@lim", limit);
            using var r = cmd.ExecuteReader();
            while (r.Read())
            {
                list.Add(new PurchaseInvoice
                {
                    Id = r.GetInt64(0),
                    InvoiceNumber = r.GetString(1),
                    SupplierId = r.GetInt64(2),
                    SupplierName = r.GetString(3),
                    SupplierRef = r.IsDBNull(4) ? null : r.GetString(4),
                    UserId = r.GetInt64(5),
                    UserName = r.GetString(6),
                    TotalCents = r.GetInt64(7),
                    PaidCents = r.GetInt64(8),
                    RemainingCents = r.GetInt64(9),
                    CostingPolicy = r.GetString(10),
                    Status = r.GetString(11),
                    InvoiceDate = r.GetString(12),
                    Notes = r.IsDBNull(13) ? null : r.GetString(13),
                    CreatedAt = r.GetString(14),
                });
            }
            return list;
        }
    }

    public PurchaseInvoice GetPurchaseById(long id)
    {
        lock (_sync)
        {
            return GetPurchaseByIdCore(_db, null, id) ?? throw new AppException(404, "Purchase invoice not found");
        }
    }

    private static PurchaseInvoice? GetPurchaseByIdCore(SqliteConnection conn, SqliteTransaction? tx, long id)
    {
        PurchaseInvoice? inv = null;
        using (var cmd = conn.CreateCommand())
        {
            cmd.Transaction = tx;
            cmd.CommandText = @"
SELECT pi.id, pi.invoice_number, pi.supplier_id, s.name, pi.supplier_ref, pi.user_id, u.full_name,
       pi.total_cents, pi.paid_cents, pi.remaining_cents, pi.costing_policy, pi.status, pi.invoice_date, pi.notes, pi.created_at
FROM purchase_invoices pi
JOIN suppliers s ON s.id = pi.supplier_id
JOIN users u ON u.id = pi.user_id
WHERE pi.id = @id;";
            cmd.Parameters.AddWithValue("@id", id);
            using var r = cmd.ExecuteReader();
            if (r.Read())
            {
                inv = new PurchaseInvoice
                {
                    Id = r.GetInt64(0),
                    InvoiceNumber = r.GetString(1),
                    SupplierId = r.GetInt64(2),
                    SupplierName = r.GetString(3),
                    SupplierRef = r.IsDBNull(4) ? null : r.GetString(4),
                    UserId = r.GetInt64(5),
                    UserName = r.GetString(6),
                    TotalCents = r.GetInt64(7),
                    PaidCents = r.GetInt64(8),
                    RemainingCents = r.GetInt64(9),
                    CostingPolicy = r.GetString(10),
                    Status = r.GetString(11),
                    InvoiceDate = r.GetString(12),
                    Notes = r.IsDBNull(13) ? null : r.GetString(13),
                    CreatedAt = r.GetString(14),
                };
            }
        }
        if (inv == null) return null;

        using var iCmd = conn.CreateCommand();
        iCmd.Transaction = tx;
        iCmd.CommandText = "SELECT id, purchase_invoice_id, product_id, product_name_snapshot, qty, unit_cost_cents, line_total_cents FROM purchase_items WHERE purchase_invoice_id = @id;";
        iCmd.Parameters.AddWithValue("@id", id);
        using var ir = iCmd.ExecuteReader();
        while (ir.Read())
        {
            inv.Items.Add(new PurchaseItem
            {
                Id = ir.GetInt64(0),
                PurchaseInvoiceId = ir.GetInt64(1),
                ProductId = ir.IsDBNull(2) ? null : ir.GetInt64(2),
                ProductNameSnapshot = ir.GetString(3),
                Qty = ir.GetDouble(4),
                UnitCostCents = ir.GetInt64(5),
                LineTotalCents = ir.GetInt64(6),
            });
        }
        return inv;
    }

    public SupplierPayment RecordSupplierPayment(User actor, long supplierId, long amountCents, long? purchaseInvoiceId = null, string? paymentDate = null, bool payFromCashRegister = true, string? notes = null)
    {
        if (amountCents <= 0) throw new AppException(400, "Payment amount must be positive");

        lock (_sync)
        {
            return DatabaseInitializer.RunTransaction(_db, tx =>
            {
                return RecordSupplierPaymentCore(_db, tx, actor, supplierId, amountCents, purchaseInvoiceId, paymentDate, payFromCashRegister, notes);
            });
        }
    }

    private static SupplierPayment RecordSupplierPaymentCore(SqliteConnection conn, SqliteTransaction tx, User actor, long supplierId, long amountCents, long? purchaseInvoiceId, string? paymentDate, bool payFromCashRegister, string? notes)
    {
        var supplier = GetSupplierByIdCore(conn, tx, supplierId) ?? throw new AppException(404, "Supplier not found");

        if (purchaseInvoiceId.HasValue)
        {
            long paid = 0, rem = 0;
            bool found = false;
            using (var ic = conn.CreateCommand())
            {
                ic.Transaction = tx;
                ic.CommandText = "SELECT paid_cents, remaining_cents FROM purchase_invoices WHERE id = @id AND supplier_id = @sid;";
                ic.Parameters.AddWithValue("@id", purchaseInvoiceId.Value);
                ic.Parameters.AddWithValue("@sid", supplier.Id);
                using var r = ic.ExecuteReader();
                if (r.Read())
                {
                    found = true;
                    paid = r.GetInt64(0);
                    rem = r.GetInt64(1);
                }
            }
            if (!found) throw new AppException(404, "Purchase invoice not found for this supplier");
            if (amountCents > rem) throw new AppException(400, "Payment exceeds invoice remaining debt");
            long nextPaid = paid + amountCents;
            long nextRem = rem - amountCents;
            string nextStatus = nextRem == 0 ? "paid" : "partial";
            using var up = conn.CreateCommand();
            up.Transaction = tx;
            up.CommandText = "UPDATE purchase_invoices SET paid_cents = @p, remaining_cents = @r, status = @s WHERE id = @id;";
            up.Parameters.AddWithValue("@p", nextPaid);
            up.Parameters.AddWithValue("@r", nextRem);
            up.Parameters.AddWithValue("@s", nextStatus);
            up.Parameters.AddWithValue("@id", purchaseInvoiceId.Value);
            up.ExecuteNonQuery();
        }

        var activeSession = payFromCashRegister ? GetActiveCashSessionCore(conn, tx) : null;
        string payDate = !string.IsNullOrWhiteSpace(paymentDate) && paymentDate.Length >= 10 ? paymentDate[..10] : FormatHelper.TodayIso();

        using (var ins = conn.CreateCommand())
        {
            ins.Transaction = tx;
            ins.CommandText = @"
INSERT INTO supplier_payments (supplier_id, purchase_invoice_id, user_id, cash_session_id, amount_cents, payment_date, notes)
VALUES (@sid, @pid, @uid, @csid, @amt, @dt, @notes);";
            ins.Parameters.AddWithValue("@sid", supplier.Id);
            ins.Parameters.AddWithValue("@pid", DbVal(purchaseInvoiceId));
            ins.Parameters.AddWithValue("@uid", actor.Id);
            ins.Parameters.AddWithValue("@csid", DbVal(activeSession?.Id));
            ins.Parameters.AddWithValue("@amt", amountCents);
            ins.Parameters.AddWithValue("@dt", payDate);
            ins.Parameters.AddWithValue("@notes", DbVal(notes));
            ins.ExecuteNonQuery();
        }

        long paymentId = GetLastInsertId(conn, tx);

        using (var supUp = conn.CreateCommand())
        {
            supUp.Transaction = tx;
            supUp.CommandText = "UPDATE suppliers SET current_balance_cents = current_balance_cents - @amt WHERE id = @sid;";
            supUp.Parameters.AddWithValue("@amt", amountCents);
            supUp.Parameters.AddWithValue("@sid", supplier.Id);
            supUp.ExecuteNonQuery();
        }

        if (activeSession != null)
        {
            activeSession.SupplierPaymentsCents += amountCents;
            long nextExpected = ComputeExpectedCash(activeSession);
            using (var csUp = conn.CreateCommand())
            {
                csUp.Transaction = tx;
                csUp.CommandText = "UPDATE cash_sessions SET supplier_payments_cents = @sp, expected_cash_cents = @ex WHERE id = @csid;";
                csUp.Parameters.AddWithValue("@sp", activeSession.SupplierPaymentsCents);
                csUp.Parameters.AddWithValue("@ex", nextExpected);
                csUp.Parameters.AddWithValue("@csid", activeSession.Id);
                csUp.ExecuteNonQuery();
            }
            using (var cm = conn.CreateCommand())
            {
                cm.Transaction = tx;
                cm.CommandText = @"
INSERT INTO cash_movements (cash_session_id, movement_type, amount_cents, reference_type, reference_id, user_id, notes)
VALUES (@csid, 'supplier_payment', @amt, 'supplier_payment', @rid, @uid, @notes);";
                cm.Parameters.AddWithValue("@csid", activeSession.Id);
                cm.Parameters.AddWithValue("@amt", -amountCents);
                cm.Parameters.AddWithValue("@rid", paymentId);
                cm.Parameters.AddWithValue("@uid", actor.Id);
                cm.Parameters.AddWithValue("@notes", string.IsNullOrWhiteSpace(notes) ? $"Supplier {supplier.Name}" : notes.Trim());
                cm.ExecuteNonQuery();
            }
        }

        LogAudit(conn, tx, actor.Id, actor.Username, "SUPPLIER_PAYMENT", "supplier_payment", paymentId.ToString(), new { supplierId = supplier.Id, amountCents });
        return new SupplierPayment
        {
            Id = paymentId,
            SupplierId = supplier.Id,
            SupplierName = supplier.Name,
            PurchaseInvoiceId = purchaseInvoiceId,
            UserId = actor.Id,
            UserName = actor.FullName,
            CashSessionId = activeSession?.Id,
            AmountCents = amountCents,
            PaymentDate = payDate,
            Notes = notes,
        };
    }

    // =========================================================================
    // EXPENSES
    // =========================================================================

    private static readonly HashSet<string> ValidExpenseCategories = new(StringComparer.Ordinal)
    {
        "rent", "electricity", "water", "transport", "maintenance", "salaries", "supplier_payment", "other"
    };

    public List<Expense> ListExpenses(string? startDate = null, string? endDate = null, string? category = null)
    {
        lock (_sync)
        {
            var clauses = new List<string>();
            if (!string.IsNullOrWhiteSpace(startDate)) clauses.Add("e.expense_date >= @sd");
            if (!string.IsNullOrWhiteSpace(endDate)) clauses.Add("e.expense_date <= @ed");
            if (!string.IsNullOrWhiteSpace(category) && category != "all") clauses.Add("e.category = @cat");
            string where = clauses.Count > 0 ? "WHERE " + string.Join(" AND ", clauses) : "";

            var list = new List<Expense>();
            using var cmd = _db.CreateCommand();
            cmd.CommandText = $@"
SELECT e.id, e.category, e.amount_cents, e.description, e.expense_date, e.user_id, u.full_name, e.cash_session_id, e.supplier_payment_id, e.created_at
FROM expenses e
JOIN users u ON u.id = e.user_id
{where}
ORDER BY e.expense_date DESC, e.id DESC;";
            if (!string.IsNullOrWhiteSpace(startDate)) cmd.Parameters.AddWithValue("@sd", startDate);
            if (!string.IsNullOrWhiteSpace(endDate)) cmd.Parameters.AddWithValue("@ed", endDate);
            if (!string.IsNullOrWhiteSpace(category) && category != "all") cmd.Parameters.AddWithValue("@cat", category);

            using var r = cmd.ExecuteReader();
            while (r.Read())
            {
                list.Add(new Expense
                {
                    Id = r.GetInt64(0),
                    Category = r.GetString(1),
                    AmountCents = r.GetInt64(2),
                    Description = r.GetString(3),
                    ExpenseDate = r.GetString(4),
                    UserId = r.GetInt64(5),
                    UserName = r.GetString(6),
                    CashSessionId = r.IsDBNull(7) ? null : r.GetInt64(7),
                    SupplierPaymentId = r.IsDBNull(8) ? null : r.GetInt64(8),
                    CreatedAt = r.GetString(9),
                });
            }
            return list;
        }
    }

    public Expense CreateExpense(User actor, string category, long amountCents, string description, string? expenseDate = null, bool deductFromCash = true, long? supplierId = null)
    {
        if (amountCents <= 0) throw new AppException(400, "Expense amount must be positive");
        string desc = (description ?? string.Empty).Trim();
        if (string.IsNullOrEmpty(desc)) throw new AppException(400, "Expense description is required");
        if (!ValidExpenseCategories.Contains(category)) throw new AppException(400, "Invalid expense category");

        string expDate = !string.IsNullOrWhiteSpace(expenseDate) && expenseDate.Length >= 10 ? expenseDate[..10] : FormatHelper.TodayIso();

        lock (_sync)
        {
            return DatabaseInitializer.RunTransaction(_db, tx =>
            {
                if (category == "supplier_payment" && supplierId.HasValue)
                {
                    var payment = RecordSupplierPaymentCore(_db, tx, actor, supplierId.Value, amountCents, null, expDate, deductFromCash, desc);
                    using var ins = _db.CreateCommand();
                    ins.Transaction = tx;
                    ins.CommandText = @"
INSERT INTO expenses (category, amount_cents, description, expense_date, user_id, cash_session_id, supplier_payment_id)
VALUES ('supplier_payment', @amt, @desc, @dt, @uid, @csid, @spid);";
                    ins.Parameters.AddWithValue("@amt", amountCents);
                    ins.Parameters.AddWithValue("@desc", desc);
                    ins.Parameters.AddWithValue("@dt", expDate);
                    ins.Parameters.AddWithValue("@uid", actor.Id);
                    ins.Parameters.AddWithValue("@csid", DbVal(payment.CashSessionId));
                    ins.Parameters.AddWithValue("@spid", payment.Id);
                    ins.ExecuteNonQuery();

                    return new Expense
                    {
                        Id = GetLastInsertId(_db, tx),
                        Category = "supplier_payment",
                        AmountCents = amountCents,
                        Description = desc,
                        ExpenseDate = expDate,
                        UserId = actor.Id,
                        UserName = actor.FullName,
                        CashSessionId = payment.CashSessionId,
                        SupplierPaymentId = payment.Id,
                    };
                }

                var activeSession = deductFromCash ? GetActiveCashSessionCore(_db, tx) : null;
                using (var ins = _db.CreateCommand())
                {
                    ins.Transaction = tx;
                    ins.CommandText = @"
INSERT INTO expenses (category, amount_cents, description, expense_date, user_id, cash_session_id, supplier_payment_id)
VALUES (@cat, @amt, @desc, @dt, @uid, @csid, NULL);";
                    ins.Parameters.AddWithValue("@cat", category);
                    ins.Parameters.AddWithValue("@amt", amountCents);
                    ins.Parameters.AddWithValue("@desc", desc);
                    ins.Parameters.AddWithValue("@dt", expDate);
                    ins.Parameters.AddWithValue("@uid", actor.Id);
                    ins.Parameters.AddWithValue("@csid", DbVal(activeSession?.Id));
                    ins.ExecuteNonQuery();
                }

                long expenseId = GetLastInsertId(_db, tx);

                if (activeSession != null)
                {
                    activeSession.CashExpensesCents += amountCents;
                    long nextExpected = ComputeExpectedCash(activeSession);
                    using (var csUp = _db.CreateCommand())
                    {
                        csUp.Transaction = tx;
                        csUp.CommandText = "UPDATE cash_sessions SET cash_expenses_cents = @ce, expected_cash_cents = @ex WHERE id = @sid;";
                        csUp.Parameters.AddWithValue("@ce", activeSession.CashExpensesCents);
                        csUp.Parameters.AddWithValue("@ex", nextExpected);
                        csUp.Parameters.AddWithValue("@sid", activeSession.Id);
                        csUp.ExecuteNonQuery();
                    }
                    using (var cm = _db.CreateCommand())
                    {
                        cm.Transaction = tx;
                        cm.CommandText = @"
INSERT INTO cash_movements (cash_session_id, movement_type, amount_cents, reference_type, reference_id, user_id, notes)
VALUES (@sid, 'expense', @amt, 'expense', @rid, @uid, @notes);";
                        cm.Parameters.AddWithValue("@sid", activeSession.Id);
                        cm.Parameters.AddWithValue("@amt", -amountCents);
                        cm.Parameters.AddWithValue("@rid", expenseId);
                        cm.Parameters.AddWithValue("@uid", actor.Id);
                        cm.Parameters.AddWithValue("@notes", desc);
                        cm.ExecuteNonQuery();
                    }
                }

                LogAudit(_db, tx, actor.Id, actor.Username, "CREATE_EXPENSE", "expense", expenseId.ToString(), new { category, amountCents });
                return new Expense
                {
                    Id = expenseId,
                    Category = category,
                    AmountCents = amountCents,
                    Description = desc,
                    ExpenseDate = expDate,
                    UserId = actor.Id,
                    UserName = actor.FullName,
                    CashSessionId = activeSession?.Id,
                };
            });
        }
    }

    // =========================================================================
    // DASHBOARD & REPORTS
    // =========================================================================

    public DashboardMetrics GetDashboardMetrics(string? startDate = null, string? endDate = null, string? mode = null)
    {
        lock (_sync)
        {
            return GetDashboardMetricsCore(_db, startDate, endDate, mode);
        }
    }

    private static DashboardMetrics GetDashboardMetricsCore(SqliteConnection conn, string? startDate, string? endDate, string? mode)
    {
        string effectiveMode = !string.IsNullOrEmpty(mode) ? mode : ((!string.IsNullOrEmpty(startDate) || !string.IsNullOrEmpty(endDate)) ? "range" : "today");
        string start = effectiveMode == "today" ? FormatHelper.TodayIso() : (startDate ?? FormatHelper.TodayIso());
        string end = effectiveMode == "today" ? FormatHelper.TodayIso() : (endDate ?? FormatHelper.TodayIso());
        string startTs = $"{start} 00:00:00";
        string endTs = $"{end} 23:59:59";

        var settings = GetSettingsCore(conn);
        int expiryDays = int.TryParse(settings.ExpiryAlertDays, out int ed) && ed >= 1 ? ed : 30;
        var activeCashSession = GetActiveCashSessionCore(conn);

        long totalSales = 0, totalReturns = 0, cogsSales = 0, cogsReturns = 0, totalPurchases = 0, paidPurchases = 0, totalExpenses = 0;
        int salesCount = 0, returnsCount = 0;
        var bestSelling = new List<BestSellingItem>();
        var recentSales = new List<SaleInvoice>();

        if (effectiveMode == "session")
        {
            if (activeCashSession != null)
            {
                long sid = activeCashSession.Id;
                string openedAt = activeCashSession.OpenedAt;

                using (var c = conn.CreateCommand())
                {
                    c.CommandText = "SELECT COALESCE(SUM(total_cents),0), COUNT(*) FROM sales WHERE cash_session_id = @sid;";
                    c.Parameters.AddWithValue("@sid", sid);
                    using var r = c.ExecuteReader();
                    if (r.Read()) { totalSales = r.GetInt64(0); salesCount = r.GetInt32(1); }
                }
                using (var c = conn.CreateCommand())
                {
                    c.CommandText = "SELECT COALESCE(SUM(total_cents),0), COUNT(*) FROM return_invoices WHERE cash_session_id = @sid;";
                    c.Parameters.AddWithValue("@sid", sid);
                    using var r = c.ExecuteReader();
                    if (r.Read()) { totalReturns = r.GetInt64(0); returnsCount = r.GetInt32(1); }
                }
                using (var c = conn.CreateCommand())
                {
                    c.CommandText = "SELECT COALESCE(SUM(ROUND(si.base_units_deducted * si.unit_cost_cents_snapshot)),0) FROM sale_items si JOIN sales s ON s.id = si.sale_id WHERE s.cash_session_id = @sid;";
                    c.Parameters.AddWithValue("@sid", sid);
                    cogsSales = Convert.ToInt64(c.ExecuteScalar());
                }
                using (var c = conn.CreateCommand())
                {
                    c.CommandText = "SELECT COALESCE(SUM(ROUND(ri.qty * COALESCE(p.purchase_price_cents,0))),0) FROM return_items ri JOIN return_invoices r ON r.id = ri.return_invoice_id LEFT JOIN products p ON p.id = ri.product_id WHERE ri.condition = 'sellable' AND r.cash_session_id = @sid;";
                    c.Parameters.AddWithValue("@sid", sid);
                    cogsReturns = Convert.ToInt64(c.ExecuteScalar());
                }
                using (var c = conn.CreateCommand())
                {
                    c.CommandText = "SELECT COALESCE(SUM(total_cents),0) FROM purchase_invoices WHERE datetime(created_at) >= datetime(@oa);";
                    c.Parameters.AddWithValue("@oa", openedAt);
                    totalPurchases = Convert.ToInt64(c.ExecuteScalar());
                }
                using (var c = conn.CreateCommand())
                {
                    c.CommandText = "SELECT COALESCE(SUM(amount_cents),0) FROM supplier_payments WHERE cash_session_id = @sid OR (cash_session_id IS NULL AND datetime(created_at) >= datetime(@oa));";
                    c.Parameters.AddWithValue("@sid", sid);
                    c.Parameters.AddWithValue("@oa", openedAt);
                    paidPurchases = Convert.ToInt64(c.ExecuteScalar());
                }
                using (var c = conn.CreateCommand())
                {
                    c.CommandText = "SELECT COALESCE(SUM(amount_cents),0) FROM expenses WHERE supplier_payment_id IS NULL AND (cash_session_id = @sid OR (cash_session_id IS NULL AND datetime(created_at) >= datetime(@oa)));";
                    c.Parameters.AddWithValue("@sid", sid);
                    c.Parameters.AddWithValue("@oa", openedAt);
                    totalExpenses = Convert.ToInt64(c.ExecuteScalar());
                }
                using (var c = conn.CreateCommand())
                {
                    c.CommandText = @"
SELECT COALESCE(si.product_id, -MIN(si.id)), MAX(si.product_name_snapshot),
       COALESCE(p.name_fr, MAX(si.product_name_snapshot)), COALESCE(p.name_ar, MAX(si.product_name_snapshot)),
       SUM(si.base_units_deducted), SUM(si.line_total_cents) as rev
FROM sale_items si JOIN sales s ON s.id = si.sale_id LEFT JOIN products p ON p.id = si.product_id
WHERE s.cash_session_id = @sid
GROUP BY COALESCE(CAST(si.product_id AS TEXT), 'deleted:' || si.product_name_snapshot)
ORDER BY rev DESC LIMIT 8;";
                    c.Parameters.AddWithValue("@sid", sid);
                    using var r = c.ExecuteReader();
                    while (r.Read()) bestSelling.Add(new BestSellingItem { ProductId = r.GetInt64(0), ProductName = r.GetString(1), NameFr = r.GetString(2), NameAr = r.GetString(3), TotalUnits = r.GetDouble(4), TotalRevenueCents = r.GetInt64(5) });
                }
                using (var c = conn.CreateCommand())
                {
                    c.CommandText = "SELECT id, invoice_number, user_id, cashier_name_snapshot, cash_session_id, total_cents, amount_received_cents, change_cents, payment_method, created_at FROM sales WHERE cash_session_id = @sid ORDER BY id DESC LIMIT 10;";
                    c.Parameters.AddWithValue("@sid", sid);
                    using var r = c.ExecuteReader();
                    while (r.Read()) recentSales.Add(new SaleInvoice { Id = r.GetInt64(0), InvoiceNumber = r.GetString(1), UserId = r.GetInt64(2), CashierNameSnapshot = r.GetString(3), CashSessionId = r.IsDBNull(4) ? null : r.GetInt64(4), TotalCents = r.GetInt64(5), AmountReceivedCents = r.GetInt64(6), ChangeCents = r.GetInt64(7), PaymentMethod = r.GetString(8), CreatedAt = r.GetString(9) });
                }
            }
        }
        else
        {
            using (var c = conn.CreateCommand())
            {
                c.CommandText = "SELECT COALESCE(SUM(total_cents),0), COUNT(*) FROM sales WHERE datetime(created_at) >= datetime(@st) AND datetime(created_at) <= datetime(@en);";
                c.Parameters.AddWithValue("@st", startTs); c.Parameters.AddWithValue("@en", endTs);
                using var r = c.ExecuteReader();
                if (r.Read()) { totalSales = r.GetInt64(0); salesCount = r.GetInt32(1); }
            }
            using (var c = conn.CreateCommand())
            {
                c.CommandText = "SELECT COALESCE(SUM(total_cents),0), COUNT(*) FROM return_invoices WHERE datetime(created_at) >= datetime(@st) AND datetime(created_at) <= datetime(@en);";
                c.Parameters.AddWithValue("@st", startTs); c.Parameters.AddWithValue("@en", endTs);
                using var r = c.ExecuteReader();
                if (r.Read()) { totalReturns = r.GetInt64(0); returnsCount = r.GetInt32(1); }
            }
            using (var c = conn.CreateCommand())
            {
                c.CommandText = "SELECT COALESCE(SUM(ROUND(si.base_units_deducted * si.unit_cost_cents_snapshot)),0) FROM sale_items si JOIN sales s ON s.id = si.sale_id WHERE datetime(s.created_at) >= datetime(@st) AND datetime(s.created_at) <= datetime(@en);";
                c.Parameters.AddWithValue("@st", startTs); c.Parameters.AddWithValue("@en", endTs);
                cogsSales = Convert.ToInt64(c.ExecuteScalar());
            }
            using (var c = conn.CreateCommand())
            {
                c.CommandText = "SELECT COALESCE(SUM(ROUND(ri.qty * COALESCE(p.purchase_price_cents,0))),0) FROM return_items ri JOIN return_invoices r ON r.id = ri.return_invoice_id LEFT JOIN products p ON p.id = ri.product_id WHERE ri.condition = 'sellable' AND datetime(r.created_at) >= datetime(@st) AND datetime(r.created_at) <= datetime(@en);";
                c.Parameters.AddWithValue("@st", startTs); c.Parameters.AddWithValue("@en", endTs);
                cogsReturns = Convert.ToInt64(c.ExecuteScalar());
            }
            using (var c = conn.CreateCommand())
            {
                c.CommandText = "SELECT COALESCE(SUM(total_cents),0) FROM purchase_invoices WHERE invoice_date >= @s AND invoice_date <= @e;";
                c.Parameters.AddWithValue("@s", start); c.Parameters.AddWithValue("@e", end);
                totalPurchases = Convert.ToInt64(c.ExecuteScalar());
            }
            using (var c = conn.CreateCommand())
            {
                c.CommandText = "SELECT COALESCE(SUM(amount_cents),0) FROM supplier_payments WHERE payment_date >= @s AND payment_date <= @e;";
                c.Parameters.AddWithValue("@s", start); c.Parameters.AddWithValue("@e", end);
                paidPurchases = Convert.ToInt64(c.ExecuteScalar());
            }
            using (var c = conn.CreateCommand())
            {
                c.CommandText = "SELECT COALESCE(SUM(amount_cents),0) FROM expenses WHERE supplier_payment_id IS NULL AND expense_date >= @s AND expense_date <= @e;";
                c.Parameters.AddWithValue("@s", start); c.Parameters.AddWithValue("@e", end);
                totalExpenses = Convert.ToInt64(c.ExecuteScalar());
            }
            using (var c = conn.CreateCommand())
            {
                c.CommandText = @"
SELECT COALESCE(si.product_id, -MIN(si.id)), MAX(si.product_name_snapshot),
       COALESCE(p.name_fr, MAX(si.product_name_snapshot)), COALESCE(p.name_ar, MAX(si.product_name_snapshot)),
       SUM(si.base_units_deducted), SUM(si.line_total_cents) as rev
FROM sale_items si JOIN sales s ON s.id = si.sale_id LEFT JOIN products p ON p.id = si.product_id
WHERE datetime(s.created_at) >= datetime(@st) AND datetime(s.created_at) <= datetime(@en)
GROUP BY COALESCE(CAST(si.product_id AS TEXT), 'deleted:' || si.product_name_snapshot)
ORDER BY rev DESC LIMIT 8;";
                c.Parameters.AddWithValue("@st", startTs); c.Parameters.AddWithValue("@en", endTs);
                using var r = c.ExecuteReader();
                while (r.Read()) bestSelling.Add(new BestSellingItem { ProductId = r.GetInt64(0), ProductName = r.GetString(1), NameFr = r.GetString(2), NameAr = r.GetString(3), TotalUnits = r.GetDouble(4), TotalRevenueCents = r.GetInt64(5) });
            }
            using (var c = conn.CreateCommand())
            {
                c.CommandText = "SELECT id, invoice_number, user_id, cashier_name_snapshot, cash_session_id, total_cents, amount_received_cents, change_cents, payment_method, created_at FROM sales WHERE datetime(created_at) >= datetime(@st) AND datetime(created_at) <= datetime(@en) ORDER BY id DESC LIMIT 10;";
                c.Parameters.AddWithValue("@st", startTs); c.Parameters.AddWithValue("@en", endTs);
                using var r = c.ExecuteReader();
                while (r.Read()) recentSales.Add(new SaleInvoice { Id = r.GetInt64(0), InvoiceNumber = r.GetString(1), UserId = r.GetInt64(2), CashierNameSnapshot = r.GetString(3), CashSessionId = r.IsDBNull(4) ? null : r.GetInt64(4), TotalCents = r.GetInt64(5), AmountReceivedCents = r.GetInt64(6), ChangeCents = r.GetInt64(7), PaymentMethod = r.GetString(8), CreatedAt = r.GetString(9) });
            }
        }

        long netSales = totalSales - totalReturns;
        long netCogs = Math.Max(0, cogsSales - cogsReturns);
        long grossProfit = netSales - netCogs;

        int totalProducts = 0, outOfStockCount = 0, lowStockCount = 0;
        using (var c = conn.CreateCommand())
        {
            c.CommandText = @"
SELECT COUNT(*),
       COALESCE(SUM(CASE WHEN stock_qty <= 0 THEN 1 ELSE 0 END), 0),
       COALESCE(SUM(CASE WHEN stock_qty > 0 AND stock_qty <= min_stock_qty THEN 1 ELSE 0 END), 0)
FROM products WHERE is_active = 1;";
            using var r = c.ExecuteReader();
            if (r.Read()) { totalProducts = r.GetInt32(0); outOfStockCount = r.GetInt32(1); lowStockCount = r.GetInt32(2); }
        }

        var lowStockList = new List<LowStockAlertItem>();
        using (var c = conn.CreateCommand())
        {
            c.CommandText = "SELECT id, name_fr, name_ar, stock_qty, min_stock_qty FROM products WHERE is_active = 1 AND stock_qty <= min_stock_qty ORDER BY stock_qty ASC LIMIT 12;";
            using var r = c.ExecuteReader();
            while (r.Read()) lowStockList.Add(new LowStockAlertItem { Id = r.GetInt64(0), NameFr = r.GetString(1), NameAr = r.GetString(2), StockQty = r.GetDouble(3), MinStockQty = r.GetDouble(4) });
        }

        var expiringList = new List<ExpiringAlertItem>();
        using (var c = conn.CreateCommand())
        {
            c.CommandText = "SELECT id, name_fr, name_ar, expiration_date, stock_qty FROM products WHERE is_active = 1 AND expiration_date IS NOT NULL AND expiration_date != '' AND date(expiration_date) <= date('now', '+' || @d || ' days') ORDER BY date(expiration_date) ASC LIMIT 12;";
            c.Parameters.AddWithValue("@d", expiryDays);
            using var r = c.ExecuteReader();
            while (r.Read()) expiringList.Add(new ExpiringAlertItem { Id = r.GetInt64(0), NameFr = r.GetString(1), NameAr = r.GetString(2), ExpirationDate = r.GetString(3), StockQty = r.GetDouble(4) });
        }

        var dailyChart = new List<DailySalesPoint>();
        using (var c = conn.CreateCommand())
        {
            c.CommandText = "SELECT substr(created_at, 1, 10) as day, SUM(total_cents), COUNT(*) FROM sales WHERE date(created_at) >= date('now', '-13 days') GROUP BY substr(created_at, 1, 10) ORDER BY day ASC;";
            using var r = c.ExecuteReader();
            while (r.Read()) dailyChart.Add(new DailySalesPoint { Day = r.GetString(0), SalesCents = r.GetInt64(1), InvoiceCount = r.GetInt32(2) });
        }

        var monthlyChart = new List<MonthlySalesPoint>();
        using (var c = conn.CreateCommand())
        {
            c.CommandText = "SELECT substr(created_at, 1, 7) as month, SUM(total_cents) FROM sales WHERE date(created_at) >= date('now', '-11 months') GROUP BY substr(created_at, 1, 7) ORDER BY month ASC;";
            using var r = c.ExecuteReader();
            while (r.Read()) monthlyChart.Add(new MonthlySalesPoint { Month = r.GetString(0), SalesCents = r.GetInt64(1) });
        }

        return new DashboardMetrics
        {
            Mode = effectiveMode,
            RangeStart = start,
            RangeEnd = end,
            Kpis = new DashboardKpis
            {
                TotalSalesCents = totalSales,
                TotalReturnsCents = totalReturns,
                NetSalesCents = netSales,
                TotalPurchaseCostCents = totalPurchases,
                PaidPurchaseCostCents = paidPurchases,
                CogsCents = netCogs,
                GrossProfitCents = grossProfit,
                TotalExpensesCents = totalExpenses,
                SalesCount = salesCount,
                ReturnsCount = returnsCount,
                TotalProducts = totalProducts,
                LowStockCount = lowStockCount,
                OutOfStockCount = outOfStockCount,
                ExpiringCount = expiringList.Count,
            },
            LowStockProducts = lowStockList,
            ExpiringProducts = expiringList,
            BestSelling = bestSelling,
            RecentSales = recentSales,
            DailyChart = dailyChart,
            MonthlyChart = monthlyChart,
            ActiveCashSession = activeCashSession,
        };
    }

    public ReportsBundle GetReports(string? startDate = null, string? endDate = null, long? categoryId = null, long? productId = null, long? supplierId = null, long? userId = null)
    {
        string start = string.IsNullOrWhiteSpace(startDate) ? "2000-01-01" : startDate;
        string end = string.IsNullOrWhiteSpace(endDate) ? "2099-12-31" : endDate;
        string startTs = $"{start} 00:00:00";
        string endTs = $"{end} 23:59:59";

        lock (_sync)
        {
            var bundle = new ReportsBundle
            {
                Summary = GetDashboardMetricsCore(_db, start, end, "range").Kpis
            };

            var prodClauses = new List<string> { "datetime(s.created_at) >= datetime(@st)", "datetime(s.created_at) <= datetime(@en)" };
            if (categoryId.HasValue) prodClauses.Add("p.category_id = @cid");
            if (productId.HasValue) prodClauses.Add("si.product_id = @pid");
            if (userId.HasValue) prodClauses.Add("s.user_id = @uid");
            string prodWhere = string.Join(" AND ", prodClauses);

            void BindProdParams(SqliteCommand cmd)
            {
                cmd.Parameters.AddWithValue("@st", startTs);
                cmd.Parameters.AddWithValue("@en", endTs);
                if (categoryId.HasValue) cmd.Parameters.AddWithValue("@cid", categoryId.Value);
                if (productId.HasValue) cmd.Parameters.AddWithValue("@pid", productId.Value);
                if (userId.HasValue) cmd.Parameters.AddWithValue("@uid", userId.Value);
            }

            using (var c = _db.CreateCommand())
            {
                c.CommandText = $@"
SELECT COALESCE(si.product_id, -MIN(si.id)), COALESCE(p.name_fr, MAX(si.product_name_snapshot)),
       COALESCE(p.name_ar, MAX(si.product_name_snapshot)), c.name_fr, c.name_ar,
       SUM(si.base_units_deducted), SUM(si.line_total_cents) as rev,
       SUM(ROUND(si.base_units_deducted * si.unit_cost_cents_snapshot)) as cogs,
       SUM(si.line_total_cents) - SUM(ROUND(si.base_units_deducted * si.unit_cost_cents_snapshot)) as prof
FROM sale_items si JOIN sales s ON s.id = si.sale_id LEFT JOIN products p ON p.id = si.product_id LEFT JOIN categories c ON c.id = p.category_id
WHERE {prodWhere}
GROUP BY COALESCE(CAST(si.product_id AS TEXT), 'deleted:' || si.product_name_snapshot)
ORDER BY rev DESC;";
                BindProdParams(c);
                using var r = c.ExecuteReader();
                while (r.Read()) bundle.SalesByProduct.Add(new SalesByProductRow
                {
                    ProductId = r.GetInt64(0), NameFr = r.GetString(1), NameAr = r.GetString(2),
                    CategoryFr = r.IsDBNull(3) ? null : r.GetString(3), CategoryAr = r.IsDBNull(4) ? null : r.GetString(4),
                    UnitsSold = r.GetDouble(5), RevenueCents = r.GetInt64(6), CogsCents = r.GetInt64(7), ProfitCents = r.GetInt64(8),
                });
            }

            using (var c = _db.CreateCommand())
            {
                c.CommandText = $@"
SELECT COALESCE(c.id, 0), COALESCE(c.name_fr, 'Sans catégorie'), COALESCE(c.name_ar, 'بدون فئة'),
       SUM(si.base_units_deducted), SUM(si.line_total_cents) as rev
FROM sale_items si JOIN sales s ON s.id = si.sale_id LEFT JOIN products p ON p.id = si.product_id LEFT JOIN categories c ON c.id = p.category_id
WHERE {prodWhere}
GROUP BY COALESCE(c.id, 0)
ORDER BY rev DESC;";
                BindProdParams(c);
                using var r = c.ExecuteReader();
                while (r.Read()) bundle.SalesByCategory.Add(new SalesByCategoryRow
                {
                    CategoryId = r.GetInt64(0), CategoryFr = r.GetString(1), CategoryAr = r.GetString(2),
                    UnitsSold = r.GetDouble(3), RevenueCents = r.GetInt64(4),
                });
            }

            using (var c = _db.CreateCommand())
            {
                c.CommandText = $@"
SELECT s.user_id, s.cashier_name_snapshot, COUNT(*), SUM(s.total_cents) as rev
FROM sales s
WHERE datetime(s.created_at) >= datetime(@st) AND datetime(s.created_at) <= datetime(@en) {(userId.HasValue ? "AND s.user_id = @uid" : "")}
GROUP BY s.user_id ORDER BY rev DESC;";
                c.Parameters.AddWithValue("@st", startTs);
                c.Parameters.AddWithValue("@en", endTs);
                if (userId.HasValue) c.Parameters.AddWithValue("@uid", userId.Value);
                using var r = c.ExecuteReader();
                while (r.Read()) bundle.SalesByCashier.Add(new SalesByCashierRow { UserId = r.GetInt64(0), CashierName = r.GetString(1), InvoiceCount = r.GetInt32(2), RevenueCents = r.GetInt64(3) });
            }

            using (var c = _db.CreateCommand())
            {
                c.CommandText = @"
SELECT id, name_fr, name_ar, stock_qty, damaged_qty, min_stock_qty, purchase_price_cents, unit_selling_price_cents, expiration_date,
       ROUND(stock_qty * purchase_price_cents) as cv, ROUND(stock_qty * unit_selling_price_cents)
FROM products WHERE is_active = 1 ORDER BY cv DESC;";
                using var r = c.ExecuteReader();
                while (r.Read()) bundle.InventoryValuation.Add(new InventoryValuationRow
                {
                    Id = r.GetInt64(0), NameFr = r.GetString(1), NameAr = r.GetString(2),
                    StockQty = r.GetDouble(3), DamagedQty = r.GetDouble(4), MinStockQty = r.GetDouble(5),
                    PurchasePriceCents = r.GetInt64(6), UnitSellingPriceCents = r.GetInt64(7),
                    ExpirationDate = r.IsDBNull(8) ? null : r.GetString(8),
                    CostValueCents = r.GetInt64(9), RetailValueCents = r.GetInt64(10),
                });
            }

            using (var c = _db.CreateCommand())
            {
                c.CommandText = $@"
SELECT pi.id, pi.invoice_number, pi.invoice_date, pi.supplier_ref, s.name, pi.total_cents, pi.paid_cents, pi.remaining_cents, pi.status
FROM purchase_invoices pi JOIN suppliers s ON s.id = pi.supplier_id
WHERE pi.invoice_date >= @s AND pi.invoice_date <= @e {(supplierId.HasValue ? "AND pi.supplier_id = @sup" : "")}
ORDER BY pi.invoice_date DESC, pi.id DESC;";
                c.Parameters.AddWithValue("@s", start); c.Parameters.AddWithValue("@e", end);
                if (supplierId.HasValue) c.Parameters.AddWithValue("@sup", supplierId.Value);
                using var r = c.ExecuteReader();
                while (r.Read()) bundle.PurchasesReport.Add(new PurchaseInvoice
                {
                    Id = r.GetInt64(0), InvoiceNumber = r.GetString(1), InvoiceDate = r.GetString(2),
                    SupplierRef = r.IsDBNull(3) ? null : r.GetString(3), SupplierName = r.GetString(4),
                    TotalCents = r.GetInt64(5), PaidCents = r.GetInt64(6), RemainingCents = r.GetInt64(7), Status = r.GetString(8),
                });
            }

            using (var c = _db.CreateCommand())
            {
                c.CommandText = "SELECT id, name, phone, opening_balance_cents, current_balance_cents FROM suppliers ORDER BY current_balance_cents DESC;";
                using var r = c.ExecuteReader();
                while (r.Read()) bundle.SupplierBalances.Add(new Supplier
                {
                    Id = r.GetInt64(0), Name = r.GetString(1), Phone = r.IsDBNull(2) ? null : r.GetString(2),
                    OpeningBalanceCents = r.GetInt64(3), CurrentBalanceCents = r.GetInt64(4),
                });
            }

            // Enriched Cash Sessions
            var salesCountMap = new Dictionary<long, int>();
            var salesCogsMap = new Dictionary<long, long>();
            var retCountMap = new Dictionary<long, int>();
            var retCogsMap = new Dictionary<long, long>();
            var expCountMap = new Dictionary<long, int>();

            void FillIntMap(string sql, Dictionary<long, int> map)
            {
                using var cmd = _db.CreateCommand(); cmd.CommandText = sql;
                using var r = cmd.ExecuteReader();
                while (r.Read()) map[r.GetInt64(0)] = r.GetInt32(1);
            }
            void FillLongMap(string sql, Dictionary<long, long> map)
            {
                using var cmd = _db.CreateCommand(); cmd.CommandText = sql;
                using var r = cmd.ExecuteReader();
                while (r.Read()) map[r.GetInt64(0)] = r.GetInt64(1);
            }

            FillIntMap("SELECT cash_session_id, COUNT(*) FROM sales WHERE cash_session_id IS NOT NULL GROUP BY cash_session_id;", salesCountMap);
            FillLongMap("SELECT s.cash_session_id, COALESCE(SUM(ROUND(si.base_units_deducted * si.unit_cost_cents_snapshot)),0) FROM sale_items si JOIN sales s ON s.id = si.sale_id WHERE s.cash_session_id IS NOT NULL GROUP BY s.cash_session_id;", salesCogsMap);
            FillIntMap("SELECT cash_session_id, COUNT(*) FROM return_invoices WHERE cash_session_id IS NOT NULL GROUP BY cash_session_id;", retCountMap);
            FillLongMap("SELECT r.cash_session_id, COALESCE(SUM(ROUND(ri.qty * COALESCE(p.purchase_price_cents,0))),0) FROM return_items ri JOIN return_invoices r ON r.id = ri.return_invoice_id LEFT JOIN products p ON p.id = ri.product_id WHERE ri.condition = 'sellable' AND r.cash_session_id IS NOT NULL GROUP BY r.cash_session_id;", retCogsMap);
            FillIntMap("SELECT cash_session_id, COUNT(*) FROM expenses WHERE cash_session_id IS NOT NULL AND supplier_payment_id IS NULL GROUP BY cash_session_id;", expCountMap);

            using (var c = _db.CreateCommand())
            {
                c.CommandText = $@"
SELECT {CashSessionSelectCols} FROM cash_sessions
WHERE (datetime(opened_at) >= datetime(@st) AND datetime(opened_at) <= datetime(@en))
   OR (closed_at IS NOT NULL AND datetime(closed_at) >= datetime(@st) AND datetime(closed_at) <= datetime(@en))
ORDER BY id DESC;";
                c.Parameters.AddWithValue("@st", startTs); c.Parameters.AddWithValue("@en", endTs);
                using var r = c.ExecuteReader();
                while (r.Read())
                {
                    var cs = ReadCashSession(r);
                    long expCash = cs.Status == "open" ? ComputeExpectedCash(cs) : cs.ExpectedCashCents;
                    long netSales = cs.CashSalesCents - cs.CashReturnsCents;
                    long cogs = Math.Max(0, salesCogsMap.GetValueOrDefault(cs.Id) - retCogsMap.GetValueOrDefault(cs.Id));
                    bundle.CashSessions.Add(new CashSessionReport
                    {
                        Id = cs.Id, UserId = cs.UserId, UserNameSnapshot = cs.UserNameSnapshot,
                        OpenedAt = cs.OpenedAt, ClosedAt = cs.ClosedAt,
                        OpeningCashCents = cs.OpeningCashCents, OpeningFloatCents = cs.OpeningFloatCents,
                        CashSalesCents = cs.CashSalesCents, CashReturnsCents = cs.CashReturnsCents,
                        CashExpensesCents = cs.CashExpensesCents, SupplierPaymentsCents = cs.SupplierPaymentsCents,
                        ExpectedCashCents = expCash, ActualCashCents = cs.ActualCashCents,
                        DifferenceCents = cs.DifferenceCents, Status = cs.Status, Notes = cs.Notes,
                        SalesCount = salesCountMap.GetValueOrDefault(cs.Id),
                        ReturnsCount = retCountMap.GetValueOrDefault(cs.Id),
                        ExpensesCount = expCountMap.GetValueOrDefault(cs.Id),
                        NetSalesCents = netSales, CogsCents = cogs, GrossProfitCents = netSales - cogs,
                    });
                }
            }

            using (var c = _db.CreateCommand())
            {
                c.CommandText = $@"
SELECT e.id, e.category, e.amount_cents, e.description, e.expense_date, u.full_name
FROM expenses e JOIN users u ON u.id = e.user_id
WHERE e.supplier_payment_id IS NULL AND e.expense_date >= @s AND e.expense_date <= @e {(userId.HasValue ? "AND e.user_id = @uid" : "")}
ORDER BY e.expense_date DESC, e.id DESC;";
                c.Parameters.AddWithValue("@s", start); c.Parameters.AddWithValue("@e", end);
                if (userId.HasValue) c.Parameters.AddWithValue("@uid", userId.Value);
                using var r = c.ExecuteReader();
                while (r.Read()) bundle.ExpensesReport.Add(new Expense
                {
                    Id = r.GetInt64(0), Category = r.GetString(1), AmountCents = r.GetInt64(2),
                    Description = r.GetString(3), ExpenseDate = r.GetString(4), UserName = r.GetString(5),
                });
            }

            using (var c = _db.CreateCommand())
            {
                c.CommandText = $@"
SELECT e.category, COUNT(*), COALESCE(SUM(e.amount_cents),0) as tot
FROM expenses e
WHERE e.supplier_payment_id IS NULL AND e.expense_date >= @s AND e.expense_date <= @e {(userId.HasValue ? "AND e.user_id = @uid" : "")}
GROUP BY e.category ORDER BY tot DESC;";
                c.Parameters.AddWithValue("@s", start); c.Parameters.AddWithValue("@e", end);
                if (userId.HasValue) c.Parameters.AddWithValue("@uid", userId.Value);
                using var r = c.ExecuteReader();
                while (r.Read()) bundle.ExpensesByCategory.Add(new ExpenseCategorySummaryRow { Category = r.GetString(0), ExpenseCount = r.GetInt32(1), TotalCents = r.GetInt64(2) });
            }

            using (var c = _db.CreateCommand())
            {
                c.CommandText = $@"
SELECT sp.id, sp.payment_date, sp.amount_cents, sp.notes, sp.purchase_invoice_id, s.name, u.full_name, pi.invoice_number
FROM supplier_payments sp JOIN suppliers s ON s.id = sp.supplier_id JOIN users u ON u.id = sp.user_id LEFT JOIN purchase_invoices pi ON pi.id = sp.purchase_invoice_id
WHERE sp.payment_date >= @s AND sp.payment_date <= @e {(supplierId.HasValue ? "AND sp.supplier_id = @sup" : "")}
ORDER BY sp.payment_date DESC, sp.id DESC;";
                c.Parameters.AddWithValue("@s", start); c.Parameters.AddWithValue("@e", end);
                if (supplierId.HasValue) c.Parameters.AddWithValue("@sup", supplierId.Value);
                using var r = c.ExecuteReader();
                while (r.Read()) bundle.SupplierPaymentsReport.Add(new SupplierPayment
                {
                    Id = r.GetInt64(0), PaymentDate = r.GetString(1), AmountCents = r.GetInt64(2),
                    Notes = r.IsDBNull(3) ? null : r.GetString(3), PurchaseInvoiceId = r.IsDBNull(4) ? null : r.GetInt64(4),
                    SupplierName = r.GetString(5), UserName = r.GetString(6), InvoiceNumber = r.IsDBNull(7) ? null : r.GetString(7),
                });
            }

            return bundle;
        }
    }

    // =========================================================================
    // AUDIT LOGS & BACKUP / RESTORE
    // =========================================================================

    public List<AuditLog> ListAuditLogs(int limit = 200)
    {
        lock (_sync)
        {
            var list = new List<AuditLog>();
            using var cmd = _db.CreateCommand();
            cmd.CommandText = "SELECT id, user_id, username_snapshot, action, entity_type, entity_id, details_json, created_at FROM audit_logs ORDER BY id DESC LIMIT @lim;";
            cmd.Parameters.AddWithValue("@lim", limit);
            using var r = cmd.ExecuteReader();
            while (r.Read())
            {
                list.Add(new AuditLog
                {
                    Id = r.GetInt64(0),
                    UserId = r.IsDBNull(1) ? null : r.GetInt64(1),
                    UsernameSnapshot = r.GetString(2),
                    Action = r.GetString(3),
                    EntityType = r.GetString(4),
                    EntityId = r.IsDBNull(5) ? null : r.GetString(5),
                    DetailsJson = r.IsDBNull(6) ? null : r.GetString(6),
                    CreatedAt = r.GetString(7),
                });
            }
            return list;
        }
    }

    public List<BackupEntry> ListBackups()
    {
        lock (_sync)
        {
            var list = new List<BackupEntry>();
            using var cmd = _db.CreateCommand();
            cmd.CommandText = "SELECT id, filename, file_path, size_bytes, created_by, status, created_at FROM backup_history ORDER BY id DESC LIMIT 100;";
            using var r = cmd.ExecuteReader();
            while (r.Read())
            {
                list.Add(new BackupEntry
                {
                    Id = r.GetInt64(0),
                    Filename = r.GetString(1),
                    FilePath = r.GetString(2),
                    SizeBytes = r.GetInt64(3),
                    CreatedBy = r.GetString(4),
                    Status = r.GetString(5),
                    CreatedAt = r.GetString(6),
                });
            }
            return list;
        }
    }

    public BackupEntry CreateDatabaseBackup(User actor, string label = "manual")
    {
        lock (_sync)
        {
            return CreateDatabaseBackupCore(actor, label);
        }
    }

    private BackupEntry CreateDatabaseBackupCore(User actor, string label)
    {
        Directory.CreateDirectory(BackupDir);
        string ts = DateTime.UtcNow.ToString("yyyy-MM-ddTHH-mm-ss-fffZ");
        string filename = $"omnipos_{label}_{ts}.db";
        string targetPath = SecurityHelper.ResolveSafeBackupPath(BackupDir, filename);

        string escapedPath = targetPath.Replace("'", "''");
        DatabaseInitializer.ExecuteNonQuery(_db, $"VACUUM INTO '{escapedPath}';");

        using (var checkConn = new SqliteConnection($"Data Source={targetPath};Mode=ReadOnly;Pooling=False"))
        {
            checkConn.Open();
            if (!DatabaseInitializer.VerifyDatabaseIntegrity(checkConn))
            {
                checkConn.Close();
                File.Delete(targetPath);
                throw new AppException(500, "Backup integrity verification failed");
            }
        }

        long size = new FileInfo(targetPath).Length;
        using (var ins = _db.CreateCommand())
        {
            ins.CommandText = "INSERT INTO backup_history (filename, file_path, size_bytes, created_by, status) VALUES (@fn, @fp, @sz, @cb, 'verified');";
            ins.Parameters.AddWithValue("@fn", filename);
            ins.Parameters.AddWithValue("@fp", targetPath);
            ins.Parameters.AddWithValue("@sz", size);
            ins.Parameters.AddWithValue("@cb", actor.Username);
            ins.ExecuteNonQuery();
        }

        long id = GetLastInsertId(_db);
        LogAudit(_db, null, actor.Id, actor.Username, "CREATE_BACKUP", "backup", id.ToString(), new { filename, size });
        return new BackupEntry
        {
            Id = id, Filename = filename, FilePath = targetPath, SizeBytes = size,
            CreatedBy = actor.Username, Status = "verified", CreatedAt = DateTime.UtcNow.ToString("yyyy-MM-dd HH:mm:ss"),
        };
    }

    public string RestoreDatabaseFromBackup(string filename, User actor)
    {
        string targetBackup = SecurityHelper.ResolveSafeBackupPath(BackupDir, filename);
        if (!File.Exists(targetBackup)) throw new AppException(404, "Backup file not found");

        using (var checkConn = new SqliteConnection($"Data Source={targetBackup};Mode=ReadOnly;Pooling=False"))
        {
            checkConn.Open();
            if (!DatabaseInitializer.VerifyDatabaseIntegrity(checkConn))
                throw new AppException(400, "Selected backup file failed integrity verification");
        }

        lock (_sync)
        {
            CreateDatabaseBackupCore(actor, "pre_restore");
            _db.Close();
            _db.Dispose();
            SqliteConnection.ClearAllPools();

            File.Copy(targetBackup, DbPath, overwrite: true);
            foreach (var suffix in new[] { "-wal", "-shm" })
            {
                string sidecar = DbPath + suffix;
                if (File.Exists(sidecar)) File.Delete(sidecar);
            }

            _db = DatabaseInitializer.CreateConnection(DbPath);
            LogAudit(_db, null, actor.Id, actor.Username, "RESTORE_BACKUP", "backup", filename, new { restored_from = filename });
            return filename;
        }
    }

    public string ImportDatabaseFromFile(string sourceFilePath, User actor)
    {
        if (!File.Exists(sourceFilePath)) throw new AppException(400, "Backup file does not exist");
        byte[] header = new byte[16];
        using (var fs = File.OpenRead(sourceFilePath))
        {
            if (fs.Length < 100 || fs.Read(header, 0, 16) < 16)
                throw new AppException(400, "Backup file is empty or invalid");
        }
        string magic = System.Text.Encoding.ASCII.GetString(header);
        if (magic != "SQLite format 3\0")
            throw new AppException(400, "Invalid SQLite database file");

        Directory.CreateDirectory(BackupDir);
        string ts = DateTime.UtcNow.ToString("yyyy-MM-ddTHH-mm-ss-fffZ");
        string storedName = $"omnipos_imported_{ts}.db";
        string storedPath = SecurityHelper.ResolveSafeBackupPath(BackupDir, storedName);

        File.Copy(sourceFilePath, storedPath, overwrite: true);
        try
        {
            using var verifyConn = new SqliteConnection($"Data Source={storedPath};Mode=ReadOnly;Pooling=False");
            verifyConn.Open();
            if (!DatabaseInitializer.VerifyDatabaseIntegrity(verifyConn))
                throw new AppException(400, "Selected backup file failed integrity verification");

            using var tblCmd = verifyConn.CreateCommand();
            tblCmd.CommandText = "SELECT COUNT(*) FROM sqlite_master WHERE type = 'table' AND name IN ('users', 'products', 'sales', 'application_settings');";
            if (Convert.ToInt32(tblCmd.ExecuteScalar()) < 4)
                throw new AppException(400, "File is not a valid OmniPOS database backup");
        }
        catch
        {
            if (File.Exists(storedPath)) File.Delete(storedPath);
            throw;
        }

        lock (_sync)
        {
            CreateDatabaseBackupCore(actor, "pre_restore");
            _db.Close();
            _db.Dispose();
            SqliteConnection.ClearAllPools();

            File.Copy(storedPath, DbPath, overwrite: true);
            foreach (var suffix in new[] { "-wal", "-shm" })
            {
                string sidecar = DbPath + suffix;
                if (File.Exists(sidecar)) File.Delete(sidecar);
            }

            _db = DatabaseInitializer.CreateConnection(DbPath);
            long size = new FileInfo(storedPath).Length;
            using (var ins = _db.CreateCommand())
            {
                ins.CommandText = "INSERT INTO backup_history (filename, file_path, size_bytes, created_by, status) VALUES (@fn, @fp, @sz, @cb, 'verified');";
                ins.Parameters.AddWithValue("@fn", storedName);
                ins.Parameters.AddWithValue("@fp", storedPath);
                ins.Parameters.AddWithValue("@sz", size);
                ins.Parameters.AddWithValue("@cb", actor.Username);
                ins.ExecuteNonQuery();
            }
            LogAudit(_db, null, actor.Id, actor.Username, "IMPORT_BACKUP", "backup", storedName, new { original = Path.GetFileName(sourceFilePath), size });
            return storedName;
        }
    }

    public void CheckAutoBackup()
    {
        lock (_sync)
        {
            var settings = GetSettingsCore(_db);
            if (settings.AutoBackupEnabled != "true") return;
            int hours = int.TryParse(settings.AutoBackupIntervalHours, out int h) && h >= 1 ? h : 24;

            using var cmd = _db.CreateCommand();
            cmd.CommandText = "SELECT created_at FROM backup_history ORDER BY id DESC LIMIT 1;";
            string? lastStr = cmd.ExecuteScalar()?.ToString();
            DateTime lastTime = DateTime.MinValue;
            if (!string.IsNullOrEmpty(lastStr) && DateTime.TryParse(lastStr + "Z", out var parsed))
            {
                lastTime = parsed.ToUniversalTime();
            }
            if ((DateTime.UtcNow - lastTime).TotalHours >= hours)
            {
                CreateDatabaseBackupCore(new User { Id = 0, Username = "system", FullName = "AutoBackup", Role = UserRole.Admin }, "auto");
            }
        }
    }
}
