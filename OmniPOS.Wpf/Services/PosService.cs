using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text.Json;
using Microsoft.Data.Sqlite;
using OmniPOS.Wpf.Core;
using OmniPOS.Wpf.Data;
using OmniPOS.Wpf.Models;

namespace OmniPOS.Wpf.Services;

public sealed class AppException : Exception
{
    public int StatusCode { get; }
    public string Code { get; }

    public AppException(int statusCode, string message, string code = "BAD_REQUEST")
        : base(message)
    {
        StatusCode = statusCode;
        Code = code;
    }
}

public sealed partial class PosService : IDisposable
{
    private readonly object _sync = new();
    private SqliteConnection _db;
    public string DbPath { get; }
    public string BackupDir { get; }

    public PosService(string dbPath, string backupDir)
    {
        DbPath = dbPath;
        BackupDir = backupDir;
        _db = DatabaseInitializer.CreateConnection(dbPath);
    }

    public void Dispose()
    {
        lock (_sync)
        {
            _db.Dispose();
        }
    }

    // =========================================================================
    // HELPERS
    // =========================================================================

    private static string FormatDateTag(string? dateStr = null)
    {
        string d = !string.IsNullOrEmpty(dateStr) && dateStr.Length >= 10
            ? dateStr[..10]
            : FormatHelper.TodayIso();
        return d.Replace("-", "");
    }

    private static string NextSequenceNumber(SqliteConnection conn, SqliteTransaction tx, string table, string col, string prefix)
    {
        string tag = FormatDateTag();
        string pattern = $"{prefix}-{tag}-%";
        using var cmd = conn.CreateCommand();
        cmd.Transaction = tx;
        cmd.CommandText = $"SELECT {col} FROM {table} WHERE {col} LIKE @p ORDER BY id DESC LIMIT 1;";
        cmd.Parameters.AddWithValue("@p", pattern);
        string? val = cmd.ExecuteScalar()?.ToString();

        int seq = 1;
        if (!string.IsNullOrEmpty(val))
        {
            var parts = val.Split('-');
            if (int.TryParse(parts[^1], out int lastNum)) seq = lastNum + 1;
        }
        return $"{prefix}-{tag}-{seq:D4}";
    }

    private static long GetLastInsertId(SqliteConnection conn, SqliteTransaction? tx = null)
    {
        using var cmd = conn.CreateCommand();
        cmd.Transaction = tx;
        cmd.CommandText = "SELECT last_insert_rowid();";
        return Convert.ToInt64(cmd.ExecuteScalar());
    }

    private static void LogAudit(
        SqliteConnection conn,
        SqliteTransaction? tx,
        long? userId,
        string username,
        string action,
        string entityType,
        string? entityId,
        object? details = null)
    {
        using var cmd = conn.CreateCommand();
        cmd.Transaction = tx;
        cmd.CommandText = @"
INSERT INTO audit_logs (user_id, username_snapshot, action, entity_type, entity_id, details_json)
VALUES (@uid, @uname, @act, @et, @eid, @json);";
        cmd.Parameters.AddWithValue("@uid", (object?)userId ?? DBNull.Value);
        cmd.Parameters.AddWithValue("@uname", username);
        cmd.Parameters.AddWithValue("@act", action);
        cmd.Parameters.AddWithValue("@et", entityType);
        cmd.Parameters.AddWithValue("@eid", (object?)entityId ?? DBNull.Value);
        cmd.Parameters.AddWithValue("@json", details != null ? JsonSerializer.Serialize(details) : DBNull.Value);
        cmd.ExecuteNonQuery();
    }

    private static object DbVal(string? s) => string.IsNullOrWhiteSpace(s) ? DBNull.Value : s.Trim();
    private static object DbVal(long? v) => v.HasValue ? v.Value : DBNull.Value;

    // =========================================================================
    // SETTINGS
    // =========================================================================

    public ApplicationSettings GetSettings()
    {
        lock (_sync)
        {
            return GetSettingsCore(_db);
        }
    }

    private static ApplicationSettings GetSettingsCore(SqliteConnection conn, SqliteTransaction? tx = null)
    {
        var map = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        using var cmd = conn.CreateCommand();
        cmd.Transaction = tx;
        cmd.CommandText = "SELECT key, value FROM application_settings;";
        using var r = cmd.ExecuteReader();
        while (r.Read())
        {
            map[r.GetString(0)] = r.GetString(1);
        }

        string Get(string k, string def) => map.TryGetValue(k, out var v) ? v : def;
        return new ApplicationSettings
        {
            StoreName = Get("store_name", "OmniPOS Market"),
            StoreAddress = Get("store_address", "Alger, Algérie"),
            StorePhone = Get("store_phone", "+213 550 00 00 00"),
            StoreLogoUrl = Get("store_logo_url", ""),
            Currency = Get("currency", "DZD"),
            DefaultLanguage = Get("default_language", "ar"),
            ReceiptPaperWidth = Get("receipt_paper_width", "80mm"),
            ReceiptFooterFr = Get("receipt_footer_fr", "Merci pour votre visite ! À bientôt."),
            ReceiptFooterAr = Get("receipt_footer_ar", "شكراً لزيارتكم! نرحب بكم دائماً."),
            AllowNegativeStock = Get("allow_negative_stock", "false"),
            CostingPolicy = Get("costing_policy", "last_cost"),
            ExpiryAlertDays = Get("expiry_alert_days", "30"),
            InvoicePrefix = Get("invoice_prefix", "FAC"),
            ReturnPrefix = Get("return_prefix", "RET"),
            PurchasePrefix = Get("purchase_prefix", "ACH"),
            AutoBackupEnabled = Get("auto_backup_enabled", "true"),
            AutoBackupIntervalHours = Get("auto_backup_interval_hours", "24"),
            UpdateManifestUrl = Get("update_manifest_url", ""),
        };
    }

    public ApplicationSettings UpdateSettings(User actor, ApplicationSettings updates)
    {
        lock (_sync)
        {
            var pairs = new Dictionary<string, string>
            {
                ["store_name"] = updates.StoreName,
                ["store_address"] = updates.StoreAddress,
                ["store_phone"] = updates.StorePhone,
                ["store_logo_url"] = updates.StoreLogoUrl,
                ["currency"] = updates.Currency,
                ["default_language"] = updates.DefaultLanguage,
                ["receipt_paper_width"] = updates.ReceiptPaperWidth,
                ["receipt_footer_fr"] = updates.ReceiptFooterFr,
                ["receipt_footer_ar"] = updates.ReceiptFooterAr,
                ["allow_negative_stock"] = updates.AllowNegativeStock,
                ["costing_policy"] = updates.CostingPolicy,
                ["expiry_alert_days"] = updates.ExpiryAlertDays,
                ["invoice_prefix"] = updates.InvoicePrefix,
                ["return_prefix"] = updates.ReturnPrefix,
                ["purchase_prefix"] = updates.PurchasePrefix,
                ["auto_backup_enabled"] = updates.AutoBackupEnabled,
                ["auto_backup_interval_hours"] = updates.AutoBackupIntervalHours,
                ["update_manifest_url"] = updates.UpdateManifestUrl,
            };

            DatabaseInitializer.RunTransaction(_db, tx =>
            {
                foreach (var kv in pairs)
                {
                    using var cmd = _db.CreateCommand();
                    cmd.Transaction = tx;
                    cmd.CommandText = @"
INSERT INTO application_settings (key, value) VALUES (@k, @v)
ON CONFLICT(key) DO UPDATE SET value = excluded.value;";
                    cmd.Parameters.AddWithValue("@k", kv.Key);
                    cmd.Parameters.AddWithValue("@v", kv.Value ?? string.Empty);
                    cmd.ExecuteNonQuery();
                }
                LogAudit(_db, tx, actor.Id, actor.Username, "UPDATE_SETTINGS", "settings", "global", pairs);
            });

            return GetSettingsCore(_db);
        }
    }

    // =========================================================================
    // SETUP & AUTHENTICATION
    // =========================================================================

    public (bool NeedsSetup, string StoreName) GetSetupStatus()
    {
        lock (_sync)
        {
            using var cmd = _db.CreateCommand();
            cmd.CommandText = "SELECT COUNT(*) FROM users;";
            long cnt = Convert.ToInt64(cmd.ExecuteScalar());
            var settings = GetSettingsCore(_db);
            return (cnt == 0, string.IsNullOrWhiteSpace(settings.StoreName) ? "OmniPOS Market" : settings.StoreName);
        }
    }

    public User BootstrapAdmin(string username, string fullName, string password, string? storeName, AppLanguage defaultLang, bool seedCatalog)
    {
        string cleanUser = (username ?? string.Empty).Trim();
        string cleanFull = (fullName ?? string.Empty).Trim();
        if (cleanUser.Length < 3) throw new AppException(400, "Username must be at least 3 characters");
        if (string.IsNullOrEmpty(cleanFull)) throw new AppException(400, "Full name is required");
        if (string.IsNullOrEmpty(password) || password.Length < 6) throw new AppException(400, "Password must be at least 6 characters");

        lock (_sync)
        {
            return DatabaseInitializer.RunTransaction(_db, tx =>
            {
                using (var chk = _db.CreateCommand())
                {
                    chk.Transaction = tx;
                    chk.CommandText = "SELECT COUNT(*) FROM users;";
                    if (Convert.ToInt64(chk.ExecuteScalar()) > 0)
                        throw new AppException(409, "Store is already initialized");
                }

                string hash = SecurityHelper.HashPassword(password);
                using (var ins = _db.CreateCommand())
                {
                    ins.Transaction = tx;
                    ins.CommandText = @"
INSERT INTO users (username, full_name, password_hash, role, is_active)
VALUES (@u, @f, @h, 'admin', 1);";
                    ins.Parameters.AddWithValue("@u", cleanUser);
                    ins.Parameters.AddWithValue("@f", cleanFull);
                    ins.Parameters.AddWithValue("@h", hash);
                    ins.ExecuteNonQuery();
                }

                long userId = GetLastInsertId(_db, tx);
                var admin = GetUserByIdCore(_db, tx, userId)!;

                if (!string.IsNullOrWhiteSpace(storeName))
                {
                    using var sCmd = _db.CreateCommand();
                    sCmd.Transaction = tx;
                    sCmd.CommandText = @"
INSERT INTO application_settings (key, value) VALUES ('store_name', @v)
ON CONFLICT(key) DO UPDATE SET value = excluded.value;";
                    sCmd.Parameters.AddWithValue("@v", storeName.Trim());
                    sCmd.ExecuteNonQuery();
                }

                using (var lCmd = _db.CreateCommand())
                {
                    lCmd.Transaction = tx;
                    lCmd.CommandText = @"
INSERT INTO application_settings (key, value) VALUES ('default_language', @v)
ON CONFLICT(key) DO UPDATE SET value = excluded.value;";
                    lCmd.Parameters.AddWithValue("@v", defaultLang == AppLanguage.Ar ? "ar" : "fr");
                    lCmd.ExecuteNonQuery();
                }

                if (seedCatalog)
                {
                    SeedStarterGroceryCatalogCore(_db, tx, admin);
                }

                LogAudit(_db, tx, admin.Id, admin.Username, "BOOTSTRAP_ADMIN", "user", userId.ToString(), new { username = cleanUser, seedCatalog });
                return admin;
            });
        }
    }

