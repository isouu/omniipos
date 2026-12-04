using System;
using System.Globalization;
using System.Windows;
using System.Windows.Data;
using OmniPOS.Wpf.Core;
using OmniPOS.Wpf.Localization;
using OmniPOS.Wpf.Models;

namespace OmniPOS.Wpf.Converters;

public sealed class BoolToVisibilityConverter : IValueConverter
{
    public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
    {
        bool flag = value is bool b && b;
        if (parameter?.ToString() == "invert") flag = !flag;
        return flag ? Visibility.Visible : Visibility.Collapsed;
    }

    public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture) =>
        value is Visibility v && v == Visibility.Visible;
}

public sealed class NullToVisibilityConverter : IValueConverter
{
    public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
    {
        bool hasValue = value != null && !(value is string s && string.IsNullOrWhiteSpace(s));
        if (parameter?.ToString() == "invert") hasValue = !hasValue;
        return hasValue ? Visibility.Visible : Visibility.Collapsed;
    }

    public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture) =>
        Binding.DoNothing;
}

public sealed class CountToVisibilityConverter : IValueConverter
{
    public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
    {
        int count = value is int i ? i : 0;
        bool visible = count > 0;
        if (parameter?.ToString() == "invert") visible = !visible;
        return visible ? Visibility.Visible : Visibility.Collapsed;
    }

    public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture) =>
        Binding.DoNothing;
}

public sealed class CentsToDzdConverter : IValueConverter
{
    public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
    {
        long cents = value switch
        {
            long l => l,
            int i => i,
            double d => (long)d,
            _ => 0L
        };
        return FormatHelper.FormatDzd(cents, TranslationService.Instance.CurrentLanguage);
    }

    public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture) =>
        FormatHelper.InputToCents(value?.ToString());
}

public sealed class QtyConverter : IValueConverter
{
    public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
    {
        double qty = value switch
        {
            double d => d,
            float f => f,
            int i => i,
            long l => l,
            _ => 0
        };
        return FormatHelper.FormatQty(qty);
    }

    public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture) =>
        FormatHelper.TryParseDouble(value?.ToString(), out double r) ? r : 0;
}

public sealed class DateTimeFormatConverter : IValueConverter
{
    public object Convert(object value, Type targetType, object parameter, CultureInfo culture) =>
        FormatHelper.FormatDateTime(value?.ToString(), TranslationService.Instance.CurrentLanguage);

    public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture) =>
        Binding.DoNothing;
}

public sealed class LocalizedProductNameConverter : IValueConverter
{
    public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
    {
        var lang = TranslationService.Instance.CurrentLanguage;
        return value switch
        {
            Product p => lang == AppLanguage.Ar && !string.IsNullOrWhiteSpace(p.NameAr) ? p.NameAr : p.NameFr,
            InventoryStockItem i => lang == AppLanguage.Ar && !string.IsNullOrWhiteSpace(i.NameAr) ? i.NameAr : i.NameFr,
            BestSellingItem b => lang == AppLanguage.Ar && !string.IsNullOrWhiteSpace(b.NameAr) ? b.NameAr : b.NameFr,
            LowStockAlertItem l => lang == AppLanguage.Ar && !string.IsNullOrWhiteSpace(l.NameAr) ? l.NameAr : l.NameFr,
            ExpiringAlertItem e => lang == AppLanguage.Ar && !string.IsNullOrWhiteSpace(e.NameAr) ? e.NameAr : e.NameFr,
            SalesByProductRow s => lang == AppLanguage.Ar && !string.IsNullOrWhiteSpace(s.NameAr) ? s.NameAr : s.NameFr,
            SalesByCategoryRow sc => lang == AppLanguage.Ar && !string.IsNullOrWhiteSpace(sc.CategoryAr) ? sc.CategoryAr : sc.CategoryFr,
            InventoryValuationRow v => lang == AppLanguage.Ar && !string.IsNullOrWhiteSpace(v.NameAr) ? v.NameAr : v.NameFr,
            Category c => lang == AppLanguage.Ar && !string.IsNullOrWhiteSpace(c.NameAr) ? c.NameAr : c.NameFr,
            _ => value?.ToString() ?? string.Empty
        };
    }

    public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture) =>
        Binding.DoNothing;
}

public sealed class RoleLabelConverter : IValueConverter
{
    public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
    {
        if (value is UserRole role) return TranslationService.Instance.T.GetRoleLabel(role);
        return value?.ToString() ?? string.Empty;
    }

    public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture) =>
        Binding.DoNothing;
}

public sealed class MovementTypeLabelConverter : IValueConverter
{
    public object Convert(object value, Type targetType, object parameter, CultureInfo culture) =>
        TranslationService.Instance.T.GetMovementTypeLabel(value?.ToString() ?? string.Empty);

    public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture) =>
        Binding.DoNothing;
}

public sealed class ExpenseCategoryLabelConverter : IValueConverter
{
    public object Convert(object value, Type targetType, object parameter, CultureInfo culture) =>
        TranslationService.Instance.T.GetExpenseCategoryLabel(value?.ToString() ?? string.Empty);

    public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture) =>
        Binding.DoNothing;
}

public sealed class PurchaseStatusLabelConverter : IValueConverter
{
    public object Convert(object value, Type targetType, object parameter, CultureInfo culture) =>
        TranslationService.Instance.T.GetPurchaseStatusLabel(value?.ToString() ?? string.Empty);

    public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture) =>
        Binding.DoNothing;
}

public sealed class ChartBarHeightConverter : IMultiValueConverter
{
    public object Convert(object[] values, Type targetType, object parameter, CultureInfo culture)
    {
        if (values.Length < 2) return 4.0;
        double val = System.Convert.ToDouble(values[0] ?? 0L);
        double max = System.Convert.ToDouble(values[1] ?? 1L);
        double maxHeight = parameter != null && double.TryParse(parameter.ToString(), out double mh) ? mh : 140.0;
        if (max <= 0 || val <= 0) return 4.0;
        return Math.Max(6.0, (val / max) * maxHeight);
    }

    public object[] ConvertBack(object value, Type[] targetTypes, object parameter, CultureInfo culture) =>
        throw new NotSupportedException();
}
