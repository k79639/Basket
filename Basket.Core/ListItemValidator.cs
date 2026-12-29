using System.Globalization;

namespace Basket.Core;

public static class ListItemValidator
{
    public static bool TryNormalize(string? name, string? quantity, string? category, out ListItemInput? item, out Dictionary<string, string> errors)
    {
        errors = new Dictionary<string, string>(StringComparer.Ordinal);
        var normalizedName = NormalizeText(name);
        var normalizedQuantity = NormalizeText(quantity);

        if (normalizedName.Length == 0)
        {
            errors["name"] = "Type the item name.";
        }
        else if (normalizedName.Length > 100)
        {
            errors["name"] = "Keep the name under 100 characters.";
        }
        else if (HasControlCharacter(normalizedName))
        {
            errors["name"] = "Use letters, numbers and normal punctuation.";
        }

        string? finalQuantity = null;
        if (normalizedQuantity.Length == 0)
        {
            finalQuantity = null;
        }
        else if (normalizedQuantity.Length > 30)
        {
            errors["quantity"] = "Keep the quantity under 30 characters.";
        }
        else if (HasControlCharacter(normalizedQuantity))
        {
            errors["quantity"] = "Use letters, numbers and normal punctuation.";
        }
        else
        {
            finalQuantity = normalizedQuantity;
        }

        if (!ListCategories.TryParse(category, out var parsedCategory))
        {
            errors["category"] = "Pick a category.";
        }

        if (errors.Count > 0)
        {
            item = null;
            return false;
        }

        item = new ListItemInput(normalizedName, finalQuantity, parsedCategory);
        return true;
    }

    public static string DuplicateKey(string? name)
    {
        var normalized = NormalizeText(name);
        if (normalized.Length == 0)
        {
            return string.Empty;
        }

        return normalized.ToLower(CultureInfo.InvariantCulture);
    }

    private static string NormalizeText(string? value)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            return string.Empty;
        }

        var trimmed = value.Trim();
        var buffer = new System.Text.StringBuilder(trimmed.Length);
        var previousWasWhitespace = false;

        foreach (var ch in trimmed)
        {
            if (char.IsWhiteSpace(ch))
            {
                if (!previousWasWhitespace)
                {
                    buffer.Append(' ');
                    previousWasWhitespace = true;
                }

                continue;
            }

            buffer.Append(ch);
            previousWasWhitespace = false;
        }

        return buffer.ToString();
    }

    private static bool HasControlCharacter(string value)
    {
        foreach (var ch in value)
        {
            if (char.IsControl(ch) && !char.IsWhiteSpace(ch))
            {
                return true;
            }
        }

        return false;
    }
}