    private static void SeedStarterGroceryCatalogCore(SqliteConnection conn, SqliteTransaction tx, User actor)
    {
        using (var chk = conn.CreateCommand())
        {
            chk.Transaction = tx;
            chk.CommandText = "SELECT COUNT(*) FROM categories;";
            if (Convert.ToInt64(chk.ExecuteScalar()) > 0) return;
        }

        long InsertCat(string fr, string ar)
        {
            using var cmd = conn.CreateCommand();
            cmd.Transaction = tx;
            cmd.CommandText = "INSERT INTO categories (name_fr, name_ar) VALUES (@fr, @ar);";
            cmd.Parameters.AddWithValue("@fr", fr);
            cmd.Parameters.AddWithValue("@ar", ar);
            cmd.ExecuteNonQuery();
            return GetLastInsertId(conn, tx);
        }

        long catDairy = InsertCat("Produits Laitiers", "منتجات الألبان");
        long catBeverages = InsertCat("Boissons & Eaux", "المشروبات والمياه");
        long catGrocery = InsertCat("Épicerie Sèche", "البقالة الجافة");
        long catProduce = InsertCat("Fruits & Légumes (Vrac)", "فواكه وخضروات (بالوزن)");
        long catBakery = InsertCat("Boulangerie (Sans code-barres)", "المخبوزات (بدون باركود)");

        var seedProducts = new[]
        {
            new ProductInput { NameFr = "Eau Minérale Ifri 1.5L", NameAr = "ماء معدني إفري 1.5 لتر", CategoryId = catBeverages, UnitBarcode = "6130000100011", PurchasePriceCents = 2800, UnitSellingPriceCents = 3500, HasPack = true, PackBarcode = "6130000100066", PackSellingPriceCents = 20000, UnitsPerPack = 6, MinStockQty = 24, InitialStockQty = 120, AllowDecimal = false, ExpirationDate = "2027-06-30" },
            new ProductInput { NameFr = "Lait UHT Candia 1L", NameAr = "حليب كانديا 1 لتر", CategoryId = catDairy, UnitBarcode = "6130000200018", PurchasePriceCents = 11500, UnitSellingPriceCents = 13500, HasPack = true, PackBarcode = "6130000200124", PackSellingPriceCents = 158000, UnitsPerPack = 12, MinStockQty = 20, InitialStockQty = 96, AllowDecimal = false, ExpirationDate = "2027-01-15" },
            new ProductInput { NameFr = "Huile de Table Elio 5L", NameAr = "زيت المائدة إيليو 5 لتر", CategoryId = catGrocery, UnitBarcode = "6130000300015", PurchasePriceCents = 59000, UnitSellingPriceCents = 65000, HasPack = false, UnitsPerPack = 1, MinStockQty = 10, InitialStockQty = 40, AllowDecimal = false, ExpirationDate = "2027-10-01" },
            new ProductInput { NameFr = "Sucre Blanc Cevital 1kg", NameAr = "سكر أبيض سيفيتال 1 كغ", CategoryId = catGrocery, UnitBarcode = "6130000300022", PurchasePriceCents = 8500, UnitSellingPriceCents = 9500, HasPack = false, UnitsPerPack = 1, MinStockQty = 15, InitialStockQty = 60, AllowDecimal = false },
            new ProductInput { NameFr = "Pommes Golden (Vrac kg)", NameAr = "تفاح ذهبي (بالكيلو)", CategoryId = catProduce, UnitBarcode = null, PurchasePriceCents = 24000, UnitSellingPriceCents = 32000, HasPack = false, UnitsPerPack = 1, MinStockQty = 5, InitialStockQty = 35.5, AllowDecimal = true },
            new ProductInput { NameFr = "Baguette Traditionnelle", NameAr = "خبز تقليدي", CategoryId = catBakery, UnitBarcode = null, PurchasePriceCents = 1000, UnitSellingPriceCents = 1500, HasPack = false, UnitsPerPack = 1, MinStockQty = 20, InitialStockQty = 80, AllowDecimal = false },
        };

        foreach (var p in seedProducts)
        {
            using var ins = conn.CreateCommand();
            ins.Transaction = tx;
            ins.CommandText = @"
INSERT INTO products (
  name_fr, name_ar, category_id, unit_barcode, purchase_price_cents,
  unit_selling_price_cents, has_pack, pack_barcode, pack_selling_price_cents,
  units_per_pack, min_stock_qty, stock_qty, allow_decimal, expiration_date
) VALUES (@nf, @na, @cid, @ub, @pp, @usp, @hp, @pb, @psp, @upp, @ms, @sq, @ad, @ed);";
            ins.Parameters.AddWithValue("@nf", p.NameFr);
            ins.Parameters.AddWithValue("@na", p.NameAr);
            ins.Parameters.AddWithValue("@cid", DbVal(p.CategoryId));
            ins.Parameters.AddWithValue("@ub", DbVal(p.UnitBarcode));
            ins.Parameters.AddWithValue("@pp", p.PurchasePriceCents);
            ins.Parameters.AddWithValue("@usp", p.UnitSellingPriceCents);
            ins.Parameters.AddWithValue("@hp", p.HasPack ? 1 : 0);
            ins.Parameters.AddWithValue("@pb", DbVal(p.PackBarcode));
            ins.Parameters.AddWithValue("@psp", DbVal(p.PackSellingPriceCents));
            ins.Parameters.AddWithValue("@upp", p.UnitsPerPack);
            ins.Parameters.AddWithValue("@ms", p.MinStockQty);
            ins.Parameters.AddWithValue("@sq", p.InitialStockQty);
            ins.Parameters.AddWithValue("@ad", p.AllowDecimal ? 1 : 0);
            ins.Parameters.AddWithValue("@ed", DbVal(p.ExpirationDate));
            ins.ExecuteNonQuery();

            long pid = GetLastInsertId(conn, tx);
            using var mv = conn.CreateCommand();
            mv.Transaction = tx;
            mv.CommandText = @"
INSERT INTO stock_movements (
  product_id, movement_type, quantity_delta, previous_stock, new_stock,
  reference_type, reference_id, user_id, user_name_snapshot, notes
) VALUES (@pid, 'initial', @q, 0, @q, 'seed', NULL, @uid, @uname, 'Initial starter catalog');";
            mv.Parameters.AddWithValue("@pid", pid);
            mv.Parameters.AddWithValue("@q", p.InitialStockQty);
            mv.Parameters.AddWithValue("@uid", actor.Id);
            mv.Parameters.AddWithValue("@uname", actor.FullName);
            mv.ExecuteNonQuery();
        }

        void InsertSupplier(string name, string phone, string addr, string notes)
        {
            using var sc = conn.CreateCommand();
            sc.Transaction = tx;
            sc.CommandText = @"
INSERT INTO suppliers (name, phone, address, notes, opening_balance_cents, current_balance_cents)
VALUES (@n, @p, @a, @no, 0, 0);";
            sc.Parameters.AddWithValue("@n", name);
            sc.Parameters.AddWithValue("@p", phone);
            sc.Parameters.AddWithValue("@a", addr);
            sc.Parameters.AddWithValue("@no", notes);
            sc.ExecuteNonQuery();
        }

        InsertSupplier("SARL Distribution Nord", "+213 21 44 55 66", "Zone Industrielle Rouiba, Alger", "Boissons & Épicerie");
        InsertSupplier("Laiterie Centrale Mitidja", "+213 25 32 10 98", "Blida, Algérie", "Produits laitiers frais");
    }

    public User AuthenticateUser(string username, string password)
    {
        lock (_sync)
        {
            using var cmd = _db.CreateCommand();
            cmd.CommandText = "SELECT id, username, full_name, password_hash, role, is_active, created_at, updated_at FROM users WHERE username = @u COLLATE NOCASE;";
            cmd.Parameters.AddWithValue("@u", (username ?? string.Empty).Trim());
            using var r = cmd.ExecuteReader();
            if (!r.Read()) throw new AppException(401, "Invalid username or password", "INVALID_CREDENTIALS");

            string hash = r.GetString(3);
            if (!SecurityHelper.VerifyPassword(password ?? string.Empty, hash))
                throw new AppException(401, "Invalid username or password", "INVALID_CREDENTIALS");

            bool active = r.GetInt32(5) == 1;
            if (!active) throw new AppException(403, "User account is deactivated", "USER_INACTIVE");

            var user = new User
            {
                Id = r.GetInt64(0),
                Username = r.GetString(1),
                FullName = r.GetString(2),
                Role = SecurityHelper.ParseRole(r.GetString(4)),
                IsActive = active,
                CreatedAt = r.GetString(6),
                UpdatedAt = r.GetString(7),
            };
            r.Close();
            LogAudit(_db, null, user.Id, user.Username, "LOGIN", "user", user.Id.ToString());
            return user;
        }
    }

