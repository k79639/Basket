using Basket.Core;

namespace Basket.Core.Test;

public class BillCalculatorTests
{
    [Fact]
    public void Calculate_DemoBill_NoReceiptTax_ReturnsExpectedTotals()
    {
        var result = BillCalculator.Calculate(DemoItems(), 4, 13m, null);

        Assert.Equal(new[] { 0, 0, 221, 62, 97, 0 }, result.Items.Select(i => i.TaxCents).ToArray());
        Assert.Equal(380, result.TaxCents);
        Assert.Equal(4488, result.ItemsCents);
        Assert.Equal(4868, result.GrandTotalCents);
    }

    [Fact]
    public void Calculate_DemoBill_PersonTotalsAndSums()
    {
        var result = BillCalculator.Calculate(DemoItems(), 4, 13m, null);

        Assert.Equal(new PersonShare(1317, 121), result.PersonTotals[0]);
        Assert.Equal(new PersonShare(1541, 149), result.PersonTotals[1]);
        Assert.Equal(new PersonShare(816, 55), result.PersonTotals[2]);
        Assert.Equal(new PersonShare(814, 55), result.PersonTotals[3]);
        Assert.Equal(4868, result.AssignedCents);
        Assert.Equal(3430, result.OwedToPayerCents);
        Assert.Empty(result.UnsplitItemIds);
    }

    [Fact]
    public void Calculate_SparklingWater_Shares()
    {
        var result = BillCalculator.Calculate(DemoItems(), 4, 13m, null);
        var water = result.Items.Single(i => i.ItemId == 5);

        Assert.Equal(new[] { 499, 250, 0, 0 }, water.Shares.Select(s => s.ItemCents).ToArray());
        Assert.Equal(new[] { 65, 32, 0, 0 }, water.Shares.Select(s => s.TaxCents).ToArray());
    }

    [Fact]
    public void Calculate_UnsplitItem_ExcludedFromAssignment()
    {
        var items = DemoItems();
        items[3] = new CalcItem(4, 475, true, new[] { 0, 0, 0, 0 });

        var result = BillCalculator.Calculate(items, 4, 13m, null);
        var chips = result.Items.Single(i => i.ItemId == 4);

        Assert.Equal(new[] { 4 }, result.UnsplitItemIds.ToArray());
        Assert.Equal(475, result.UnsplitItemCents);
        Assert.Equal(62, result.UnsplitTaxCents);
        Assert.Equal(4331, result.AssignedCents);
        Assert.False(chips.IsSplit);
        Assert.All(chips.Shares, s => Assert.Equal(new PersonShare(0, 0), s));
    }

    [Fact]
    public void Calculate_WithReceiptTax_UsesReceiptTax()
    {
        var result = BillCalculator.Calculate(DemoItems(), 4, 13m, 381);

        Assert.Equal(381, result.TaxCents);
        Assert.Equal(381, result.Items.Sum(i => i.TaxCents));
    }

    [Fact]
    public void Calculate_NoTaxableItems_AllocatesNothingAndKeepsUnallocated()
    {
        var items = new[]
        {
            new CalcItem(1, 1000, false, new[] { 1, 0 }),
            new CalcItem(2, 500, false, new[] { 0, 1 })
        };

        var withReceipt = BillCalculator.Calculate(items, 2, 13m, 50);
        Assert.All(withReceipt.Items, i => Assert.Equal(0, i.TaxCents));
        Assert.Equal(0, withReceipt.TaxCents);
        Assert.Equal(50, withReceipt.UnallocatedTaxCents);

        var withoutReceipt = BillCalculator.Calculate(items, 2, 13m, null);
        Assert.Equal(0, withoutReceipt.UnallocatedTaxCents);
    }

    [Fact]
    public void Calculate_RemainderGoesToPayer()
    {
        var result = BillCalculator.Calculate(new[] { new CalcItem(1, 100, false, new[] { 1, 1, 1 }) }, 3, 13m, null);

        Assert.Equal(new PersonShare(34, 0), result.PersonTotals[0]);
        Assert.Equal(new PersonShare(33, 0), result.PersonTotals[1]);
        Assert.Equal(new PersonShare(33, 0), result.PersonTotals[2]);
    }

