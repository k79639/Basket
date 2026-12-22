namespace Basket.Core;

public static class ItemSplitter
{
    public static PersonShare[] SplitItem(int itemCents, bool hasHst, decimal hstPercent, int[] units)
    {
        if (itemCents < 0)
        {
            throw new ArgumentOutOfRangeException(nameof(itemCents));
        }

        var taxCents = hasHst ? TaxCalculator.CalculateTax(itemCents, hstPercent) : 0;
        return SplitItem(itemCents, taxCents, units);
    }

    public static PersonShare[] SplitItem(int itemCents, int taxCents, int[] units)
    {
        if (itemCents < 0)
        {
            throw new ArgumentOutOfRangeException(nameof(itemCents));
        }

        if (taxCents < 0)
        {
            throw new ArgumentOutOfRangeException(nameof(taxCents));
        }

        if (units.Length == 0)
        {
            throw new ArgumentException("Units must not be empty.", nameof(units));
        }

        long unitsSum = 0;
        for (var i = 0; i < units.Length; i++)
        {
            if (units[i] < 0)
            {
                throw new ArgumentOutOfRangeException(nameof(units));
            }

            unitsSum += units[i];
        }

        if (unitsSum == 0)
        {
            throw new ArgumentException("At least one unit must be greater than zero.", nameof(units));
        }

        var itemShares = TaxCalculator.AllocateProportionally(units, itemCents);
        var taxShares = TaxCalculator.AllocateProportionally(units, taxCents);

        var result = new PersonShare[units.Length];
        for (var i = 0; i < units.Length; i++)
        {
            result[i] = new PersonShare(itemShares[i], taxShares[i]);
        }

        return result;
    }
}