    private static User? GetUserByIdCore(SqliteConnection conn, SqliteTransaction? tx, long id)
    {
        using var cmd = conn.CreateCommand();
        cmd.Transaction = tx;
        cmd.CommandText = "SELECT id, username, full_name, role, is_active, created_at, updated_at FROM users WHERE id = @id;";
        cmd.Parameters.AddWithValue("@id", id);
        using var r = cmd.ExecuteReader();
        if (!r.Read()) return null;
        return new User
        {
            Id = r.GetInt64(0),
            Username = r.GetString(1),
            FullName = r.GetString(2),
            Role = SecurityHelper.ParseRole(r.GetString(3)),
            IsActive = r.GetInt32(4) == 1,
            CreatedAt = r.GetString(5),
            UpdatedAt = r.GetString(6),
        };
    }

    public List<User> ListUsers()
    {
        lock (_sync)
        {
            var list = new List<User>();
            using var cmd = _db.CreateCommand();
            cmd.CommandText = "SELECT id, username, full_name, role, is_active, created_at, updated_at FROM users ORDER BY id ASC;";
            using var r = cmd.ExecuteReader();
            while (r.Read())
            {
                list.Add(new User
                {
                    Id = r.GetInt64(0),
                    Username = r.GetString(1),
                    FullName = r.GetString(2),
                    Role = SecurityHelper.ParseRole(r.GetString(3)),
                    IsActive = r.GetInt32(4) == 1,
                    CreatedAt = r.GetString(5),
                    UpdatedAt = r.GetString(6),
                });
            }
            return list;
        }
    }

    public User CreateUser(User actor, string username, string fullName, string password, UserRole role)
    {
        string cleanUser = (username ?? string.Empty).Trim();
        string cleanFull = (fullName ?? string.Empty).Trim();
        if (cleanUser.Length < 3) throw new AppException(400, "Username must be at least 3 characters");
        if (string.IsNullOrEmpty(cleanFull)) throw new AppException(400, "Full name is required");
        if (string.IsNullOrEmpty(password) || password.Length < 6) throw new AppException(400, "Password must be at least 6 characters");

        lock (_sync)
        {
            return DatabaseInitializer.RunTransaction(_db, tx =>
            {
                using (var dup = _db.CreateCommand())
                {
                    dup.Transaction = tx;
                    dup.CommandText = "SELECT id FROM users WHERE username = @u COLLATE NOCASE;";
                    dup.Parameters.AddWithValue("@u", cleanUser);
                    if (dup.ExecuteScalar() != null) throw new AppException(409, "Username already exists");
                }

                string roleStr = SecurityHelper.RoleToDbString(role);
                using (var ins = _db.CreateCommand())
                {
                    ins.Transaction = tx;
                    ins.CommandText = @"
INSERT INTO users (username, full_name, password_hash, role, is_active)
VALUES (@u, @f, @h, @r, 1);";
                    ins.Parameters.AddWithValue("@u", cleanUser);
                    ins.Parameters.AddWithValue("@f", cleanFull);
                    ins.Parameters.AddWithValue("@h", SecurityHelper.HashPassword(password));
                    ins.Parameters.AddWithValue("@r", roleStr);
                    ins.ExecuteNonQuery();
                }

                long id = GetLastInsertId(_db, tx);
                LogAudit(_db, tx, actor.Id, actor.Username, "CREATE_USER", "user", id.ToString(), new { username = cleanUser, role = roleStr });
                return GetUserByIdCore(_db, tx, id)!;
            });
        }
    }

    public User UpdateUser(User actor, long userId, string? fullName, UserRole? role, bool? isActive, string? password)
    {
        lock (_sync)
        {
            return DatabaseInitializer.RunTransaction(_db, tx =>
            {
                var existing = GetUserByIdCore(_db, tx, userId) ?? throw new AppException(404, "User not found");

                if (existing.Role == UserRole.Admin && existing.IsActive &&
                    ((role.HasValue && role.Value != UserRole.Admin) || isActive == false))
                {
                    using var cntCmd = _db.CreateCommand();
                    cntCmd.Transaction = tx;
                    cntCmd.CommandText = "SELECT COUNT(*) FROM users WHERE role = 'admin' AND is_active = 1 AND id != @id;";
                    cntCmd.Parameters.AddWithValue("@id", userId);
                    if (Convert.ToInt64(cntCmd.ExecuteScalar()) == 0)
                        throw new AppException(400, "Cannot deactivate or demote the last active administrator");
                }

                string nextFull = string.IsNullOrWhiteSpace(fullName) ? existing.FullName : fullName.Trim();
                UserRole nextRole = role ?? existing.Role;
                bool nextActive = isActive ?? existing.IsActive;

                if (!string.IsNullOrWhiteSpace(password))
                {
                    if (password.Length < 6) throw new AppException(400, "Password must be at least 6 characters");
                    using var upd = _db.CreateCommand();
                    upd.Transaction = tx;
                    upd.CommandText = @"
UPDATE users SET full_name = @f, role = @r, is_active = @a, password_hash = @h, updated_at = datetime('now')
WHERE id = @id;";
                    upd.Parameters.AddWithValue("@f", nextFull);
                    upd.Parameters.AddWithValue("@r", SecurityHelper.RoleToDbString(nextRole));
                    upd.Parameters.AddWithValue("@a", nextActive ? 1 : 0);
                    upd.Parameters.AddWithValue("@h", SecurityHelper.HashPassword(password));
                    upd.Parameters.AddWithValue("@id", userId);
                    upd.ExecuteNonQuery();
                }
                else
                {
                    using var upd = _db.CreateCommand();
                    upd.Transaction = tx;
                    upd.CommandText = @"
UPDATE users SET full_name = @f, role = @r, is_active = @a, updated_at = datetime('now')
WHERE id = @id;";
                    upd.Parameters.AddWithValue("@f", nextFull);
                    upd.Parameters.AddWithValue("@r", SecurityHelper.RoleToDbString(nextRole));
                    upd.Parameters.AddWithValue("@a", nextActive ? 1 : 0);
                    upd.Parameters.AddWithValue("@id", userId);
                    upd.ExecuteNonQuery();
                }

                LogAudit(_db, tx, actor.Id, actor.Username, "UPDATE_USER", "user", userId.ToString(), new { full_name = nextFull, role = nextRole.ToString(), is_active = nextActive });
                return GetUserByIdCore(_db, tx, userId)!;
            });
        }
    }

    // =========================================================================
    // CATEGORIES & PRODUCTS
    // =========================================================================

    public List<Category> ListCategories()
    {
        lock (_sync)
        {
            var list = new List<Category>();
            using var cmd = _db.CreateCommand();
            cmd.CommandText = "SELECT id, name_fr, name_ar, created_at FROM categories ORDER BY id ASC;";
            using var r = cmd.ExecuteReader();
            while (r.Read())
            {
                list.Add(new Category
                {
                    Id = r.GetInt64(0),
                    NameFr = r.GetString(1),
                    NameAr = r.GetString(2),
                    CreatedAt = r.GetString(3),
                });
            }
            return list;
        }
    }

    public Category CreateCategory(User actor, string nameFr, string nameAr)
    {
        string fr = (nameFr ?? string.Empty).Trim();
        string ar = string.IsNullOrWhiteSpace(nameAr) ? fr : nameAr.Trim();
        if (string.IsNullOrEmpty(fr)) throw new AppException(400, "Category name is required");

        lock (_sync)
        {
            return DatabaseInitializer.RunTransaction(_db, tx =>
            {
                using var cmd = _db.CreateCommand();
                cmd.Transaction = tx;
                cmd.CommandText = "INSERT INTO categories (name_fr, name_ar) VALUES (@fr, @ar);";
                cmd.Parameters.AddWithValue("@fr", fr);
                cmd.Parameters.AddWithValue("@ar", ar);
                cmd.ExecuteNonQuery();
                long id = GetLastInsertId(_db, tx);
                LogAudit(_db, tx, actor.Id, actor.Username, "CREATE_CATEGORY", "category", id.ToString(), new { fr, ar });

                using var sel = _db.CreateCommand();
                sel.Transaction = tx;
                sel.CommandText = "SELECT id, name_fr, name_ar, created_at FROM categories WHERE id = @id;";
                sel.Parameters.AddWithValue("@id", id);
                using var r = sel.ExecuteReader();
                r.Read();
                return new Category { Id = r.GetInt64(0), NameFr = r.GetString(1), NameAr = r.GetString(2), CreatedAt = r.GetString(3) };
            });
        }
    }

    public void DeleteCategory(User actor, long id)
    {
        lock (_sync)
        {
            DatabaseInitializer.RunTransaction(_db, tx =>
            {
                using var cmd = _db.CreateCommand();
                cmd.Transaction = tx;
                cmd.CommandText = "DELETE FROM categories WHERE id = @id;";
                cmd.Parameters.AddWithValue("@id", id);
                if (cmd.ExecuteNonQuery() == 0) throw new AppException(404, "Category not found");
                LogAudit(_db, tx, actor.Id, actor.Username, "DELETE_CATEGORY", "category", id.ToString());
            });
        }
    }

    private static List<string> NormalizeExtraBarcodes(IEnumerable<string>? input)
    {
        if (input == null) return new List<string>();
        var seen = new HashSet<string>(StringComparer.Ordinal);
        var result = new List<string>();
        foreach (var raw in input)
        {
            string code = (raw ?? string.Empty).Trim();
            if (!string.IsNullOrEmpty(code) && seen.Add(code)) result.Add(code);
        }
        return result;
    }

    private static Product ReadProductRow(SqliteDataReader r) => new()
    {
        Id = r.GetInt64(0),
        NameFr = r.GetString(1),
        NameAr = r.GetString(2),
        CategoryId = r.IsDBNull(3) ? null : r.GetInt64(3),
        Description = r.IsDBNull(4) ? null : r.GetString(4),
        UnitBarcode = r.IsDBNull(5) ? null : r.GetString(5),
        PurchasePriceCents = r.GetInt64(6),
        UnitSellingPriceCents = r.GetInt64(7),
        HasPack = r.GetInt32(8) == 1,
        PackBarcode = r.IsDBNull(9) ? null : r.GetString(9),
        PackSellingPriceCents = r.IsDBNull(10) ? null : r.GetInt64(10),
        UnitsPerPack = r.GetInt32(11),
        MinStockQty = r.GetDouble(12),
        StockQty = r.GetDouble(13),
        DamagedQty = r.GetDouble(14),
        AllowDecimal = r.GetInt32(15) == 1,
        ExpirationDate = r.IsDBNull(16) ? null : r.GetString(16),
        IsActive = r.GetInt32(17) == 1,
        IsFavorite = r.GetInt32(18) == 1,
        CreatedAt = r.GetString(19),
        UpdatedAt = r.GetString(20),
        CategoryNameFr = r.IsDBNull(21) ? null : r.GetString(21),
        CategoryNameAr = r.IsDBNull(22) ? null : r.GetString(22),
    };

