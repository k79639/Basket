using Basket.Core;
using Basket.Services;

namespace Basket.Web.Test;

public class SplitPresenterTests
{
    [Fact]
    public void Build_DishwasherPods_NotSplit_ShowsEveryonePreviewAmounts()
    {
        var bill = BuildDemoBill();
        var vm = SplitPresenter.Build(bill, 3, "maya");

        Assert.NotNull(vm);
        Assert.Equal("everyone", vm!.Mode);
        Assert.Equal("$2.21 HST (13%)", vm.HstText);
        Assert.Equal("$19.20 w/ tax", vm.TotalWithTaxText);
        Assert.Equal("Qty 1", vm.QtyText);
        Assert.Equal(3, vm.Index);
        Assert.Equal(6, vm.Count);
        Assert.Equal(2, vm.PreviousItemId);
        Assert.Equal(4, vm.NextItemId);
        Assert.Equal(new[]
        {
            "$4.25 + $0.56 HST",
            "$4.25 + $0.55 HST",
            "$4.25 + $0.55 HST",
            "$4.24 + $0.55 HST"
        }, vm.People.Select(p => p.AmountText).ToArray());
    }

    [Fact]
    public void Build_OatMilk_EvenSplit_ShowsNoHst()
    {
        var bill = BuildDemoBill();
        SetUnits(bill, 1, [1, 1, 1, 1]);

        var vm = SplitPresenter.Build(bill, 1, "maya");

        Assert.NotNull(vm);
        Assert.Equal("everyone", vm!.Mode);
        Assert.Equal(new[] { "$1.38", "$1.37", "$1.37", "$1.37" }, vm.People.Select(p => p.AmountText).ToArray());
        Assert.Equal("No HST", vm.HstText);
        Assert.Equal("$5.49", vm.TotalWithTaxText);
    }

    [Fact]
    public void Build_KettleChips_OnePerson_ShowsModeAndAmounts()
    {
        var bill = BuildDemoBill();
        SetUnits(bill, 4, [0, 1, 0, 0]);

        var vm = SplitPresenter.Build(bill, 4, "maya");

        Assert.NotNull(vm);
        Assert.Equal("one", vm!.Mode);
        Assert.Equal(new[] { "$0.00", "$4.75 + $0.62 HST", "$0.00", "$0.00" }, vm.People.Select(p => p.AmountText).ToArray());
    }

    [Fact]
    public void Build_SparklingWater_SomeUnits_ShowsModeTotalsAndAmounts()
    {
        var bill = BuildDemoBill();
        SetUnits(bill, 5, [4, 2, 0, 0]);

        var vm = SplitPresenter.Build(bill, 5, "maya");

        Assert.NotNull(vm);
        Assert.Equal("some", vm!.Mode);
        Assert.Equal(6, vm.TotalUnits);
        Assert.Equal("Qty 1 · 6 units", vm.QtyText);
        Assert.Equal(new[]
        {
            "$4.99 + $0.65 HST",
            "$2.50 + $0.32 HST",
            "$0.00",
            "$0.00"
        }, vm.People.Select(p => p.AmountText).ToArray());
    }

    [Fact]
    public void Build_SetsIsYouAndEdgeNeighbours()
    {
        var bill = BuildDemoBill();

        var first = SplitPresenter.Build(bill, 1, "alex");
        var last = SplitPresenter.Build(bill, 6, "alex");

        Assert.NotNull(first);
        Assert.Null(first!.PreviousItemId);
        Assert.Equal(2, first.NextItemId);
        Assert.Equal(new[] { false, true, false, false }, first.People.Select(p => p.IsYou).ToArray());

        Assert.NotNull(last);
        Assert.Equal(5, last!.PreviousItemId);
        Assert.Null(last.NextItemId);
    }

