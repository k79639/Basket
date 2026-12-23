namespace Basket.Core;

public static class MoneyParser
{
    private const int MaxCents = 99_999_999;

    public static bool TryParseCents(string? text, out int cents, bool allowNegative = false)
    {
        cents = 0;
        if (text is null)
        {
            return false;
        }

        var s = text.Trim();
        if (s.Length == 0)
        {
            return false;
        }

        var negative = false;
        if (s[0] == '-')
        {
            if (!allowNegative)
            {
                return false;
            }

            negative = true;
            s = s[1..];
        }

        if (s.Length == 0)
        {
            return false;
        }

        if (s[0] == '$')
        {
            s = s[1..];
        }

        if (s.Length == 0)
        {
            return false;
        }

        if (s.Contains(' ') || s.Contains('\t') || s.Contains('e') || s.Contains('E') || s.Contains('+'))
        {
            return false;
        }

        var firstDot = s.IndexOf('.');
        if (firstDot != s.LastIndexOf('.'))
        {
            return false;
        }

        string intPart;
        string fracPart;
        var hasDot = firstDot >= 0;
        if (hasDot)
        {
            intPart = s[..firstDot];
            fracPart = s[(firstDot + 1)..];
            if (fracPart.Length > 2)
            {
                return false;
            }
        }
        else
        {
            intPart = s;
            fracPart = string.Empty;
        }

        if (intPart.Length == 0 && fracPart.Length == 0)
        {
            return false;
        }

        if (!IsValidIntegerPart(intPart, hasDot))
        {
            return false;
        }

        if (!IsDigits(fracPart))
        {
            return false;
        }

        var intDigits = intPart.Replace(",", string.Empty);
        if (intDigits.Length == 0)
        {
            intDigits = "0";
        }

        if (!IsDigits(intDigits))
        {
            return false;
        }

        if (!TryParseNonNegativeInt(intDigits, out var dollars))
        {
            return false;
        }

        var fracCents = 0;
        if (fracPart.Length == 1)
        {
            fracCents = (fracPart[0] - '0') * 10;
        }
        else if (fracPart.Length == 2)
        {
            fracCents = ((fracPart[0] - '0') * 10) + (fracPart[1] - '0');
        }

        if (dollars > (MaxCents / 100))
        {
            return false;
        }

        long total = ((long)dollars * 100) + fracCents;
        if (total > MaxCents)
        {
            return false;
        }

        cents = (int)total;
        if (negative)
        {
            cents = -cents;
        }

        return true;
    }

    private static bool IsValidIntegerPart(string intPart, bool hasDot)
    {
        if (intPart.Length == 0)
        {
            return hasDot;
        }

        if (intPart.StartsWith(',') || intPart.EndsWith(','))
        {
            return false;
        }

        if (!intPart.Contains(','))
        {
            return IsDigits(intPart);
        }

        var groups = intPart.Split(',');
        if (groups.Length < 2)
        {
            return false;
        }

        if (groups[0].Length < 1 || groups[0].Length > 3 || !IsDigits(groups[0]))
        {
            return false;
        }

        for (var i = 1; i < groups.Length; i++)
        {
            if (groups[i].Length != 3 || !IsDigits(groups[i]))
            {
                return false;
            }
        }

        return true;
    }

    private static bool IsDigits(string value)
    {
        if (value.Length == 0)
        {
            return true;
        }

        for (var i = 0; i < value.Length; i++)
        {
            var c = value[i];
            if (c < '0' || c > '9')
            {
                return false;
            }
        }

        return true;
    }

    private static bool TryParseNonNegativeInt(string digits, out int value)
    {
        long result = 0;
        for (var i = 0; i < digits.Length; i++)
        {
            var c = digits[i];
            if (c < '0' || c > '9')
            {
                value = 0;
                return false;
            }

            result = (result * 10) + (c - '0');
            if (result > MaxCents)
            {
                value = 0;
                return false;
            }
        }

        value = (int)result;
        return true;
    }
}