    private const string ProductSelectSql = @"
SELECT p.id, p.name_fr, p.name_ar, p.category_id, p.description, p.unit_barcode,
       p.purchase_price_cents, p.unit_selling_price_cents, p.has_pack, p.pack_barcode,
       p.pack_selling_price_cents, p.units_per_pack, p.min_stock_qty, p.stock_qty,
       p.damaged_qty, p.allow_decimal, p.expiration_date, p.is_active, p.is_favorite,
       p.created_at, p.updated_at, c.name_fr as category_name_fr, c.name_ar as category_name_ar
FROM products p
LEFT JOIN categories c ON c.id = p.category_id ";

    private static List<string> GetExtraBarcodesForProductCore(SqliteConnection conn, SqliteTransaction? tx, long productId)
    {
        var list = new List<string>();
        using var cmd = conn.CreateCommand();
        cmd.Transaction = tx;
        cmd.CommandText = "SELECT barcode FROM product_barcodes WHERE product_id = @pid ORDER BY id ASC;";
        cmd.Parameters.AddWithValue("@pid", productId);
        using var r = cmd.ExecuteReader();
        while (r.Read()) list.Add(r.GetString(0));
        return list;
    }

    private static void ReplaceExtraBarcodesCore(SqliteConnection conn, SqliteTransaction tx, long productId, List<string> extraBarcodes)
    {
        using (var del = conn.CreateCommand())
        {
            del.Transaction = tx;
            del.CommandText = "DELETE FROM product_barcodes WHERE product_id = @pid;";
            del.Parameters.AddWithValue("@pid", productId);
            del.ExecuteNonQuery();
        }
        foreach (var code in extraBarcodes)
        {
            using var ins = conn.CreateCommand();
            ins.Transaction = tx;
            ins.CommandText = "INSERT INTO product_barcodes (product_id, barcode) VALUES (@pid, @b);";
            ins.Parameters.AddWithValue("@pid", productId);
            ins.Parameters.AddWithValue("@b", code);
            ins.ExecuteNonQuery();
        }
    }

    private static void ValidateUniqueBarcodes(
        SqliteConnection conn,
        SqliteTransaction tx,
        string? unitBarcode,
        string? packBarcode,
        List<string> extraBarcodes,
        long? excludeProductId = null)
    {
        if (!string.IsNullOrEmpty(unitBarcode) && !string.IsNullOrEmpty(packBarcode) && unitBarcode == packBarcode)
            throw new AppException(400, "Unit barcode and pack barcode must be different", "DUPLICATE_BARCODE");

        foreach (var extra in extraBarcodes)
        {
            if (extra == unitBarcode || extra == packBarcode)
                throw new AppException(400, $"Barcode \"{extra}\" is already set as primary or pack barcode", "DUPLICATE_BARCODE");
        }

        var codes = new List<string>();
        if (!string.IsNullOrEmpty(unitBarcode)) codes.Add(unitBarcode);
        if (!string.IsNullOrEmpty(packBarcode)) codes.Add(packBarcode);
        codes.AddRange(extraBarcodes);

        foreach (var code in codes)
        {
            using (var c1 = conn.CreateCommand())
            {
                c1.Transaction = tx;
                c1.CommandText = @"
SELECT name_fr FROM products
WHERE (unit_barcode = @c OR pack_barcode = @c) AND (@ex IS NULL OR id != @ex)
LIMIT 1;";
                c1.Parameters.AddWithValue("@c", code);
                c1.Parameters.AddWithValue("@ex", DbVal(excludeProductId));
                var hit = c1.ExecuteScalar()?.ToString();
                if (!string.IsNullOrEmpty(hit))
                    throw new AppException(409, $"Barcode \"{code}\" already assigned to {hit}", "DUPLICATE_BARCODE");
            }

            using (var c2 = conn.CreateCommand())
            {
                c2.Transaction = tx;
                c2.CommandText = @"
SELECT p.name_fr FROM product_barcodes pb
JOIN products p ON p.id = pb.product_id
WHERE pb.barcode = @c AND (@ex IS NULL OR pb.product_id != @ex)
LIMIT 1;";
                c2.Parameters.AddWithValue("@c", code);
                c2.Parameters.AddWithValue("@ex", DbVal(excludeProductId));
                var hit = c2.ExecuteScalar()?.ToString();
                if (!string.IsNullOrEmpty(hit))
                    throw new AppException(409, $"Barcode \"{code}\" already assigned to {hit}", "DUPLICATE_BARCODE");
            }
        }
    }

    public List<Product> ListProducts(bool includeInactive = true)
    {
        lock (_sync)
        {
            var list = new List<Product>();
            string where = includeInactive ? "" : "WHERE p.is_active = 1 ";
            using (var cmd = _db.CreateCommand())
            {
                cmd.CommandText = $"{ProductSelectSql} {where} ORDER BY p.id DESC;";
                using var r = cmd.ExecuteReader();
                while (r.Read()) list.Add(ReadProductRow(r));
            }

            if (list.Count > 0)
            {
                var map = new Dictionary<long, List<string>>();
                using var bCmd = _db.CreateCommand();
                bCmd.CommandText = "SELECT product_id, barcode FROM product_barcodes ORDER BY id ASC;";
                using var br = bCmd.ExecuteReader();
                while (br.Read())
                {
                    long pid = br.GetInt64(0);
                    if (!map.TryGetValue(pid, out var bList))
                    {
                        bList = new List<string>();
                        map[pid] = bList;
                    }
                    bList.Add(br.GetString(1));
                }
                foreach (var p in list)
                {
                    if (map.TryGetValue(p.Id, out var extras)) p.ExtraBarcodes = extras;
                }
            }
            return list;
        }
    }

    public BarcodeMatchResult? FindProductByBarcode(string barcode)
    {
        string code = (barcode ?? string.Empty).Trim();
        if (string.IsNullOrEmpty(code)) return null;

        lock (_sync)
        {
            Product? row = null;
            string matchedAs = "unit";
            using (var cmd = _db.CreateCommand())
            {
                cmd.CommandText = $"{ProductSelectSql} WHERE p.is_active = 1 AND (p.unit_barcode = @c OR p.pack_barcode = @c) LIMIT 1;";
                cmd.Parameters.AddWithValue("@c", code);
                using var r = cmd.ExecuteReader();
                if (r.Read())
                {
                    row = ReadProductRow(r);
                    matchedAs = row.HasPack && row.PackBarcode == code ? "pack" : "unit";
                }
            }

            if (row == null)
            {
                using var cmd = _db.CreateCommand();
                cmd.CommandText = @"
SELECT p.id, p.name_fr, p.name_ar, p.category_id, p.description, p.unit_barcode,
       p.purchase_price_cents, p.unit_selling_price_cents, p.has_pack, p.pack_barcode,
       p.pack_selling_price_cents, p.units_per_pack, p.min_stock_qty, p.stock_qty,
       p.damaged_qty, p.allow_decimal, p.expiration_date, p.is_active, p.is_favorite,
       p.created_at, p.updated_at, c.name_fr as category_name_fr, c.name_ar as category_name_ar
FROM product_barcodes pb
JOIN products p ON p.id = pb.product_id
LEFT JOIN categories c ON c.id = p.category_id
WHERE p.is_active = 1 AND pb.barcode = @c
LIMIT 1;";
                cmd.Parameters.AddWithValue("@c", code);
                using var r = cmd.ExecuteReader();
                if (r.Read()) row = ReadProductRow(r);
            }

            if (row == null) return null;
            row.ExtraBarcodes = GetExtraBarcodesForProductCore(_db, null, row.Id);
            return new BarcodeMatchResult { Product = row, MatchedAs = matchedAs };
        }
    }

    public Product? GetProductById(long productId)
    {
        lock (_sync)
        {
            return GetProductByIdCore(_db, null, productId);
        }
    }

    private static Product? GetProductByIdCore(SqliteConnection conn, SqliteTransaction? tx, long productId)
    {
        using var cmd = conn.CreateCommand();
        cmd.Transaction = tx;
        cmd.CommandText = $"{ProductSelectSql} WHERE p.id = @id;";
        cmd.Parameters.AddWithValue("@id", productId);
        using var r = cmd.ExecuteReader();
        if (!r.Read()) return null;
        var p = ReadProductRow(r);
        r.Close();
        p.ExtraBarcodes = GetExtraBarcodesForProductCore(conn, tx, p.Id);
        return p;
    }

