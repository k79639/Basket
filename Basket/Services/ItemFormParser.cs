using System.Globalization;
using Basket.Core;

namespace Basket.Services;

public static class ItemFormParser
{
    public static bool TryParse(string? name, string? quantity, string? unitsPerPack, string? price, bool hasHst, out NewItem? item, out Dictionary<string, string> errors)
    {
        errors = new Dictionary<string, string>();
        item = null;

        var parsedName = (name ?? string.Empty).Trim();
        if (parsedName.Length == 0)
        {
            errors["name"] = "Type the item name.";
        }
        else if (parsedName.Length > 200)
        {
            errors["name"] = "Keep the name under 200 characters.";
        }

        var quantityOk = TryParseWholeNumber(quantity, 1, out var parsedQuantity);
        if (!quantityOk)
        {
            errors["quantity"] = "Use a whole number from 1 to 999.";
        }

        var unitsOk = TryParseWholeNumber(unitsPerPack, 1, out var parsedUnitsPerPack);
        if (!unitsOk)
        {
            errors["unitsPerPack"] = "Use a whole number from 1 to 999.";
        }
        else if (quantityOk && ((long)parsedQuantity * parsedUnitsPerPack) > 999)
        {
            errors["unitsPerPack"] = "Quantity times units per pack must be 999 or less.";
        }

        var parsedPriceCents = 0;
        if (string.IsNullOrWhiteSpace(price))
        {
            errors["price"] = "Type the price from the right side of the receipt line.";
        }
        else if (!MoneyParser.TryParseCents(price, out parsedPriceCents))
        {
            errors["price"] = "Type an amount like 12.50.";
        }

        if (errors.Count > 0)
        {
            return false;
        }

        item = new NewItem(parsedName, null, parsedQuantity, parsedUnitsPerPack, parsedPriceCents, hasHst);
        return true;
    }

    private static bool TryParseWholeNumber(string? text, int defaultValue, out int value)
    {
        var s = (text ?? string.Empty).Trim();
        if (s.Length == 0)
        {
            value = defaultValue;
            return true;
        }

        if (s.Length > 3)
        {
            value = 0;
            return false;
        }

        for (var i = 0; i < s.Length; i++)
        {
            var c = s[i];
            if (c < '0' || c > '9')
            {
                value = 0;
                return false;
            }
        }

        if (!int.TryParse(s, NumberStyles.None, CultureInfo.InvariantCulture, out value))
        {
            value = 0;
            return false;
        }

        if (value < 1 || value > 999)
        {
            value = 0;
            return false;
        }

        return true;
    }
}
