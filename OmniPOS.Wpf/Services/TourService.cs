using System;
using System.Collections.Generic;
using System.IO;
using System.Text.Json;
using OmniPOS.Wpf.Models;

namespace OmniPOS.Wpf.Services;

public sealed class TourStep
{
    public string Id { get; init; } = string.Empty;
    public NavPage? Page { get; init; }
    public string? RequiredPerm { get; init; }
    public string TitleFr { get; init; } = string.Empty;
    public string TitleAr { get; init; } = string.Empty;
    public string DescriptionFr { get; init; } = string.Empty;
    public string DescriptionAr { get; init; } = string.Empty;
}

public sealed class TourModule
{
    public string Id { get; init; } = string.Empty;
    public NavPage DefaultPage { get; init; }
    public string? RequiredPerm { get; init; }
    public string TitleFr { get; init; } = string.Empty;
    public string TitleAr { get; init; } = string.Empty;
    public string SubtitleFr { get; init; } = string.Empty;
    public string SubtitleAr { get; init; } = string.Empty;
    public List<TourStep> Steps { get; init; } = new();
}

public static class TourService
{
    private static string ProgressFilePath => Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
        "OmniPOS",
        "tour_progress.json");

    public static IReadOnlyList<TourModule> AllTours { get; } = new List<TourModule>
    {
        new()
        {
            Id = "welcome",
            DefaultPage = NavPage.Dashboard,
            TitleFr = "Visite guidée de bienvenue",
            TitleAr = "الجولة التعريفية بالنظام",
            SubtitleFr = "Découvrez l’interface OmniPOS Desktop et les modules accessibles selon votre rôle.",
            SubtitleAr = "تعرّف على واجهة OmniPOS Desktop والأقسام المتاحة حسب صلاحيات حسابك.",
            Steps = new List<TourStep>
            {
                new()
                {
                    Id = "welcome-sidebar",
                    TitleFr = "Menu de navigation latéral",
                    TitleAr = "القائمة الجانبية للتنقل",
                    DescriptionFr = "Naviguez rapidement entre les modules autorisés pour votre profil : Caisse POS, Produits, Stock, Factures et Rapports.",
                    DescriptionAr = "من هنا تنتقل بسرعة بين أقسام النظام المتاحة لصلاحياتك مثل نقطة البيع، المنتجات، المخزون، الفواتير والتقارير."
                },
                new()
                {
                    Id = "welcome-topbar",
                    TitleFr = "Langue, thème, session caisse & plein écran",
                    TitleAr = "اللغة، المظهر، حالة الصندوق وملء الشاشة",
                    DescriptionFr = "Basculez instantanément entre le français (LTR) et l’arabe (RTL), activez le mode sombre ou plein écran (F11) et vérifiez l'état de la caisse.",
                    DescriptionAr = "بدّل فوراً بين العربية (RTL) والفرنسية، فعّل الوضع الليلي أو وضع ملء الشاشة (F11)، وتابع رصيد الصندوق."
                },
                new()
                {
                    Id = "welcome-dashboard",
                    Page = NavPage.Dashboard,
                    RequiredPerm = PermissionKeys.DashboardView,
                    TitleFr = "Indicateurs clés de performance",
                    TitleAr = "مؤشرات الأداء المالي",
                    DescriptionFr = "Suivez le chiffre d’affaires, les retours, les ventes nettes, les achats payés, les dépenses et la marge brute par jour, session ou plage de dates.",
                    DescriptionAr = "راقب إجمالي المبيعات، المرتجعات، صافي المبيعات، المشتريات، المصاريف والربح الإجمالي حسب اليوم أو الجلسة أو الفترة."
                }
            }
        },
        new()
        {
            Id = "pos",
            DefaultPage = NavPage.Pos,
            RequiredPerm = PermissionKeys.PosSell,
            TitleFr = "Guide des ventes & Caisse (POS)",
            TitleAr = "جولة المبيعات ونقطة البيع (POS)",
            SubtitleFr = "Scan code-barres USB, tarifs unité/pack automatiques, file d'attente et encaissement.",
            SubtitleAr = "شرح مسح الباركود، تسعير الوحدة والحزمة التلقائي، قائمة الانتظار وإتمام البيع.",
            Steps = new List<TourStep>
            {
                new()
                {
                    Id = "pos-search",
                    Page = NavPage.Pos,
                    TitleFr = "Lecteur code-barres & recherche [F1]",
                    TitleAr = "قارئ الباركود والبحث السريع [F1]",
                    DescriptionFr = "Scannez le code-barres unité/pack avec votre douchette USB ou saisissez un nom d’article puis validez avec Entrée.",
                    DescriptionAr = "امسح باركود الوحدة أو الحزمة بقارئ USB أو اكتب اسم المنتج ثم اضغط Enter لإضافته تلقائياً إلى السلة."
                },
                new()
                {
                    Id = "pos-queue",
                    Page = NavPage.Pos,
                    TitleFr = "File d'attente & pavé numérique [F6 / F7]",
                    TitleAr = "قائمة الانتظار ولوحة المفاتيح الرقمية [F6 / F7]",
                    DescriptionFr = "Mettez une facture en attente avec [F6] pour servir un autre client, puis reprenez-la via [F7] sans perdre aucun article.",
                    DescriptionAr = "علّق الفاتورة مؤقتاً عبر [F6] لخدمة زبون آخر، ثم استرجعها عبر [F7] دون فقدان أي منتج."
                },
                new()
                {
                    Id = "pos-checkout",
                    Page = NavPage.Pos,
                    TitleFr = "Validation & Ticket thermique [F8 / F9]",
                    TitleAr = "إتمام البيع والطباعة الحرارية [F8 / F9]",
                    DescriptionFr = "Utilisez [F9] pour valider et afficher/imprimer le ticket (58mm/80mm), [F8] pour encaisser sans imprimer, ou [F4] pour vider.",
                    DescriptionAr = "استخدم [F9] للحفظ والطباعة الحرارية (58mm/80mm)، أو [F8] للحفظ السريع بدون طباعة، و[F4] لإفراغ السلة."
                }
            }
        },
        new()
        {
            Id = "products",
            DefaultPage = NavPage.Products,
            RequiredPerm = PermissionKeys.ProductsView,
            TitleFr = "Guide du catalogue produits",
            TitleAr = "جولة إدارة المنتجات",
            SubtitleFr = "Gestion unité/pack, codes-barres multiples, catégories et import/export CSV.",
            SubtitleAr = "إدارة الوحدة والحزمة، الباركود المتعدد، الفئات، واستيراد وتصدير CSV.",
            Steps = new List<TourStep>
            {
                new()
                {
                    Id = "products-catalog",
                    Page = NavPage.Products,
                    TitleFr = "Catalogue bilingue & codes-barres multiples",
                    TitleAr = "دليل المنتجات والباركود المتعدد",
                    DescriptionFr = "Configurez prix d'achat, prix unité, prix pack, codes-barres supplémentaires et date d'expiration pour chaque produit.",
                    DescriptionAr = "اضبط سعر الشراء، سعر الوحدة، سعر الحزمة، رموز الباركود الإضافية وتاريخ الصلاحية لكل منتج."
                },
                new()
                {
                    Id = "products-csv",
                    Page = NavPage.Products,
                    RequiredPerm = PermissionKeys.ProductsManage,
                    TitleFr = "Importation & Exportation CSV en masse",
                    TitleAr = "استيراد وتصدير CSV الجماعي",
                    DescriptionFr = "Importez des milliers de références CSV avec détection automatique du séparateur (; ou ,) et création des catégories manquantes.",
                    DescriptionAr = "استورد آلاف المنتجات من ملفات CSV مع التعرف التلقائي على الفواصل وإنشاء الفئات الناقصة."
                }
            }
        },
        new()
        {
            Id = "inventory",
            DefaultPage = NavPage.Inventory,
            RequiredPerm = PermissionKeys.InventoryView,
            TitleFr = "Guide de gestion du stock",
            TitleAr = "جولة مراقبة المخزون",
            SubtitleFr = "Valorisation du stock, seuils d'alerte et journal permanent des mouvements.",
            SubtitleAr = "تقييم المخزون، تنبيهات النقص، وسجل حركات المخزون الدائم.",
            Steps = new List<TourStep>
            {
                new()
                {
                    Id = "inventory-ledger",
                    Page = NavPage.Inventory,
                    TitleFr = "Stock actuel & Journal des mouvements",
                    TitleAr = "المخزون الحالي وسجل الحركات",
                    DescriptionFr = "Suivez la valorisation coût/vente et enregistrez des entrées, sorties, corrections d'inventaire, pertes ou avaries.",
                    DescriptionAr = "تابع قيمة المخزون بالتكلفة وسعر البيع وسجّل تعديلات الجرد والتالف والمفقود بتتبع كامل للمستخدم."
                }
            }
        },
        new()
        {
            Id = "invoices",
            DefaultPage = NavPage.Invoices,
            RequiredPerm = PermissionKeys.InvoicesView,
            TitleFr = "Guide des factures de vente",
            TitleAr = "جولة الفواتير والوصولات",
            SubtitleFr = "Consultation des factures encaissées et réimpression thermique.",
            SubtitleAr = "البحث في فواتير البيع وإعادة طباعة الوصولات الحرارية.",
            Steps = new List<TourStep>
            {
                new()
                {
                    Id = "invoices-reprint",
                    Page = NavPage.Invoices,
                    TitleFr = "Aperçu & Réimpression thermique",
                    TitleAr = "معاينة وإعادة طباعة الوصل",
                    DescriptionFr = "Recherchez par numéro de facture ou nom du caissier, consultez les lignes exactes et réimprimez le ticket 58mm ou 80mm.",
                    DescriptionAr = "ابحث برقم الفاتورة أو اسم الكاشير، راجع التفاصيل، وأعد طباعة الوصل بمقاس 58mm أو 80mm."
                }
            }
        },
        new()
        {
            Id = "reports",
            DefaultPage = NavPage.Reports,
            RequiredPerm = PermissionKeys.ReportsView,
            TitleFr = "Guide des rapports & export Excel",
            TitleAr = "جولة التقارير وتصدير Excel",
            SubtitleFr = "Analyse des ventes, bénéfices, achats, dépenses et sessions de caisse.",
            SubtitleAr = "تحليل المبيعات والأرباح والمشتريات والمصاريف وجلسات الصندوق.",
            Steps = new List<TourStep>
            {
                new()
                {
                    Id = "reports-analytics",
                    Page = NavPage.Reports,
                    TitleFr = "Rapports 7 onglets & Export Excel (.xlsx)",
                    TitleAr = "7 تبويبات تحليلية وتصدير Excel",
                    DescriptionFr = "Filtrez par dates, catégorie et fournisseur, inspectez chaque session de caisse et exportez toutes les feuilles vers Excel (.xlsx).",
                    DescriptionAr = "صفِّ حسب التاريخ والفئة والمورد، راجع تفاصيل كل جلسة صندوق، وصدّر جميع الأوراق إلى Excel."
                }
            }
        }
    };

    public static List<TourStep> GetStepsForUser(TourModule tour, Func<string, bool> hasPerm)
    {
        var result = new List<TourStep>();
        foreach (var s in tour.Steps)
        {
            if (string.IsNullOrEmpty(s.RequiredPerm) || hasPerm(s.RequiredPerm))
                result.Add(s);
        }
        return result;
    }

    public static HashSet<string> LoadCompletedTourIds()
    {
        try
        {
            if (!File.Exists(ProgressFilePath)) return new HashSet<string>(StringComparer.Ordinal);
            var list = JsonSerializer.Deserialize<List<string>>(File.ReadAllText(ProgressFilePath));
            return list != null ? new HashSet<string>(list, StringComparer.Ordinal) : new HashSet<string>(StringComparer.Ordinal);
        }
        catch
        {
            return new HashSet<string>(StringComparer.Ordinal);
        }
    }

    public static void MarkTourCompleted(string tourId)
    {
        try
        {
            var set = LoadCompletedTourIds();
            set.Add(tourId);
            string? dir = Path.GetDirectoryName(ProgressFilePath);
            if (!string.IsNullOrEmpty(dir)) Directory.CreateDirectory(dir);
            File.WriteAllText(ProgressFilePath, JsonSerializer.Serialize(set));
        }
        catch { /* ignore local preference failure */ }
    }

    public static void ResetProgress()
    {
        try
        {
            if (File.Exists(ProgressFilePath)) File.Delete(ProgressFilePath);
        }
        catch { /* ignore */ }
    }
}
