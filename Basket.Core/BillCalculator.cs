namespace Basket.Core;

public static class BillCalculator
{
    public static BillCalcResult Calculate(IReadOnlyList<CalcItem> items, int memberCount, decimal hstPercent, int? receiptTaxCents)
    {
        ArgumentNullException.ThrowIfNull(items);
        if (memberCount < 1)
        {
            throw new ArgumentOutOfRangeException(nameof(memberCount));
        }

        var personItemTotals = new int[memberCount];
        var personTaxTotals = new int[memberCount];
        var results = new List<ItemCalcResult>(items.Count);
        var unsplitItemIds = new List<int>();

        var lineCents = new int[items.Count];
        var hasHst = new bool[items.Count];
        var itemsCents = 0;
        var hstItemsCents = 0;

        for (var i = 0; i < items.Count; i++)
        {
            var item = items[i];
            if (item.Units is null)
            {
                throw new ArgumentNullException(nameof(items), "Item units cannot be null.");
            }

            if (item.Units.Length != memberCount)
            {
                throw new ArgumentException("Item units length must match member count.", nameof(items));
            }

            if (item.LineCents < 0)
            {
                throw new ArgumentOutOfRangeException(nameof(items), "Line amounts cannot be negative.");
            }

            for (var u = 0; u < item.Units.Length; u++)
            {
                if (item.Units[u] < 0)
                {
                    throw new ArgumentOutOfRangeException(nameof(items), "Units cannot be negative.");
                }
            }

            lineCents[i] = item.LineCents;
            hasHst[i] = item.HasHst;
            itemsCents = checked(itemsCents + item.LineCents);
            if (item.HasHst)
            {
                hstItemsCents = checked(hstItemsCents + item.LineCents);
            }
        }

        int[] itemTaxes;
        int unallocatedTaxCents;
        if (hstItemsCents > 0)
        {
            itemTaxes = TaxCalculator.AllocateBillTax(lineCents, hasHst, hstPercent, receiptTaxCents);
            unallocatedTaxCents = 0;
        }
        else
        {
            itemTaxes = new int[items.Count];
            unallocatedTaxCents = receiptTaxCents ?? 0;
        }

        var unsplitItemCents = 0;
        var unsplitTaxCents = 0;
        var taxCents = 0;

        for (var i = 0; i < items.Count; i++)
        {
            var item = items[i];
            var tax = itemTaxes[i];
            taxCents = checked(taxCents + tax);

            var unitsSum = 0;
            for (var u = 0; u < item.Units.Length; u++)
            {
                unitsSum += item.Units[u];
            }

            var isSplit = unitsSum > 0;
            PersonShare[] shares;
            if (isSplit)
            {
                shares = ItemSplitter.SplitItem(item.LineCents, tax, item.Units);
                for (var m = 0; m < memberCount; m++)
                {
                    personItemTotals[m] = checked(personItemTotals[m] + shares[m].ItemCents);
                    personTaxTotals[m] = checked(personTaxTotals[m] + shares[m].TaxCents);
                }
            }
            else
            {
                shares = new PersonShare[memberCount];
                unsplitItemIds.Add(item.ItemId);
                unsplitItemCents = checked(unsplitItemCents + item.LineCents);
                unsplitTaxCents = checked(unsplitTaxCents + tax);
            }

            results.Add(new ItemCalcResult(item.ItemId, tax, isSplit, shares));
        }

        var personTotals = new PersonShare[memberCount];
        var assignedCents = 0;
        var owedToPayerCents = 0;
        for (var m = 0; m < memberCount; m++)
        {
            var total = new PersonShare(personItemTotals[m], personTaxTotals[m]);
            personTotals[m] = total;
            assignedCents = checked(assignedCents + total.TotalCents);
            if (m > 0)
            {
                owedToPayerCents = checked(owedToPayerCents + total.TotalCents);
            }
        }

        var grandTotalCents = checked(itemsCents + taxCents);

        return new BillCalcResult(
            results,
            personTotals,
            unsplitItemIds,
            unsplitItemCents,
            unsplitTaxCents,
            itemsCents,
            taxCents,
            unallocatedTaxCents,
            grandTotalCents,
            assignedCents,
            owedToPayerCents);
    }
}
