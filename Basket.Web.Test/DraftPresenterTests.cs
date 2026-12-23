using Basket.Core;
using Basket.Services;

namespace Basket.Web.Test;

public class DraftPresenterTests
{
    [Fact]
    public void QtyText_FormatsExpectedCases()
    {
        var bill = BuildBill(
            items: new[]
            {
                Item(1, "A", 100, false, 1, 1, new[] { 1, 0 }, true),
                Item(2, "B", 100, false, 2, 1, new[] { 1, 0 }, true),
                Item(3, "C", 100, false, 1, 6, new[] { 1, 0 }, true),
                Item(4, "D", 100, false, 2, 3, new[] { 1, 0 }, true)
            },
            receiptSubtotal: null, receiptTax: null, receiptTotal: null);

        var vm = DraftPresenter.Build(bill);

        Assert.Equal("Qty 1", vm.Rows[0].QtyText);
        Assert.Equal("Qty 2", vm.Rows[1].QtyText);
        Assert.Equal("Qty 1 · 6 units", vm.Rows[2].QtyText);
        Assert.Equal("Qty 2 · 3 units each", vm.Rows[3].QtyText);
    }

    [Fact]
    public void SplitText_FormatsExpectedCases()
    {
        var bill = BuildBill(
            items: new[]
            {
                Item(1, "A", 100, false, 1, 1, new[] { 0, 0, 0, 0 }, false),
                Item(2, "B", 100, false, 1, 1, new[] { 1, 1, 1, 1 }, true),
                Item(3, "C", 100, false, 1, 1, new[] { 0, 1, 0, 0 }, true),
                Item(4, "D", 100, false, 1, 1, new[] { 1, 0, 1, 1 }, true)
            },
            receiptSubtotal: null, receiptTax: null, receiptTotal: null,
            memberNames: new[] { "Maya", "Alex", "Jordan", "Sam" });

        var vm = DraftPresenter.Build(bill);

        Assert.Equal("Not split yet", vm.Rows[0].SplitText);
        Assert.Equal("Everyone", vm.Rows[1].SplitText);
        Assert.Equal("Only Alex", vm.Rows[2].SplitText);
        Assert.Equal("3 people", vm.Rows[3].SplitText);
    }

    [Fact]
    public void Banner_States()
    {
        var neutral = DraftPresenter.Build(BuildBill(new[] { Item(1, "A", 100, false, 1, 1, new[] { 1, 1 }, true) }, null, null, null));
        Assert.Equal("neutral", neutral.Banner.State);
        Assert.Equal("Receipt not checked yet", neutral.Banner.Title);
        Assert.Equal("Calculated $1.00 · type the receipt numbers on the summary", neutral.Banner.Detail);

        var matches = DraftPresenter.Build(BuildBill(new[] { Item(1, "A", 100, false, 1, 1, new[] { 1, 1 }, true) }, 100, 0, 100));
        Assert.Equal("ok", matches.Banner.State);
        Assert.Equal("Matches the receipt", matches.Banner.Title);
        Assert.Equal("Calculated $1.00 · Receipt $1.00", matches.Banner.Detail);

        var offTotal = DraftPresenter.Build(BuildBill(new[] { Item(1, "A", 1000, false, 1, 1, new[] { 1, 1 }, true) }, 1000, 0, 800));
        Assert.Equal("off", offTotal.Banner.State);
        Assert.Equal("Does not match the receipt", offTotal.Banner.Title);
        Assert.Equal("Off by $2.00 · Calculated $10.00 · Receipt $8.00", offTotal.Banner.Detail);

        var offSubtotal = DraftPresenter.Build(BuildBill(new[] { Item(1, "A", 1000, false, 1, 1, new[] { 1, 1 }, true) }, 1200, 0, 1000));
        Assert.Equal("Items are off by $2.00", offSubtotal.Banner.Detail);
    }

    [Fact]
    public void Header_And_Totals()
    {
        var demo = BuildDemoBill();
        var vm = DraftPresenter.Build(demo);

        Assert.Equal("Metro · Dec 20 · 6 items · 4 people", vm.HeaderLine);
        Assert.Equal("$44.88", vm.ItemsText);
        Assert.Equal("$3.80", vm.TaxText);
        Assert.Equal("$48.68", vm.TotalText);
        Assert.True(vm.HasItems);

        var one = BuildBill(new[] { Item(1, "A", 100, false, 1, 1, new[] { 1 }, true) }, null, null, null, memberNames: new[] { "Maya" }, itemCountHeaderCheck: true);
        var oneVm = DraftPresenter.Build(one);
        Assert.Equal("Store · Dec 20 · 1 item · 1 person", oneVm.HeaderLine);
    }

    private static DraftBill BuildDemoBill()
    {
        var items = new[]
        {
            Item(1, "Oat Milk 2L", 549, false, 1, 1, new[] { 1, 1, 1, 1 }, true),
            Item(2, "Sourdough Loaf", 599, false, 1, 1, new[] { 1, 1, 1, 1 }, true),
            Item(3, "Dishwasher Pods 32ct", 1699, true, 1, 1, new[] { 1, 1, 1, 1 }, true),
            Item(4, "Kettle Chips Sea Salt", 475, true, 1, 1, new[] { 0, 1, 0, 0 }, true),
            Item(5, "Sparkling Water 6-pack", 749, true, 1, 6, new[] { 4, 2, 0, 0 }, true),
            Item(6, "Fresh Greens", 417, false, 1, 1, new[] { 1, 1, 1, 1 }, true)
        };
        var members = new[] { "Maya", "Alex", "Jordan", "Sam" };
        return BuildBill(items, 4488, 380, 4868, "Metro", members);
    }

    private static DraftBill BuildBill(
        DraftItem[] items,
        int? receiptSubtotal,
        int? receiptTax,
        int? receiptTotal,
        string storeName = "Store",
        string[]? memberNames = null,
        bool itemCountHeaderCheck = false)
    {
        memberNames ??= new[] { "Maya", "Alex" };
        var members = memberNames.Select((name, i) => new DraftMember("u" + i, name, i == 0)).ToList();
        var calcItems = items.Select(i => new CalcItem(i.ItemId, i.LineCents, i.HasHst, i.Units)).ToList();
        var calc = BillCalculator.Calculate(calcItems, members.Count, 13m, receiptTax);
        // rebuild items with calc tax/split
        var rebuilt = items.Select((item, idx) =>
        {
            var c = calc.Items[idx];
            return item with { TaxCents = c.TaxCents, IsSplit = c.IsSplit };
        }).ToList();
        var orderedLines = rebuilt.Select(i => i.LineCents).ToList();
        var orderedHst = rebuilt.Select(i => i.HasHst).ToList();
        var check = ReceiptChecker.Check(orderedLines, orderedHst, 13m, receiptSubtotal, receiptTax, receiptTotal);
        return new DraftBill(1, storeName, new DateOnly(2025, 12, 20), 13m, members, rebuilt, receiptSubtotal, receiptTax, receiptTotal, calc, check);
    }

    private static DraftItem Item(int id, string name, int lineCents, bool hasHst, int qty, int unitsPerPack, int[] units, bool isSplit)
    {
        return new DraftItem(id, id, name, null, qty, unitsPerPack, lineCents, hasHst, units, 0, isSplit);
    }
}