    [Fact]
    public void Preview_SparklingWater_Cases()
    {
        var bill = BuildDemoBill();

        var ok = SplitPresenter.Preview(bill, 5, new SplitPreviewRequest([4, 2, 0, 0], true), "maya");
        Assert.NotNull(ok);
        Assert.True(ok!.Valid);
        Assert.Equal("6 / 6 assigned", ok.AssignedText);
        Assert.Equal(string.Empty, ok.Message);
        Assert.Equal(new[] { "$4.99 + $0.65 HST", "$2.50 + $0.32 HST", "$0.00", "$0.00" }, ok.People.Select(p => p.AmountText).ToArray());

        var partial = SplitPresenter.Preview(bill, 5, new SplitPreviewRequest([3, 2, 0, 0], true), "maya");
        Assert.NotNull(partial);
        Assert.False(partial!.Valid);
        Assert.Equal("5 / 6 assigned", partial.AssignedText);
        Assert.Equal("Give out all 6 units.", partial.Message);

        var none = SplitPresenter.Preview(bill, 5, new SplitPreviewRequest([0, 0, 0, 0], false), "maya");
        Assert.NotNull(none);
        Assert.False(none!.Valid);
        Assert.Equal("Pick at least one person.", none.Message);

        var wrongLength = SplitPresenter.Preview(bill, 5, new SplitPreviewRequest([1, 2, 3], true), "maya");
        Assert.NotNull(wrongLength);
        Assert.False(wrongLength!.Valid);
        Assert.Equal("Check the units.", wrongLength.Message);
        Assert.All(wrongLength.People, p => Assert.Equal("$0.00", p.AmountText));

        var negative = SplitPresenter.Preview(bill, 5, new SplitPreviewRequest([-1, 1, 0, 0], true), "maya");
        Assert.NotNull(negative);
        Assert.False(negative!.Valid);
        Assert.Equal("Check the units.", negative.Message);

        var tooBig = SplitPresenter.Preview(bill, 5, new SplitPreviewRequest([1000, 0, 0, 0], true), "maya");
        Assert.NotNull(tooBig);
        Assert.False(tooBig!.Valid);
        Assert.Equal("Check the units.", tooBig.Message);

        var missing = SplitPresenter.Preview(bill, 999, new SplitPreviewRequest([1, 0, 0, 0], true), "maya");
        Assert.Null(missing);
    }

    [Fact]
    public void Build_EqualShares_ThreePeople_TwoUnits()
    {
        var bill = BuildBillWithOatMilk2L();
        SetUnits(bill, 7, [1, 1, 1, 0]);

        var vm = SplitPresenter.Build(bill, 7, "maya");

        Assert.NotNull(vm);
        Assert.Equal("some", vm!.Mode);
        Assert.Equal("equal", vm.ShareStyle);
        Assert.Equal(2, vm.TotalUnits);
        Assert.Equal(new[] { "$1.83", "$1.83", "$1.83", "$0.00" }, vm.People.Select(p => p.AmountText).ToArray());
    }

    [Fact]
    public void Build_EqualShares_TwoPeople_TwoUnits()
    {
        var bill = BuildBillWithOatMilk2L();
        SetUnits(bill, 7, [1, 1, 0, 0]);

        var vm = SplitPresenter.Build(bill, 7, "maya");

        Assert.NotNull(vm);
        Assert.Equal("some", vm!.Mode);
        Assert.Equal("equal", vm.ShareStyle);
        Assert.Equal(new[] { "$2.75", "$2.74", "$0.00", "$0.00" }, vm.People.Select(p => p.AmountText).ToArray());
    }

    [Fact]
    public void Build_TwoUnitsToOnePerson_ShowsOneMode()
    {
        var bill = BuildBillWithOatMilk2L();
        SetUnits(bill, 7, [2, 0, 0, 0]);

        var vm = SplitPresenter.Build(bill, 7, "maya");

        Assert.NotNull(vm);
        Assert.Equal("one", vm!.Mode);
    }

    [Fact]
    public void Build_ShareStyle_ForEvenAndUnevenUnits()
    {
        var bill = BuildDemoBill();
        SetUnits(bill, 5, [4, 2, 0, 0]);
        var units = SplitPresenter.Build(bill, 5, "maya");
        Assert.NotNull(units);
        Assert.Equal("some", units!.Mode);
        Assert.Equal("units", units.ShareStyle);

        SetUnits(bill, 5, [1, 1, 0, 0]);
        var equal = SplitPresenter.Build(bill, 5, "maya");
        Assert.NotNull(equal);
        Assert.Equal("some", equal!.Mode);
        Assert.Equal("equal", equal.ShareStyle);
    }

    [Fact]
    public void Build_NotSplit_WithEqualStyleOverride_ShowsZeroes()
    {
        var bill = BuildBillWithOatMilk2L();

        var vm = SplitPresenter.Build(bill, 7, "maya", "some", "equal");

        Assert.NotNull(vm);
        Assert.Equal("some", vm!.Mode);
        Assert.Equal("equal", vm.ShareStyle);
        Assert.All(vm.People, p => Assert.Equal(0, p.Units));
        Assert.All(vm.People, p => Assert.Equal("$0.00", p.AmountText));
    }