    [Fact]
    public void Calculate_EmptyItems_ReturnsZeros()
    {
        var result = BillCalculator.Calculate(Array.Empty<CalcItem>(), 3, 13m, null);

        Assert.Equal(3, result.PersonTotals.Length);
        Assert.All(result.PersonTotals, t => Assert.Equal(new PersonShare(0, 0), t));
        Assert.Equal(0, result.ItemsCents);
        Assert.Equal(0, result.TaxCents);
        Assert.Equal(0, result.GrandTotalCents);
        Assert.Equal(0, result.AssignedCents);
        Assert.Equal(0, result.OwedToPayerCents);
        Assert.Empty(result.Items);
        Assert.Empty(result.UnsplitItemIds);
    }

    [Fact]
    public void Calculate_Validation_Throws()
    {
        var item = new CalcItem(1, 100, false, new[] { 1, 0 });

        Assert.Throws<ArgumentNullException>(() => BillCalculator.Calculate(null!, 2, 13m, null));
        Assert.Throws<ArgumentOutOfRangeException>(() => BillCalculator.Calculate(new[] { item }, 0, 13m, null));
        Assert.Throws<ArgumentOutOfRangeException>(() => BillCalculator.Calculate(new[] { new CalcItem(1, -1, false, new[] { 1, 0 }) }, 2, 13m, null));
        Assert.Throws<ArgumentOutOfRangeException>(() => BillCalculator.Calculate(new[] { new CalcItem(1, 100, false, new[] { -1, 1 }) }, 2, 13m, null));
        Assert.Throws<ArgumentException>(() => BillCalculator.Calculate(new[] { new CalcItem(1, 100, false, new[] { 1 }) }, 2, 13m, null));
    }

    [Fact]
    public void Calculate_Invariants_HoldAcrossCases()
    {
        var cases = new[]
        {
            new[] { new CalcItem(1, 100, false, new[] { 1 }), new CalcItem(2, 200, true, new[] { 0 }) },
            new[] { new CalcItem(1, 333, false, new[] { 1, 1, 1 }), new CalcItem(2, 700, true, new[] { 2, 1, 0 }) },
            new[] { new CalcItem(1, 0, false, new[] { 1, 0, 0, 0 }), new CalcItem(2, 999, true, new[] { 0, 0, 0, 0 }) },
            new[] { new CalcItem(1, 101, true, new[] { 1, 1, 1, 1, 1 }), new CalcItem(2, 55, false, new[] { 3, 2, 0, 0, 0 }) }
        };

        for (var memberCount = 1; memberCount <= 5; memberCount++)
        {
            foreach (var template in cases)
            {
                var items = template.Select(t => new CalcItem(t.ItemId, t.LineCents, t.HasHst, MakeUnits(t.Units, memberCount))).ToList();
                foreach (int? receiptTax in new int?[] { null, 0, 37 })
                {
                    var result = BillCalculator.Calculate(items, memberCount, 13m, receiptTax);

                    Assert.Equal(result.GrandTotalCents, result.AssignedCents + result.UnsplitItemCents + result.UnsplitTaxCents);
                    Assert.Equal(result.AssignedCents, result.PersonTotals.Sum(p => p.TotalCents));
                    Assert.Equal(result.ItemsCents, result.Items.Sum(_ => 0) + items.Sum(i => i.LineCents));
                    Assert.Equal(result.TaxCents, result.Items.Sum(i => i.TaxCents));
                }
            }
        }
    }

    private static CalcItem[] DemoItems()
    {
        return new[]
        {
            new CalcItem(1, 549, false, new[] { 1, 1, 1, 1 }),
            new CalcItem(2, 599, false, new[] { 1, 1, 1, 1 }),
            new CalcItem(3, 1699, true, new[] { 1, 1, 1, 1 }),
            new CalcItem(4, 475, true, new[] { 0, 1, 0, 0 }),
            new CalcItem(5, 749, true, new[] { 4, 2, 0, 0 }),
            new CalcItem(6, 417, false, new[] { 1, 1, 1, 1 })
        };
    }

    private static int[] MakeUnits(int[] seed, int memberCount)
    {
        var units = new int[memberCount];
        for (var i = 0; i < memberCount; i++)
        {
            units[i] = i < seed.Length ? seed[i] : 0;
        }

        return units;
    }
}
