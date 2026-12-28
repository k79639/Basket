using Basket.Core;

namespace Basket.Services;

public static class ReceiptFormParser
{
    public static bool TryParse(
        string? subtotal,
        string? tax,
        string? total,
        out int subtotalCents,
        out int taxCents,
        out int totalCents,
        out Dictionary<string, string> errors)
    {
        errors = new Dictionary<string, string>();
        subtotalCents = ParseOne(subtotal, "subtotal", errors);
        taxCents = ParseOne(tax, "tax", errors);
        totalCents = ParseOne(total, "total", errors);
        return errors.Count == 0;
    }

    private static int ParseOne(string? text, string key, Dictionary<string, string> errors)
    {
        if (string.IsNullOrWhiteSpace(text))
        {
            errors[key] = "Type this number from the receipt.";
            return 0;
        }

        if (!MoneyParser.TryParseCents(text, out var cents))
        {
            errors[key] = "Type an amount like 12.50.";
            return 0;
        }

        return cents;
    }
}