    [Fact]
    public void Preview_EqualShares_TwoUnits()
    {
        var bill = BuildBillWithOatMilk2L();

        var ok = SplitPresenter.Preview(bill, 7, new SplitPreviewRequest([1, 1, 1, 0], false), "maya");
        Assert.NotNull(ok);
        Assert.True(ok!.Valid);
        Assert.Equal(string.Empty, ok.Message);
        Assert.Equal(new[] { "$1.83", "$1.83", "$1.83", "$0.00" }, ok.People.Select(p => p.AmountText).ToArray());

        var requireAll = SplitPresenter.Preview(bill, 7, new SplitPreviewRequest([1, 1, 1, 0], true), "maya");
        Assert.NotNull(requireAll);
        Assert.False(requireAll!.Valid);
        Assert.Equal("Give out all 2 units.", requireAll.Message);
    }

    [Theory]
    [InlineData("one", "one")]
    [InlineData("some", "some")]
    [InlineData("everyone", "everyone")]
    [InlineData(null, null)]
    [InlineData("", null)]
    [InlineData("ONE", null)]
    [InlineData(" one", null)]
    [InlineData("every", null)]
    public void CleanMode_OnlyExactAllowedValues(string? input, string? expected)
    {
        Assert.Equal(expected, SplitPresenter.CleanMode(input));
    }

    [Theory]
    [InlineData("equal", "equal")]
    [InlineData("units", "units")]
    [InlineData(null, null)]
    [InlineData("", null)]
    [InlineData("UNITS", null)]
    [InlineData(" equal", null)]
    [InlineData("other", null)]
    public void CleanStyle_OnlyExactAllowedValues(string? input, string? expected)
    {
        Assert.Equal(expected, SplitPresenter.CleanStyle(input));
    }

    [Fact]
    public void Build_InvalidModeOrStyleOverride_IsIgnored()
    {
        var bill = BuildBillWithOatMilk2L();

        var vm = SplitPresenter.Build(bill, 7, "maya", "ONE", "UNITS");

        Assert.NotNull(vm);
        Assert.Equal("everyone", vm!.Mode);
        Assert.Equal("equal", vm.ShareStyle);
    }

    [Fact]
    public void NextByPosition_UsesPositionOrder_NotItemId()
    {
        var items = new[]
        {
            new DraftItem(30, 3, "Third", null, 1, 1, 100, false, [], 0, false),
            new DraftItem(10, 2, "Second", null, 1, 1, 100, false, [], 0, false),
            new DraftItem(20, 1, "First", null, 1, 1, 100, false, [], 0, false)
        };

        Assert.Equal(10, SplitPresenter.NextByPosition(items, 20)?.ItemId);
        Assert.Equal(30, SplitPresenter.NextByPosition(items, 10)?.ItemId);
        Assert.Null(SplitPresenter.NextByPosition(items, 30));
        Assert.Null(SplitPresenter.NextByPosition(items, 999));
    }

    private static DraftBill BuildBillWithOatMilk2L()
    {
        var bill = BuildDemoBill();
        var items = (List<DraftItem>)bill.Items;
        items.Add(Item(7, "Oat Milk 2L", 2, 1, 549, false, 0));
        return bill;
    }

    private static DraftBill BuildDemoBill()
    {
        var members = new List<DraftMember>
        {
            new("maya", "Maya", true),
            new("alex", "Alex", false),
            new("jordan", "Jordan", false),
            new("sam", "Sam", false)
        };

        var items = new List<DraftItem>
        {
            Item(1, "Oat Milk", 1, 1, 549, false, 0),
            Item(2, "Sourdough", 1, 1, 599, false, 0),
            Item(3, "Dishwasher Pods", 1, 1, 1699, true, 221),
            Item(4, "Kettle Chips", 1, 1, 475, true, 62),
            Item(5, "Sparkling Water", 1, 6, 749, true, 97),
            Item(6, "Fresh Greens", 1, 1, 417, false, 0)
        };

        var calc = BillCalculator.Calculate(
            items.Select(i => new CalcItem(i.ItemId, i.LineCents, i.HasHst, i.Units)).ToList(),
            members.Count,
            13m,
            null);

        return new DraftBill(
            1,
            "Costco",
            new DateOnly(2026, 5, 23),
            13m,
            members,
            items,
            null,
            null,
            null,
            calc,
            new ReceiptCheckResult(0, 0, 0, 0, null, null, null, ReceiptCheckStatus.NotChecked));
    }

    private static DraftItem Item(int id, string name, int qty, int unitsPerPack, int lineCents, bool hasHst, int taxCents)
    {
        return new DraftItem(id, id, name, null, qty, unitsPerPack, lineCents, hasHst, [0, 0, 0, 0], taxCents, false);
    }

    private static void SetUnits(DraftBill bill, int itemId, int[] units)
    {
        var items = (List<DraftItem>)bill.Items;
        var index = items.FindIndex(i => i.ItemId == itemId);
        var old = items[index];
        items[index] = old with { Units = units };
    }
}
