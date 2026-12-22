using Basket.Core;

namespace Basket.Core.Test;

public class MemberBillBuilderTests
{
    private static IReadOnlyList<ItemInput> SampleItems()
    {
        return
        [
            new ItemInput(1, 1, "Milk", false, 1, 1, 549,
            [
                new ShareInput("A", 1, 138, 0),
                new ShareInput("B", 1, 137, 0),
                new ShareInput("C", 1, 137, 0),
                new ShareInput("D", 1, 137, 0)
            ]),
            new ItemInput(2, 2, "Chips", true, 1, 1, 475,
            [
                new ShareInput("B", 1, 475, 62)
            ]),
            new ItemInput(3, 3, "Water", true, 1, 6, 749,
            [
                new ShareInput("A", 4, 499, 65),
                new ShareInput("B", 2, 250, 32)
            ])
        ];
    }

    [Fact]
    public void Build_ViewAsB_SplitsAndOnlyYoursAsExpected()
    {
        var result = MemberBillBuilder.Build(SampleItems(), "B", 4);

        Assert.Equal(2, result.Split.Count);
        Assert.Single(result.OnlyYours);

        var milk = result.Split[0];
        Assert.Equal("Milk", milk.Name);
        Assert.Equal(137, milk.ItemCents);
        Assert.Equal(0, milk.TaxCents);
        Assert.Equal(137, milk.TotalCents);
        Assert.Equal(1, milk.MyUnits);
        Assert.Equal(4, milk.TotalUnits);
        Assert.True(milk.IsEveryone);
        Assert.Equal(new[] { "A", "C", "D" }, milk.OtherUserIds);

        var water = result.Split[1];
        Assert.Equal("Water", water.Name);
        Assert.Equal(250, water.ItemCents);
        Assert.Equal(32, water.TaxCents);
        Assert.Equal(282, water.TotalCents);
        Assert.Equal(2, water.MyUnits);
        Assert.Equal(6, water.TotalUnits);
        Assert.False(water.IsEveryone);
        Assert.Equal(new[] { "A" }, water.OtherUserIds);

        var chips = result.OnlyYours[0];
        Assert.Equal("Chips", chips.Name);
        Assert.Equal(475, chips.ItemCents);
        Assert.Equal(62, chips.TaxCents);
        Assert.Equal(537, chips.TotalCents);
    }

    [Fact]
    public void Build_ViewAsB_TotalsAreCorrect()
    {
        var result = MemberBillBuilder.Build(SampleItems(), "B", 4);

        Assert.Equal(475, result.OnlyYoursItemCents);
        Assert.Equal(62, result.OnlyYoursTaxCents);
        Assert.Equal(387, result.SplitItemCents);
        Assert.Equal(32, result.SplitTaxCents);
        Assert.Equal(862, result.ItemCents);
        Assert.Equal(94, result.TaxCents);
        Assert.Equal(956, result.TotalCents);
    }

    [Fact]
    public void Build_ViewAsA_HasOnlySplitLines()
    {
        var result = MemberBillBuilder.Build(SampleItems(), "A", 4);

        Assert.Equal(2, result.Split.Count);
        Assert.Empty(result.OnlyYours);
        Assert.Equal(637, result.ItemCents);
        Assert.Equal(65, result.TaxCents);
        Assert.Equal(702, result.TotalCents);
    }

    [Fact]
    public void Build_ViewAsD_HasOnlyMilk()
    {
        var result = MemberBillBuilder.Build(SampleItems(), "D", 4);

        var line = Assert.Single(result.Split);
        Assert.Empty(result.OnlyYours);
        Assert.Equal("Milk", line.Name);
        Assert.Equal(137, line.TotalCents);
    }

    [Fact]
    public void Build_UserWithNoShares_ReturnsEmptyTotals()
    {
        var result = MemberBillBuilder.Build(SampleItems(), "Z", 4);

        Assert.Empty(result.OnlyYours);
        Assert.Empty(result.Split);
        Assert.Equal(0, result.OnlyYoursItemCents);
        Assert.Equal(0, result.OnlyYoursTaxCents);
        Assert.Equal(0, result.SplitItemCents);
        Assert.Equal(0, result.SplitTaxCents);
        Assert.Equal(0, result.ItemCents);
        Assert.Equal(0, result.TaxCents);
        Assert.Equal(0, result.TotalCents);
    }

    [Fact]
    public void Build_ZeroUnitShare_IsIgnored()
    {
        var items = new[]
        {
            new ItemInput(1, 1, "Milk", false, 1, 1, 100,
            [
                new ShareInput("A", 0, 0, 0),
                new ShareInput("B", 1, 100, 0)
            ])
        };

        var result = MemberBillBuilder.Build(items, "A", 2);

        Assert.Empty(result.OnlyYours);
        Assert.Empty(result.Split);
        Assert.Equal(0, result.TotalCents);
    }

    [Fact]
    public void Build_MemberCountOne_SingleParticipantIsOnlyYoursAndNotEveryone()
    {
        var items = new[]
        {
            new ItemInput(1, 1, "Milk", false, 1, 1, 100,
            [
                new ShareInput("A", 1, 100, 0)
            ])
        };

        var result = MemberBillBuilder.Build(items, "A", 1);

        var line = Assert.Single(result.OnlyYours);
        Assert.Empty(result.Split);
        Assert.False(line.IsEveryone);
        Assert.Equal(100, line.TotalCents);
    }

    [Fact]
    public void Build_MemberCountZero_Throws()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => MemberBillBuilder.Build(SampleItems(), "A", 0));
    }

    [Fact]
    public void Build_NullItems_Throws()
    {
        Assert.Throws<ArgumentNullException>(() => MemberBillBuilder.Build(null!, "A", 1));
    }
}
