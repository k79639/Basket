using System.Globalization;

namespace Basket.Core;

public static class MoneyFormat
{
    public static string Dollars(int cents)
    {
        var abs = Math.Abs((long)cents);
        var dollars = abs / 100;
        var remainder = abs % 100;
        var formatted = string.Format(CultureInfo.InvariantCulture, "{0:N0}.{1:00}", dollars, remainder);

        return cents < 0 ? $"-${formatted}" : $"${formatted}";
    }

    public static string Plain(int cents)
    {
        var abs = Math.Abs((long)cents);
        var dollars = abs / 100;
        var remainder = abs % 100;
        var formatted = string.Format(CultureInfo.InvariantCulture, "{0}.{1:00}", dollars, remainder);

        return cents < 0 ? $"-{formatted}" : formatted;
    }
}
