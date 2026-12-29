namespace Basket.Core;

public static class ListCategories
{
    private static readonly ListCategory[] AllValues =
    [
        ListCategory.Produce,
        ListCategory.Dairy,
        ListCategory.Meat,
        ListCategory.Bakery,
        ListCategory.Pantry,
        ListCategory.Frozen,
        ListCategory.Snacks,
        ListCategory.Drinks,
        ListCategory.Household,
        ListCategory.PersonalCare,
        ListCategory.Other
    ];

    public static IReadOnlyList<ListCategory> All => AllValues;

    public static string DisplayName(ListCategory category)
    {
        return category switch
        {
            ListCategory.Produce => "Produce",
            ListCategory.Dairy => "Dairy & eggs",
            ListCategory.Meat => "Meat & fish",
            ListCategory.Bakery => "Bakery",
            ListCategory.Pantry => "Pantry",
            ListCategory.Frozen => "Frozen",
            ListCategory.Snacks => "Snacks",
            ListCategory.Drinks => "Drinks",
            ListCategory.Household => "Household",
            ListCategory.PersonalCare => "Personal care",
            ListCategory.Other => "Other",
            _ => throw new ArgumentOutOfRangeException(nameof(category), category, "Unknown category.")
        };
    }

    public static bool TryParse(string? text, out ListCategory category)
    {
        category = default;
        if (string.IsNullOrWhiteSpace(text))
        {
            return false;
        }

        if (int.TryParse(text, out _))
        {
            return false;
        }

        if (!Enum.TryParse(text, ignoreCase: true, out ListCategory parsed))
        {
            return false;
        }

        if (!Enum.IsDefined(parsed))
        {
            return false;
        }

        category = parsed;
        return true;
    }
}
