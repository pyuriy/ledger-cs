using System.Globalization;
using System.Text.RegularExpressions;

namespace Ledger;

static class Money
{
    static readonly CultureInfo Cad = CultureInfo.GetCultureInfo("en-CA");

    public static bool TryParse(string input, out int cents)
    {
        cents = 0;
        var cleaned = input.Trim().Replace("$", "").Replace(",", "").Replace(" ", "");
        if (!Regex.IsMatch(cleaned, @"^\d+(\.\d{0,2})?$")) return false;
        var parts = cleaned.Split('.');
        if (parts[0].Length is 0 or > 7) return false;
        var frac = ((parts.Length > 1 ? parts[1] : "") + "00")[..2];
        if (!int.TryParse(parts[0], NumberStyles.None, CultureInfo.InvariantCulture, out var whole)) return false;
        if (!int.TryParse(frac, NumberStyles.None, CultureInfo.InvariantCulture, out var part)) return false;
        var value = whole * 100 + part;
        if (value <= 0 || value > 999_999_999) return false;
        cents = value;
        return true;
    }

    public static string Format(int cents)
    {
        var abs = Math.Abs(cents);
        var text = (abs / 100m).ToString("C2", Cad);
        return cents < 0 ? "−" + text : text;
    }

    public static string Signed(int cents, string kind)
    {
        var body = Format(Math.Abs(cents));
        return kind == "income" ? "+" + body : "−" + body.TrimStart('−');
    }

    public static string Input(int cents)
    {
        var abs = Math.Abs(cents);
        return string.Format(CultureInfo.InvariantCulture, "{0}.{1:00}", abs / 100, abs % 100);
    }

    public static bool IsDate(string value)
    {
        if (!DateTime.TryParseExact(value, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out var date))
            return false;
        return date.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture) == value;
    }

    public static string Today() => DateTime.Now.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);

    public static string MonthKey(DateTime month) => month.ToString("yyyy-MM", CultureInfo.InvariantCulture);

    public static string MonthLabel(DateTime month) => month.ToString("MMMM yyyy", CultureInfo.GetCultureInfo("en-CA"));
}
