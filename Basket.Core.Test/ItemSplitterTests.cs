using Basket.Core;

namespace Basket.Core.Test;

public class ItemSplitterTests
{
    [Fact]
    public void SplitItem_HstOnWeightedUnits_ReturnsExpectedShares()
    {
        var result = ItemSplitter.SplitItem(749, true, 13m, new[] { 2, 4, 0, 0 });

        Assert.Equal(new[]
        {
            new PersonShare(250, 32),
            new PersonShare(499, 65),
            new PersonShare(0, 0),
            new PersonShare(0, 0)
        }, result);
    }

    [Fact]
    public void SplitItem_HstOnSinglePerson_ReturnsExpectedShares()
    {
        var result = ItemSplitter.SplitItem(475, true, 13m, new[] { 0, 1, 0, 0 });

        Assert.Equal(new[]
        {
            new PersonShare(0, 0),
            new PersonShare(475, 62),
            new PersonShare(0, 0),
            new PersonShare(0, 0)
        }, result);
    }

    [Fact]
    public void SplitItem_HstOffThreePeople_SplitsItemAndNoTax()
    {
        var result = ItemSplitter.SplitItem(899, false, 13m, new[] { 1, 1, 1 });

        Assert.Equal(new[]
        {
            new PersonShare(300, 0),
            new PersonShare(300, 0),
            new PersonShare(299, 0)
        }, result);
    }

    [Fact]
    public void SplitItem_HstOnThreePeople_SplitsItemAndTax()
    {
        var result = ItemSplitter.SplitItem(899, true, 13m, new[] { 1, 1, 1 });

        Assert.Equal(new[]
        {
            new PersonShare(300, 39),
            new PersonShare(300, 39),
            new PersonShare(299, 39)
        }, result);
    }

    [Fact]
    public void SplitItem_HstOffFourPeople_SumExactAndMaxDifferenceOne()
    {
        var result = ItemSplitter.SplitItem(225, false, 13m, new[] { 1, 1, 1, 1 });

        var itemShares = result.Select(x => x.ItemCents).ToArray();
        Assert.Equal(225, itemShares.Sum());
        Assert.True(itemShares.Max() - itemShares.Min() <= 1);
        Assert.All(result, share => Assert.Equal(0, share.TaxCents));
    }

    [Fact]
    public void SplitItem_EmptyUnits_ThrowsArgumentException()
    {
        Assert.Throws<ArgumentException>(() => ItemSplitter.SplitItem(100, false, 13m, Array.Empty<int>()));
    }

    [Fact]
    public void SplitItem_AllZeroUnits_ThrowsArgumentException()
    {
        Assert.Throws<ArgumentException>(() => ItemSplitter.SplitItem(100, false, 13m, new[] { 0, 0, 0 }));
    }

    [Fact]
    public void SplitItem_NegativeUnit_ThrowsArgumentOutOfRangeException()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => ItemSplitter.SplitItem(100, false, 13m, new[] { 1, -1 }));
    }

    [Fact]
    public void SplitItem_NegativeItemCents_ThrowsArgumentOutOfRangeException()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => ItemSplitter.SplitItem(-1, false, 13m, new[] { 1, 1 }));
    }

    [Fact]
    public void SplitItem_RangeOfItemCents_SumsAreExact()
    {
        var unitSets = new[]
        {
            new[] { 1, 2, 3 },
            new[] { 1, 1, 1, 1, 1 }
        };

        for (var itemCents = 0; itemCents <= 400; itemCents++)
        {
            foreach (var units in unitSets)
            {
                foreach (var hasHst in new[] { false, true })
                {
                    var result = ItemSplitter.SplitItem(itemCents, hasHst, 13m, units);

                    Assert.Equal(units.Length, result.Length);
                    Assert.Equal(itemCents, result.Sum(x => x.ItemCents));

                    var expectedTax = hasHst ? TaxCalculator.CalculateTax(itemCents, 13m) : 0;
                    Assert.Equal(expectedTax, result.Sum(x => x.TaxCents));
                }
            }
        }
    }

    [Fact]
    public void SplitItem_WithExplicitTaxCents_ReturnsExpectedShares()
    {
        var result = ItemSplitter.SplitItem(749, 97, new[] { 2, 4, 0, 0 });

        Assert.Equal(new[]
        {
            new PersonShare(250, 32),
            new PersonShare(499, 65),
            new PersonShare(0, 0),
            new PersonShare(0, 0)
        }, result);
    }

    [Fact]
    public void SplitItem_WithZeroExplicitTaxCents_ReturnsExpectedShares()
    {
        var result = ItemSplitter.SplitItem(500, 0, new[] { 1, 1 });

        Assert.Equal(new[]
        {
            new PersonShare(250, 0),
            new PersonShare(250, 0)
        }, result);
    }

    [Fact]
    public void SplitItem_NegativeTaxCents_ThrowsArgumentOutOfRangeException()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => ItemSplitter.SplitItem(100, -1, new[] { 1, 1 }));
    }
}