    public Product CreateProduct(User actor, ProductInput input)
    {
        string nameFr = (input.NameFr ?? string.Empty).Trim();
        string nameAr = string.IsNullOrWhiteSpace(input.NameAr) ? nameFr : input.NameAr.Trim();
        if (string.IsNullOrEmpty(nameFr)) throw new AppException(400, "Product name is required");
        if (input.PurchasePriceCents < 0 || input.UnitSellingPriceCents < 0)
            throw new AppException(400, "Prices cannot be negative");

        string? unitBarcode = string.IsNullOrWhiteSpace(input.UnitBarcode) ? null : input.UnitBarcode.Trim();
        var extraBarcodes = NormalizeExtraBarcodes(input.ExtraBarcodes);
        bool hasPack = input.HasPack;
        string? packBarcode = hasPack && !string.IsNullOrWhiteSpace(input.PackBarcode) ? input.PackBarcode.Trim() : null;
        int unitsPerPack = hasPack ? Math.Max(2, input.UnitsPerPack) : 1;
        long? packSellingPrice = hasPack ? Math.Max(0, input.PackSellingPriceCents ?? 0) : null;
        double minStock = Math.Max(0, FormatHelper.RoundQty(input.MinStockQty));
        double initialStock = FormatHelper.RoundQty(input.InitialStockQty);

        if (!input.AllowDecimal && Math.Abs(initialStock - Math.Truncate(initialStock)) > 1e-9)
            throw new AppException(400, "Decimal stock quantity is not allowed for this product");
        if (initialStock < 0)
            throw new AppException(400, "Initial stock cannot be negative");

        lock (_sync)
        {
            return DatabaseInitializer.RunTransaction(_db, tx =>
            {
                ValidateUniqueBarcodes(_db, tx, unitBarcode, packBarcode, extraBarcodes);

                using var ins = _db.CreateCommand();
                ins.Transaction = tx;
                ins.CommandText = @"
INSERT INTO products (
  name_fr, name_ar, category_id, description, unit_barcode,
  purchase_price_cents, unit_selling_price_cents, has_pack,
  pack_barcode, pack_selling_price_cents, units_per_pack,
  min_stock_qty, stock_qty, allow_decimal, expiration_date, is_active, is_favorite
) VALUES (@nf, @na, @cid, @desc, @ub, @pp, @usp, @hp, @pb, @psp, @upp, @ms, @sq, @ad, @ed, @ia, @ifav);";
                ins.Parameters.AddWithValue("@nf", nameFr);
                ins.Parameters.AddWithValue("@na", nameAr);
                ins.Parameters.AddWithValue("@cid", DbVal(input.CategoryId));
                ins.Parameters.AddWithValue("@desc", DbVal(input.Description));
                ins.Parameters.AddWithValue("@ub", DbVal(unitBarcode));
                ins.Parameters.AddWithValue("@pp", input.PurchasePriceCents);
                ins.Parameters.AddWithValue("@usp", input.UnitSellingPriceCents);
                ins.Parameters.AddWithValue("@hp", hasPack ? 1 : 0);
                ins.Parameters.AddWithValue("@pb", DbVal(packBarcode));
                ins.Parameters.AddWithValue("@psp", DbVal(packSellingPrice));
                ins.Parameters.AddWithValue("@upp", unitsPerPack);
                ins.Parameters.AddWithValue("@ms", minStock);
                ins.Parameters.AddWithValue("@sq", initialStock);
                ins.Parameters.AddWithValue("@ad", input.AllowDecimal ? 1 : 0);
                ins.Parameters.AddWithValue("@ed", DbVal(input.ExpirationDate));
                ins.Parameters.AddWithValue("@ia", input.IsActive ? 1 : 0);
                ins.Parameters.AddWithValue("@ifav", input.IsFavorite ? 1 : 0);
                ins.ExecuteNonQuery();

                long productId = GetLastInsertId(_db, tx);
                ReplaceExtraBarcodesCore(_db, tx, productId, extraBarcodes);

                if (initialStock > 0)
                {
                    using var mv = _db.CreateCommand();
                    mv.Transaction = tx;
                    mv.CommandText = @"
INSERT INTO stock_movements (
  product_id, movement_type, quantity_delta, previous_stock, new_stock,
  reference_type, reference_id, user_id, user_name_snapshot, notes
) VALUES (@pid, 'initial', @q, 0, @q, 'product', @pid, @uid, @uname, 'Initial stock registration');";
                    mv.Parameters.AddWithValue("@pid", productId);
                    mv.Parameters.AddWithValue("@q", initialStock);
                    mv.Parameters.AddWithValue("@uid", actor.Id);
                    mv.Parameters.AddWithValue("@uname", actor.FullName);
                    mv.ExecuteNonQuery();
                }

                LogAudit(_db, tx, actor.Id, actor.Username, "CREATE_PRODUCT", "product", productId.ToString(), new { nameFr, unitBarcode, initialStock });
                return GetProductByIdCore(_db, tx, productId)!;
            });
        }
    }

    public Product UpdateProduct(User actor, long productId, ProductInput input, bool canEditPrice)
    {
        lock (_sync)
        {
            return DatabaseInitializer.RunTransaction(_db, tx =>
            {
                var existing = GetProductByIdCore(_db, tx, productId) ?? throw new AppException(404, "Product not found");

                if (!canEditPrice && (
                    input.PurchasePriceCents != existing.PurchasePriceCents ||
                    input.UnitSellingPriceCents != existing.UnitSellingPriceCents ||
                    (input.HasPack && input.PackSellingPriceCents != existing.PackSellingPriceCents)))
                {
                    throw new AppException(403, "You do not have permission to modify product prices", "FORBIDDEN_PRICE_EDIT");
                }

                string nameFr = (input.NameFr ?? string.Empty).Trim();
                string nameAr = string.IsNullOrWhiteSpace(input.NameAr) ? nameFr : input.NameAr.Trim();
                if (string.IsNullOrEmpty(nameFr)) throw new AppException(400, "Product name is required");

                string? unitBarcode = string.IsNullOrWhiteSpace(input.UnitBarcode) ? null : input.UnitBarcode.Trim();
                bool hasPack = input.HasPack;
                string? packBarcode = hasPack && !string.IsNullOrWhiteSpace(input.PackBarcode) ? input.PackBarcode.Trim() : null;
                int unitsPerPack = hasPack ? Math.Max(2, input.UnitsPerPack) : 1;
                long? packPrice = hasPack ? input.PackSellingPriceCents : null;

                if (input.PurchasePriceCents < 0 || input.UnitSellingPriceCents < 0 || (packPrice.HasValue && packPrice.Value < 0))
                    throw new AppException(400, "Prices cannot be negative");

                var extraBarcodes = input.ExtraBarcodes != null
                    ? NormalizeExtraBarcodes(input.ExtraBarcodes)
                    : existing.ExtraBarcodes;

                ValidateUniqueBarcodes(_db, tx, unitBarcode, packBarcode, extraBarcodes, productId);

                using var upd = _db.CreateCommand();
                upd.Transaction = tx;
                upd.CommandText = @"
UPDATE products SET
  name_fr = @nf, name_ar = @na, category_id = @cid, description = @desc, unit_barcode = @ub,
  purchase_price_cents = @pp, unit_selling_price_cents = @usp, has_pack = @hp,
  pack_barcode = @pb, pack_selling_price_cents = @psp, units_per_pack = @upp,
  min_stock_qty = @ms, allow_decimal = @ad, expiration_date = @ed, is_active = @ia,
  is_favorite = @ifav, updated_at = datetime('now')
WHERE id = @id;";
                upd.Parameters.AddWithValue("@nf", nameFr);
                upd.Parameters.AddWithValue("@na", nameAr);
                upd.Parameters.AddWithValue("@cid", DbVal(input.CategoryId));
                upd.Parameters.AddWithValue("@desc", DbVal(input.Description));
                upd.Parameters.AddWithValue("@ub", DbVal(unitBarcode));
                upd.Parameters.AddWithValue("@pp", input.PurchasePriceCents);
                upd.Parameters.AddWithValue("@usp", input.UnitSellingPriceCents);
                upd.Parameters.AddWithValue("@hp", hasPack ? 1 : 0);
                upd.Parameters.AddWithValue("@pb", DbVal(packBarcode));
                upd.Parameters.AddWithValue("@psp", DbVal(packPrice));
                upd.Parameters.AddWithValue("@upp", unitsPerPack);
                upd.Parameters.AddWithValue("@ms", Math.Max(0, FormatHelper.RoundQty(input.MinStockQty)));
                upd.Parameters.AddWithValue("@ad", input.AllowDecimal ? 1 : 0);
                upd.Parameters.AddWithValue("@ed", DbVal(input.ExpirationDate));
                upd.Parameters.AddWithValue("@ia", input.IsActive ? 1 : 0);
                upd.Parameters.AddWithValue("@ifav", input.IsFavorite ? 1 : 0);
                upd.Parameters.AddWithValue("@id", productId);
                upd.ExecuteNonQuery();

                if (input.ExtraBarcodes != null)
                {
                    ReplaceExtraBarcodesCore(_db, tx, productId, extraBarcodes);
                }

                LogAudit(_db, tx, actor.Id, actor.Username, "UPDATE_PRODUCT", "product", productId.ToString(), new { nameFr });
                return GetProductByIdCore(_db, tx, productId)!;
            });
        }
    }

    public void DeleteProduct(User actor, long productId)
    {
        lock (_sync)
        {
            DatabaseInitializer.RunTransaction(_db, tx =>
            {
                var existing = GetProductByIdCore(_db, tx, productId)
                    ?? throw new AppException(404, "Product not found", "PRODUCT_NOT_FOUND");

                bool LinkedIn(string table)
                {
                    using var c = _db.CreateCommand();
                    c.Transaction = tx;
                    c.CommandText = $"SELECT 1 FROM {table} WHERE product_id = @pid LIMIT 1;";
                    c.Parameters.AddWithValue("@pid", productId);
                    return c.ExecuteScalar() != null;
                }

                if (LinkedIn("sale_items") || LinkedIn("purchase_items") || LinkedIn("return_items"))
                    throw new AppException(409, "Cannot delete product linked to existing sales, purchases, or returns", "PRODUCT_IN_USE");

                using (var dm = _db.CreateCommand())
                {
                    dm.Transaction = tx;
                    dm.CommandText = "DELETE FROM stock_movements WHERE product_id = @pid;";
                    dm.Parameters.AddWithValue("@pid", productId);
                    dm.ExecuteNonQuery();
                }

                using (var dp = _db.CreateCommand())
                {
                    dp.Transaction = tx;
                    dp.CommandText = "DELETE FROM products WHERE id = @pid;";
                    dp.Parameters.AddWithValue("@pid", productId);
                    dp.ExecuteNonQuery();
                }

                LogAudit(_db, tx, actor.Id, actor.Username, "DELETE_PRODUCT", "product", productId.ToString(), new { existing.NameFr, existing.NameAr });
            });
        }
    }

