using System;
using System.Globalization;
using OmniPOS.Wpf.Models;

namespace OmniPOS.Wpf.Core;

public static class FormatHelper
{
    private static readonly CultureInfo FrenchDz = CultureInfo.GetCultureInfo("fr-DZ");
    private static readonly CultureInfo ArabicDz = CultureInfo.GetCultureInfo("ar-DZ");

    public static double RoundQty(double val) => Math.Round(val * 1000.0, MidpointRounding.AwayFromZero) / 1000.0;

    public static string TodayIso() => DateTime.UtcNow.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);

    public static string FormatDzd(long cents, AppLanguage lang = AppLanguage.Fr, string currency = "DZD")
    {
        decimal value = cents / 100m;
        var culture = lang == AppLanguage.Ar ? ArabicDz : FrenchDz;
        string formatted = value.ToString("N2", culture);
        if (string.Equals(currency, "DZD", StringComparison.OrdinalIgnoreCase))
        {
            return lang == AppLanguage.Ar ? $"{formatted} د.ج" : $"{formatted} DA";
        }
        return $"{formatted} {currency}";
    }

    public static string CentsToInput(long? cents)
    {
        if (cents == null) return string.Empty;
        decimal value = Math.Round(cents.Value / 100m, 2, MidpointRounding.AwayFromZero);
        if (value == 0m) return "0";
        return value.ToString("0.##", CultureInfo.InvariantCulture);
    }

    public static long InputToCents(string? val)
    {
        if (string.IsNullOrWhiteSpace(val)) return 0;
        string normalized = val.Trim().Replace(',', '.');
        if (decimal.TryParse(normalized, NumberStyles.Any, CultureInfo.InvariantCulture, out decimal num))
        {
            return (long)Math.Round(num * 100m, MidpointRounding.AwayFromZero);
        }
        return 0;
    }

    public static bool TryParseDouble(string? val, out double result)
    {
        result = 0;
        if (string.IsNullOrWhiteSpace(val)) return false;
        string normalized = val.Trim().Replace(',', '.');
        return double.TryParse(normalized, NumberStyles.Any, CultureInfo.InvariantCulture, out result) && double.IsFinite(result);
    }

    public static string FormatQty(double qty)
    {
        double rounded = RoundQty(qty);
        if (Math.Abs(rounded - Math.Truncate(rounded)) < 1e-9)
        {
            return ((long)Math.Truncate(rounded)).ToString(CultureInfo.InvariantCulture);
        }
        return rounded.ToString("0.###", CultureInfo.InvariantCulture);
    }

    public static string FormatDateTime(string? ts, AppLanguage lang = AppLanguage.Fr)
    {
        if (string.IsNullOrWhiteSpace(ts)) return "—";
        string normalized = ts.Contains('T') ? ts : ts.Replace(' ', 'T') + "Z";
        if (DateTimeOffset.TryParse(normalized, CultureInfo.InvariantCulture, DateTimeStyles.AssumeUniversal, out var dto))
        {
            var local = dto.ToLocalTime().DateTime;
            var culture = lang == AppLanguage.Ar ? ArabicDz : FrenchDz;
            return local.ToString("g", culture);
        }
        return ts;
    }
}