    public CsvImportResult ImportProductsFromCsv(
        User actor,
        string csvText,
        bool canEditPrice,
        string duplicateStrategy = "update",
        bool updatePricesExisting = true,
        bool importStock = true,
        bool clampNegativeStock = true,
        bool autoCreateCategories = true,
        long? defaultCategoryId = null)
    {
        if (string.IsNullOrWhiteSpace(csvText))
            throw new AppException(400, "CSV content is required");

        bool skipDuplicates = string.Equals(duplicateStrategy, "skip", StringComparison.OrdinalIgnoreCase);
        if (!canEditPrice && !skipDuplicates && updatePricesExisting)
            throw new AppException(403, "You do not have permission to modify product prices", "FORBIDDEN_PRICE_EDIT");

        bool effectiveUpdatePrices = canEditPrice && updatePricesExisting;
        var parsed = CsvProductParser.ParseProductCsv(csvText);
        if (parsed.Rows.Count == 0)
            throw new AppException(400, "CSV file contains no product rows");

        lock (_sync)
        {
            return DatabaseInitializer.RunTransaction(_db, tx =>
            {
                var categoryMap = new Dictionary<string, long>(StringComparer.OrdinalIgnoreCase);
                long? validDefaultCatId = null;
                using (var cCmd = _db.CreateCommand())
                {
                    cCmd.Transaction = tx;
                    cCmd.CommandText = "SELECT id, name_fr, name_ar FROM categories;";
                    using var cr = cCmd.ExecuteReader();
                    while (cr.Read())
                    {
                        long cid = cr.GetInt64(0);
                        string fr = cr.GetString(1).Trim();
                        string ar = cr.GetString(2).Trim();
                        if (!string.IsNullOrEmpty(fr)) categoryMap.TryAdd(fr, cid);
                        if (!string.IsNullOrEmpty(ar)) categoryMap.TryAdd(ar, cid);
                        if (defaultCategoryId == cid) validDefaultCatId = cid;
                    }
                }

                var unitBarcodeMap = new Dictionary<string, Product>(StringComparer.Ordinal);
                var packBarcodeSet = new HashSet<string>(StringComparer.Ordinal);
                var extraBarcodeSet = new HashSet<string>(StringComparer.Ordinal);

                using (var pCmd = _db.CreateCommand())
                {
                    pCmd.Transaction = tx;
                    pCmd.CommandText = "SELECT id, category_id, description, unit_barcode, pack_barcode, purchase_price_cents, unit_selling_price_cents, stock_qty, allow_decimal FROM products;";
                    using var pr = pCmd.ExecuteReader();
                    while (pr.Read())
                    {
                        var lite = new Product
                        {
                            Id = pr.GetInt64(0),
                            CategoryId = pr.IsDBNull(1) ? null : pr.GetInt64(1),
                            Description = pr.IsDBNull(2) ? null : pr.GetString(2),
                            UnitBarcode = pr.IsDBNull(3) ? null : pr.GetString(3),
                            PackBarcode = pr.IsDBNull(4) ? null : pr.GetString(4),
                            PurchasePriceCents = pr.GetInt64(5),
                            UnitSellingPriceCents = pr.GetInt64(6),
                            StockQty = pr.GetDouble(7),
                            AllowDecimal = pr.GetInt32(8) == 1,
                        };
                        if (!string.IsNullOrEmpty(lite.UnitBarcode)) unitBarcodeMap[lite.UnitBarcode] = lite;
                        if (!string.IsNullOrEmpty(lite.PackBarcode)) packBarcodeSet.Add(lite.PackBarcode);
                    }
                }

                using (var ebCmd = _db.CreateCommand())
                {
                    ebCmd.Transaction = tx;
                    ebCmd.CommandText = "SELECT barcode FROM product_barcodes;";
                    using var ebr = ebCmd.ExecuteReader();
                    while (ebr.Read()) extraBarcodeSet.Add(ebr.GetString(0));
                }

                int created = 0, updated = 0, skipped = 0, categoriesCreated = 0;
                var errors = new List<CsvImportError>();

                foreach (var row in parsed.Rows)
                {
                    if (string.IsNullOrWhiteSpace(row.NameFr))
                    {
                        errors.Add(new CsvImportError { RowNumber = row.RowNumber, Name = "", Barcode = row.UnitBarcode, Reason = "Missing product name" });
                        skipped++;
                        continue;
                    }

                    long? resolvedCatId = validDefaultCatId;
                    if (!string.IsNullOrWhiteSpace(row.Family))
                    {
                        if (categoryMap.TryGetValue(row.Family, out long foundCid))
                        {
                            resolvedCatId = foundCid;
                        }
                        else if (autoCreateCategories)
                        {
                            using var ic = _db.CreateCommand();
                            ic.Transaction = tx;
                            ic.CommandText = "INSERT INTO categories (name_fr, name_ar) VALUES (@fr, @ar);";
                            ic.Parameters.AddWithValue("@fr", row.Family);
                            ic.Parameters.AddWithValue("@ar", row.Family);
                            ic.ExecuteNonQuery();
                            long newCid = GetLastInsertId(_db, tx);
                            categoryMap[row.Family] = newCid;
                            resolvedCatId = newCid;
                            categoriesCreated++;
                        }
                    }

                    if (row.UnitBarcode != null && (packBarcodeSet.Contains(row.UnitBarcode) || extraBarcodeSet.Contains(row.UnitBarcode)))
                    {
                        errors.Add(new CsvImportError { RowNumber = row.RowNumber, Name = row.NameFr, Barcode = row.UnitBarcode, Reason = "Unit barcode conflicts with an existing pack or additional barcode" });
                        skipped++;
                        continue;
                    }

                    if (row.UnitBarcode != null && unitBarcodeMap.TryGetValue(row.UnitBarcode, out var existing))
                    {
                        if (skipDuplicates)
                        {
                            skipped++;
                            continue;
                        }

                        long nextPurchase = effectiveUpdatePrices ? row.PurchasePriceCents : existing.PurchasePriceCents;
                        long nextSelling = effectiveUpdatePrices ? row.UnitSellingPriceCents : existing.UnitSellingPriceCents;
                        long? nextCat = resolvedCatId ?? existing.CategoryId;
                        string? nextDesc = row.Description ?? existing.Description;
                        double nextStock = importStock
                            ? FormatHelper.RoundQty(clampNegativeStock ? Math.Max(0, row.StockQuantity) : row.StockQuantity)
                            : existing.StockQty;
                        bool nextDec = existing.AllowDecimal || row.AllowDecimal || Math.Abs(Math.Abs(nextStock) - Math.Truncate(Math.Abs(nextStock))) > 1e-9;

                        using (var up = _db.CreateCommand())
                        {
                            up.Transaction = tx;
                            up.CommandText = @"
UPDATE products SET name_fr = @nf, name_ar = @na, category_id = @cid, description = @desc,
  purchase_price_cents = @pp, unit_selling_price_cents = @usp, stock_qty = @sq, allow_decimal = @ad, updated_at = datetime('now')
WHERE id = @id;";
                            up.Parameters.AddWithValue("@nf", row.NameFr);
                            up.Parameters.AddWithValue("@na", string.IsNullOrEmpty(row.NameAr) ? row.NameFr : row.NameAr);
                            up.Parameters.AddWithValue("@cid", DbVal(nextCat));
                            up.Parameters.AddWithValue("@desc", DbVal(nextDesc));
                            up.Parameters.AddWithValue("@pp", nextPurchase);
                            up.Parameters.AddWithValue("@usp", nextSelling);
                            up.Parameters.AddWithValue("@sq", nextStock);
                            up.Parameters.AddWithValue("@ad", nextDec ? 1 : 0);
                            up.Parameters.AddWithValue("@id", existing.Id);
                            up.ExecuteNonQuery();
                        }

                        if (importStock && Math.Abs(nextStock - existing.StockQty) > 1e-9)
                        {
                            double delta = FormatHelper.RoundQty(nextStock - existing.StockQty);
                            using var mv = _db.CreateCommand();
                            mv.Transaction = tx;
                            mv.CommandText = @"
INSERT INTO stock_movements (product_id, movement_type, quantity_delta, previous_stock, new_stock, reference_type, reference_id, user_id, user_name_snapshot, notes)
VALUES (@pid, 'adjustment', @d, @ps, @ns, 'product', @pid, @uid, @uname, 'CSV import stock update');";
                            mv.Parameters.AddWithValue("@pid", existing.Id);
                            mv.Parameters.AddWithValue("@d", delta);
                            mv.Parameters.AddWithValue("@ps", existing.StockQty);
                            mv.Parameters.AddWithValue("@ns", nextStock);
                            mv.Parameters.AddWithValue("@uid", actor.Id);
                            mv.Parameters.AddWithValue("@uname", actor.FullName);
                            mv.ExecuteNonQuery();
                        }

                        existing.CategoryId = nextCat;
                        existing.Description = nextDesc;
                        existing.PurchasePriceCents = nextPurchase;
                        existing.UnitSellingPriceCents = nextSelling;
                        existing.StockQty = nextStock;
                        existing.AllowDecimal = nextDec;
                        updated++;
                    }
                    else
                    {
                        bool hasPack = false;
                        string? packBarcode = null;
                        long? packPrice = null;
                        int unitsPerPack = 1;
                        if (row.PackBarcode != null &&
                            row.PackBarcode != row.UnitBarcode &&
                            !unitBarcodeMap.ContainsKey(row.PackBarcode) &&
                            !packBarcodeSet.Contains(row.PackBarcode) &&
                            !extraBarcodeSet.Contains(row.PackBarcode) &&
                            row.UnitsPerPack >= 2)
                        {
                            hasPack = true;
                            packBarcode = row.PackBarcode;
                            unitsPerPack = row.UnitsPerPack.Value;
                            packPrice = row.PackSellingPriceCents ?? 0;
                        }

                        double initialStock = importStock
                            ? FormatHelper.RoundQty(clampNegativeStock ? Math.Max(0, row.StockQuantity) : row.StockQuantity)
                            : 0;
                        bool allowDec = row.AllowDecimal || Math.Abs(Math.Abs(initialStock) - Math.Truncate(Math.Abs(initialStock))) > 1e-9;
                        double minStock = row.MinStockQty ?? 5;

                        using var ins = _db.CreateCommand();
                        ins.Transaction = tx;
                        ins.CommandText = @"
INSERT INTO products (
  name_fr, name_ar, category_id, description, unit_barcode,
  purchase_price_cents, unit_selling_price_cents, has_pack,
  pack_barcode, pack_selling_price_cents, units_per_pack,
  min_stock_qty, stock_qty, allow_decimal, is_active
) VALUES (@nf, @na, @cid, @desc, @ub, @pp, @usp, @hp, @pb, @psp, @upp, @ms, @sq, @ad, 1);";
                        ins.Parameters.AddWithValue("@nf", row.NameFr);
                        ins.Parameters.AddWithValue("@na", string.IsNullOrEmpty(row.NameAr) ? row.NameFr : row.NameAr);
                        ins.Parameters.AddWithValue("@cid", DbVal(resolvedCatId));
                        ins.Parameters.AddWithValue("@desc", DbVal(row.Description));
                        ins.Parameters.AddWithValue("@ub", DbVal(row.UnitBarcode));
                        ins.Parameters.AddWithValue("@pp", row.PurchasePriceCents);
                        ins.Parameters.AddWithValue("@usp", row.UnitSellingPriceCents);
                        ins.Parameters.AddWithValue("@hp", hasPack ? 1 : 0);
                        ins.Parameters.AddWithValue("@pb", DbVal(packBarcode));
                        ins.Parameters.AddWithValue("@psp", DbVal(packPrice));
                        ins.Parameters.AddWithValue("@upp", unitsPerPack);
                        ins.Parameters.AddWithValue("@ms", minStock);
                        ins.Parameters.AddWithValue("@sq", initialStock);
                        ins.Parameters.AddWithValue("@ad", allowDec ? 1 : 0);
                        ins.ExecuteNonQuery();

                        long newId = GetLastInsertId(_db, tx);

                        if (Math.Abs(initialStock) > 1e-9)
                        {
                            using var mv = _db.CreateCommand();
                            mv.Transaction = tx;
                            mv.CommandText = @"
INSERT INTO stock_movements (product_id, movement_type, quantity_delta, previous_stock, new_stock, reference_type, reference_id, user_id, user_name_snapshot, notes)
VALUES (@pid, 'initial', @q, 0, @q, 'product', @pid, @uid, @uname, 'CSV import initial stock');";
                            mv.Parameters.AddWithValue("@pid", newId);
                            mv.Parameters.AddWithValue("@q", initialStock);
                            mv.Parameters.AddWithValue("@uid", actor.Id);
                            mv.Parameters.AddWithValue("@uname", actor.FullName);
                            mv.ExecuteNonQuery();
                        }

                        var lite = new Product
                        {
                            Id = newId,
                            CategoryId = resolvedCatId,
                            Description = row.Description,
                            UnitBarcode = row.UnitBarcode,
                            PackBarcode = packBarcode,
                            PurchasePriceCents = row.PurchasePriceCents,
                            UnitSellingPriceCents = row.UnitSellingPriceCents,
                            StockQty = initialStock,
                            AllowDecimal = allowDec,
                        };
                        if (row.UnitBarcode != null) unitBarcodeMap[row.UnitBarcode] = lite;
                        if (packBarcode != null) packBarcodeSet.Add(packBarcode);
                        created++;
                    }
                }

                LogAudit(_db, tx, actor.Id, actor.Username, "IMPORT_PRODUCTS_CSV", "product", null, new { totalRows = parsed.Rows.Count, created, updated, skipped, categoriesCreated });
                return new CsvImportResult
                {
                    TotalRows = parsed.Rows.Count,
                    Created = created,
                    Updated = updated,
                    Skipped = skipped,
                    CategoriesCreated = categoriesCreated,
                    TotalErrors = errors.Count,
                    Errors = errors.Take(100).ToList(),
                };
            });
        }
    }

    // =========================================================================
    // INVENTORY & ADMIN DATA MANAGEMENT
    // =========================================================================

    public void AdjustStock(User actor, long productId, string movementType, double quantity, string? notes = null)
    {
        double qty = FormatHelper.RoundQty(quantity);
        if (double.IsNaN(qty) || (movementType != "adjustment" && qty <= 0))
            throw new AppException(400, "Invalid quantity");

        lock (_sync)
        {
            DatabaseInitializer.RunTransaction(_db, tx =>
            {
                var product = GetProductByIdCore(_db, tx, productId) ?? throw new AppException(404, "Product not found");
                if (!product.AllowDecimal && Math.Abs(qty - Math.Truncate(qty)) > 1e-9)
                    throw new AppException(400, "Decimal quantities are disabled for this product");

                var settings = GetSettingsCore(_db, tx);
                bool allowNegative = settings.AllowNegativeStock == "true";

                double delta = 0, damagedDelta = 0;
                switch (movementType)
                {
                    case "initial":
                    case "addition":
                        delta = qty;
                        break;
                    case "reduction":
                    case "lost":
                    case "transfer":
                        delta = -qty;
                        break;
                    case "damaged":
                        delta = -qty;
                        damagedDelta = qty;
                        break;
                    case "adjustment":
                        if (qty < 0 && !allowNegative)
                            throw new AppException(400, "Target stock cannot be negative");
                        delta = FormatHelper.RoundQty(qty - product.StockQty);
                        break;
                    default:
                        throw new AppException(400, "Invalid movement type");
                }

                double prevStock = FormatHelper.RoundQty(product.StockQty);
                double newStock = FormatHelper.RoundQty(prevStock + delta);

                if (!allowNegative && newStock < 0)
                    throw new AppException(400, "Insufficient stock for this operation", "INSUFFICIENT_STOCK");

                using (var up = _db.CreateCommand())
                {
                    up.Transaction = tx;
                    up.CommandText = "UPDATE products SET stock_qty = @ns, damaged_qty = damaged_qty + @dd, updated_at = datetime('now') WHERE id = @id;";
                    up.Parameters.AddWithValue("@ns", newStock);
                    up.Parameters.AddWithValue("@dd", damagedDelta);
                    up.Parameters.AddWithValue("@id", product.Id);
                    up.ExecuteNonQuery();
                }

                using (var mv = _db.CreateCommand())
                {
                    mv.Transaction = tx;
                    mv.CommandText = @"
INSERT INTO stock_movements (product_id, movement_type, quantity_delta, previous_stock, new_stock, reference_type, reference_id, user_id, user_name_snapshot, notes)
VALUES (@pid, @mt, @d, @ps, @ns, 'manual', NULL, @uid, @uname, @notes);";
                    mv.Parameters.AddWithValue("@pid", product.Id);
                    mv.Parameters.AddWithValue("@mt", movementType);
                    mv.Parameters.AddWithValue("@d", delta);
                    mv.Parameters.AddWithValue("@ps", prevStock);
                    mv.Parameters.AddWithValue("@ns", newStock);
                    mv.Parameters.AddWithValue("@uid", actor.Id);
                    mv.Parameters.AddWithValue("@uname", actor.FullName);
                    mv.Parameters.AddWithValue("@notes", DbVal(notes));
                    mv.ExecuteNonQuery();
                }

                LogAudit(_db, tx, actor.Id, actor.Username, "STOCK_ADJUSTMENT", "product", product.Id.ToString(), new { movementType, delta, prevStock, newStock });
            });
        }
    }

    public int DeleteAllProducts(User actor)
    {
        if (actor.Role != UserRole.Admin)
            throw new AppException(403, "Administrator access required", "FORBIDDEN");

        lock (_sync)
        {
            return DatabaseInitializer.RunTransaction(_db, tx =>
            {
                using var c = _db.CreateCommand();
                c.Transaction = tx;
                c.CommandText = "SELECT COUNT(*) FROM products;";
                int deletedCount = Convert.ToInt32(c.ExecuteScalar());

                DatabaseInitializer.ExecuteNonQuery(_db, "DELETE FROM stock_movements;", tx);
                DatabaseInitializer.ExecuteNonQuery(_db, "DELETE FROM product_barcodes;", tx);
                DatabaseInitializer.ExecuteNonQuery(_db, "DELETE FROM products;", tx);

                LogAudit(_db, tx, actor.Id, actor.Username, "DELETE_ALL_PRODUCTS", "product", "ALL", new { deletedCount, invoicesPreserved = true });
                return deletedCount;
            });
        }
    }

    public int ResetAllStockToZero(User actor)
    {
        if (actor.Role != UserRole.Admin)
            throw new AppException(403, "Administrator access required", "FORBIDDEN");

        lock (_sync)
        {
            return DatabaseInitializer.RunTransaction(_db, tx =>
            {
                var targets = new List<(long Id, double StockQty)>();
                using (var sel = _db.CreateCommand())
                {
                    sel.Transaction = tx;
                    sel.CommandText = "SELECT id, stock_qty FROM products WHERE stock_qty != 0;";
                    using var r = sel.ExecuteReader();
                    while (r.Read()) targets.Add((r.GetInt64(0), r.GetDouble(1)));
                }

                foreach (var row in targets)
                {
                    double prev = FormatHelper.RoundQty(row.StockQty);
                    double delta = FormatHelper.RoundQty(-prev);

                    using (var up = _db.CreateCommand())
                    {
                        up.Transaction = tx;
                        up.CommandText = "UPDATE products SET stock_qty = 0, updated_at = datetime('now') WHERE id = @id;";
                        up.Parameters.AddWithValue("@id", row.Id);
                        up.ExecuteNonQuery();
                    }
                    using (var mv = _db.CreateCommand())
                    {
                        mv.Transaction = tx;
                        mv.CommandText = @"
INSERT INTO stock_movements (product_id, movement_type, quantity_delta, previous_stock, new_stock, reference_type, reference_id, user_id, user_name_snapshot, notes)
VALUES (@pid, 'adjustment', @d, @ps, 0, 'system_reset', NULL, @uid, @uname, 'Reset all stock to 0');";
                        mv.Parameters.AddWithValue("@pid", row.Id);
                        mv.Parameters.AddWithValue("@d", delta);
                        mv.Parameters.AddWithValue("@ps", prev);
                        mv.Parameters.AddWithValue("@uid", actor.Id);
                        mv.Parameters.AddWithValue("@uname", actor.FullName);
                        mv.ExecuteNonQuery();
                    }
                }

                LogAudit(_db, tx, actor.Id, actor.Username, "RESET_ALL_STOCK", "product", "ALL", new { affectedCount = targets.Count });
                return targets.Count;
            });
        }
    }

    public int ResetNegativeStockToZero(User actor)
    {
        if (actor.Role != UserRole.Admin)
            throw new AppException(403, "Administrator access required", "FORBIDDEN");

        lock (_sync)
        {
            return DatabaseInitializer.RunTransaction(_db, tx =>
            {
                var targets = new List<(long Id, double StockQty)>();
                using (var sel = _db.CreateCommand())
                {
                    sel.Transaction = tx;
                    sel.CommandText = "SELECT id, stock_qty FROM products WHERE stock_qty < 0;";
                    using var r = sel.ExecuteReader();
                    while (r.Read()) targets.Add((r.GetInt64(0), r.GetDouble(1)));
                }

                foreach (var row in targets)
                {
                    double prev = FormatHelper.RoundQty(row.StockQty);
                    double delta = FormatHelper.RoundQty(-prev);

                    using (var up = _db.CreateCommand())
                    {
                        up.Transaction = tx;
                        up.CommandText = "UPDATE products SET stock_qty = 0, updated_at = datetime('now') WHERE id = @id;";
                        up.Parameters.AddWithValue("@id", row.Id);
                        up.ExecuteNonQuery();
                    }
                    using (var mv = _db.CreateCommand())
                    {
                        mv.Transaction = tx;
                        mv.CommandText = @"
INSERT INTO stock_movements (product_id, movement_type, quantity_delta, previous_stock, new_stock, reference_type, reference_id, user_id, user_name_snapshot, notes)
VALUES (@pid, 'adjustment', @d, @ps, 0, 'system_reset', NULL, @uid, @uname, 'Reset negative stock to 0');";
                        mv.Parameters.AddWithValue("@pid", row.Id);
                        mv.Parameters.AddWithValue("@d", delta);
                        mv.Parameters.AddWithValue("@ps", prev);
                        mv.Parameters.AddWithValue("@uid", actor.Id);
                        mv.Parameters.AddWithValue("@uname", actor.FullName);
                        mv.ExecuteNonQuery();
                    }
                }

                LogAudit(_db, tx, actor.Id, actor.Username, "RESET_NEGATIVE_STOCK", "product", "NEGATIVE", new { affectedCount = targets.Count });
                return targets.Count;
            });
        }
    }

    private static string EscapeLikePattern(string term) =>
        term.Replace("\\", "\\\\").Replace("%", "\\%").Replace("_", "\\_");

    public PaginatedInventoryStock ListInventoryStock(string? search = null, bool alertsOnly = false, int page = 1, int pageSize = 50)
    {
        pageSize = Math.Clamp(pageSize, 1, 200);
        page = Math.Max(1, page);

        lock (_sync)
        {
            var summary = new InventoryStockSummary();
            using (var sCmd = _db.CreateCommand())
            {
                sCmd.CommandText = @"
SELECT
  COALESCE(SUM(CASE WHEN stock_qty > 0 THEN ROUND(stock_qty * purchase_price_cents) ELSE 0 END), 0),
  COALESCE(SUM(CASE WHEN stock_qty > 0 THEN ROUND(stock_qty * unit_selling_price_cents) ELSE 0 END), 0),
  COALESCE(SUM(CASE WHEN stock_qty <= min_stock_qty THEN 1 ELSE 0 END), 0),
  COUNT(*)
FROM products;";
                using var sr = sCmd.ExecuteReader();
                if (sr.Read())
                {
                    summary.TotalCostValuationCents = sr.GetInt64(0);
                    summary.TotalRetailValuationCents = sr.GetInt64(1);
                    summary.LowStockCount = sr.GetInt32(2);
                    summary.TotalProducts = sr.GetInt32(3);
                }
            }

            var clauses = new List<string>();
            string? likeParam = null;
            if (alertsOnly) clauses.Add("p.stock_qty <= p.min_stock_qty");
            string cleanSearch = (search ?? string.Empty).Trim().ToLowerInvariant();
            if (!string.IsNullOrEmpty(cleanSearch))
            {
                likeParam = $"%{EscapeLikePattern(cleanSearch)}%";
                clauses.Add(@"(LOWER(p.name_fr) LIKE @q ESCAPE '\' OR LOWER(p.name_ar) LIKE @q ESCAPE '\'
                    OR LOWER(COALESCE(p.unit_barcode,'')) LIKE @q ESCAPE '\'
                    OR LOWER(COALESCE(p.pack_barcode,'')) LIKE @q ESCAPE '\'
                    OR EXISTS (SELECT 1 FROM product_barcodes pb WHERE pb.product_id = p.id AND LOWER(pb.barcode) LIKE @q ESCAPE '\'))");
            }

            string whereSql = clauses.Count > 0 ? "WHERE " + string.Join(" AND ", clauses) : "";
            int total;
            using (var cCmd = _db.CreateCommand())
            {
                cCmd.CommandText = $"SELECT COUNT(*) FROM products p {whereSql};";
                if (likeParam != null) cCmd.Parameters.AddWithValue("@q", likeParam);
                total = Convert.ToInt32(cCmd.ExecuteScalar());
            }

            int totalPages = Math.Max(1, (int)Math.Ceiling(total / (double)pageSize));
            int actualPage = Math.Min(page, totalPages);
            int offset = (actualPage - 1) * pageSize;

            var items = new List<InventoryStockItem>();
            using (var iCmd = _db.CreateCommand())
            {
                iCmd.CommandText = $@"
SELECT p.id, p.name_fr, p.name_ar, p.unit_barcode, p.pack_barcode,
       p.purchase_price_cents, p.unit_selling_price_cents, p.min_stock_qty,
       p.stock_qty, p.damaged_qty, p.allow_decimal, p.expiration_date
FROM products p
{whereSql}
ORDER BY p.id DESC
LIMIT @lim OFFSET @off;";
                if (likeParam != null) iCmd.Parameters.AddWithValue("@q", likeParam);
                iCmd.Parameters.AddWithValue("@lim", pageSize);
                iCmd.Parameters.AddWithValue("@off", offset);
                using var r = iCmd.ExecuteReader();
                while (r.Read())
                {
                    items.Add(new InventoryStockItem
                    {
                        Id = r.GetInt64(0),
                        NameFr = r.GetString(1),
                        NameAr = r.GetString(2),
                        UnitBarcode = r.IsDBNull(3) ? null : r.GetString(3),
                        PackBarcode = r.IsDBNull(4) ? null : r.GetString(4),
                        PurchasePriceCents = r.GetInt64(5),
                        UnitSellingPriceCents = r.GetInt64(6),
                        MinStockQty = r.GetDouble(7),
                        StockQty = r.GetDouble(8),
                        DamagedQty = r.GetDouble(9),
                        AllowDecimal = r.GetInt32(10) == 1,
                        ExpirationDate = r.IsDBNull(11) ? null : r.GetString(11),
                    });
                }
            }

            return new PaginatedInventoryStock
            {
                Summary = summary,
                Items = items,
                Total = total,
                Page = actualPage,
                PageSize = pageSize,
                TotalPages = totalPages,
            };
        }
    }

    public PaginatedStockMovements ListStockMovementsPage(long? productId = null, string? search = null, int page = 1, int pageSize = 50)
    {
        pageSize = Math.Clamp(pageSize, 1, 200);
        page = Math.Max(1, page);

        lock (_sync)
        {
            var clauses = new List<string>();
            if (productId.HasValue) clauses.Add("sm.product_id = @pid");
            string cleanSearch = (search ?? string.Empty).Trim().ToLowerInvariant();
            string? likeParam = null;
            if (!string.IsNullOrEmpty(cleanSearch))
            {
                likeParam = $"%{EscapeLikePattern(cleanSearch)}%";
                clauses.Add(@"(LOWER(p.name_fr) LIKE @q ESCAPE '\' OR LOWER(p.name_ar) LIKE @q ESCAPE '\'
                    OR LOWER(COALESCE(sm.user_name_snapshot,'')) LIKE @q ESCAPE '\'
                    OR LOWER(COALESCE(sm.notes,'')) LIKE @q ESCAPE '\')");
            }
            string whereSql = clauses.Count > 0 ? "WHERE " + string.Join(" AND ", clauses) : "";

            int total;
            using (var cCmd = _db.CreateCommand())
            {
                cCmd.CommandText = $"SELECT COUNT(*) FROM stock_movements sm JOIN products p ON p.id = sm.product_id {whereSql};";
                if (productId.HasValue) cCmd.Parameters.AddWithValue("@pid", productId.Value);
                if (likeParam != null) cCmd.Parameters.AddWithValue("@q", likeParam);
                total = Convert.ToInt32(cCmd.ExecuteScalar());
            }

            int totalPages = Math.Max(1, (int)Math.Ceiling(total / (double)pageSize));
            int actualPage = Math.Min(page, totalPages);
            int offset = (actualPage - 1) * pageSize;

            var items = new List<StockMovement>();
            using (var iCmd = _db.CreateCommand())
            {
                iCmd.CommandText = $@"
SELECT sm.id, sm.product_id, sm.movement_type, sm.quantity_delta, sm.previous_stock, sm.new_stock,
       sm.reference_type, sm.reference_id, sm.user_id, sm.user_name_snapshot, sm.notes, sm.created_at,
       p.name_fr, p.name_ar
FROM stock_movements sm
JOIN products p ON p.id = sm.product_id
{whereSql}
ORDER BY sm.id DESC
LIMIT @lim OFFSET @off;";
                if (productId.HasValue) iCmd.Parameters.AddWithValue("@pid", productId.Value);
                if (likeParam != null) iCmd.Parameters.AddWithValue("@q", likeParam);
                iCmd.Parameters.AddWithValue("@lim", pageSize);
                iCmd.Parameters.AddWithValue("@off", offset);
                using var r = iCmd.ExecuteReader();
                while (r.Read())
                {
                    items.Add(new StockMovement
                    {
                        Id = r.GetInt64(0),
                        ProductId = r.GetInt64(1),
                        MovementType = r.GetString(2),
                        QuantityDelta = r.GetDouble(3),
                        PreviousStock = r.GetDouble(4),
                        NewStock = r.GetDouble(5),
                        ReferenceType = r.IsDBNull(6) ? null : r.GetString(6),
                        ReferenceId = r.IsDBNull(7) ? null : r.GetInt64(7),
                        UserId = r.GetInt64(8),
                        UserNameSnapshot = r.GetString(9),
                        Notes = r.IsDBNull(10) ? null : r.GetString(10),
                        CreatedAt = r.GetString(11),
                        ProductNameFr = r.GetString(12),
                        ProductNameAr = r.GetString(13),
                    });
                }
            }

            return new PaginatedStockMovements
            {
                Items = items,
                Total = total,
                Page = actualPage,
                PageSize = pageSize,
                TotalPages = totalPages,
            };
        }
    }
}
