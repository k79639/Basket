using Basket.Core;
using Basket.Services;

namespace Basket.Web.Test;

public class SummaryPresenterTests
{
    [Fact]
    public void DemoBill_BuildsExpectedSummary()
    {
        var bill = BuildDemoBill();
        var vm = SummaryPresenter.Build(bill);

        Assert.Equal(1, vm.BillId);
        Assert.Equal("Metro", vm.StoreName);
        Assert.Equal("Metro · Dec 20 · 6 items · 4 people", vm.HeaderLine);
        Assert.Equal("ok", vm.Banner.State);
        Assert.Equal("$44.88", vm.ItemsText);
        Assert.Equal("$3.80", vm.TaxText);
        Assert.Equal("$48.68", vm.TotalText);
        Assert.Equal("$34.30 total owed to you", vm.OwedText);
        Assert.Empty(vm.Unsplit);
        Assert.Empty(vm.Blockers);
        Assert.True(vm.CanFinalize);
        Assert.False(vm.NeedsAcceptance);
        Assert.Equal("44.88", vm.SubtotalInput);
        Assert.Equal("3.80", vm.TaxInput);
        Assert.Equal("48.68", vm.TotalInput);
        Assert.Equal("We calculated $44.88", vm.SubtotalHint);
        Assert.Equal("We calculated $3.80", vm.TaxHint);
        Assert.Equal("We calculated $48.68", vm.TotalHint);

        Assert.Equal(4, vm.People.Count);
        Assert.Equal("Maya (Your share)", vm.People[0].Name);
        Assert.Equal("MA", vm.People[0].Initials);
        Assert.True(vm.People[0].IsPayer);
        Assert.Equal("$14.38", vm.People[0].TotalText);
        Assert.Equal("Includes $1.21 HST", vm.People[0].HstText);

        Assert.Equal("Alex", vm.People[1].Name);
        Assert.Equal("AL", vm.People[1].Initials);
        Assert.False(vm.People[1].IsPayer);
        Assert.Equal("$16.90", vm.People[1].TotalText);
        Assert.Equal("Includes $1.49 HST", vm.People[1].HstText);

        Assert.Equal("Jordan", vm.People[2].Name);
        Assert.Equal("$8.71", vm.People[2].TotalText);
        Assert.Equal("Includes $0.55 HST", vm.People[2].HstText);

        Assert.Equal("Sam", vm.People[3].Name);
        Assert.Equal("$8.69", vm.People[3].TotalText);
        Assert.Equal("Includes $0.55 HST", vm.People[3].HstText);
    }

    [Fact]
    public void MissingOneReceiptNumber_AddsBlocker()
    {
        var bill = BuildDemoBill(receiptTotal: null);
        var vm = SummaryPresenter.Build(bill);

        Assert.Equal(new[] { "Type the receipt subtotal, tax and total." }, vm.Blockers);
        Assert.False(vm.CanFinalize);
        Assert.Equal("44.88", vm.SubtotalInput);
        Assert.Equal("3.80", vm.TaxInput);
        Assert.Equal("", vm.TotalInput);
    }

    [Fact]
    public void NoSavedReceiptNumbers_InputsEmptyAndSummaryBannerDetail()
    {
        var bill = BuildBill(DemoItems(), null, null, null, "Metro", new[] { "Maya", "Alex", "Jordan", "Sam" });
        var vm = SummaryPresenter.Build(bill);

        Assert.Equal("", vm.SubtotalInput);
        Assert.Equal("", vm.TaxInput);
        Assert.Equal("", vm.TotalInput);
        Assert.Equal("neutral", vm.Banner.State);
        Assert.Equal("Type the numbers from the receipt below", vm.Banner.Detail);
        Assert.Equal("We calculated $44.88", vm.SubtotalHint);
        Assert.Equal("We calculated $3.80", vm.TaxHint);
        Assert.Equal("We calculated $48.68", vm.TotalHint);
        Assert.Contains("Type the receipt subtotal, tax and total.", vm.Blockers);
        Assert.False(vm.CanFinalize);
    }

    [Fact]
    public void UnsplitItem_AddsBlockerAndAppearsInUnsplitList()
    {
        var items = DemoItems();
        items[0] = items[0] with { Units = new[] { 0, 0, 0, 0 }, IsSplit = false };
        var bill = BuildBill(items, 4488, 380, 4868, memberNames: new[] { "Maya", "Alex", "Jordan", "Sam" });
        var vm = SummaryPresenter.Build(bill);

        Assert.Equal(new[] { "Split every item first." }, vm.Blockers);
        Assert.False(vm.CanFinalize);
        var unsplit = Assert.Single(vm.Unsplit);
        Assert.Equal(1, unsplit.ItemId);
        Assert.Equal("Oat Milk 2L", unsplit.Name);
        Assert.Equal("$5.49", unsplit.PriceText);
    }

    [Fact]
    public void SingleMember_AddsBlocker()
    {
        var bill = BuildBill(
            new[] { Item(1, "Oat Milk 2L", 549, false, 1, 1, new[] { 1 }, true) },
            549, 0, 549,
            memberNames: new[] { "Maya" });
        var vm = SummaryPresenter.Build(bill);

        Assert.Equal(new[] { "You are the only person on this bill." }, vm.Blockers);
        Assert.False(vm.CanFinalize);
        Assert.Equal("No HST", vm.People[0].HstText);
    }

    [Fact]
    public void NoItems_AddsBlocker()
    {
        var bill = BuildBill(Array.Empty<DraftItem>(), null, null, null);
        var vm = SummaryPresenter.Build(bill);

        Assert.Equal(new[] { "Add at least one item.", "Type the receipt subtotal, tax and total." }, vm.Blockers);
        Assert.False(vm.CanFinalize);
    }

    [Fact]
    public void ReceiptMismatch_SetsOffBannerAndNeedsAcceptance()
    {
        var bill = BuildDemoBill(receiptTotal: 5000);
        var vm = SummaryPresenter.Build(bill);

        Assert.Equal("off", vm.Banner.State);
        Assert.True(vm.NeedsAcceptance);
        Assert.Equal("50.00", vm.TotalInput);
    }

    [Fact]
    public void TypedInputTexts_OverrideSavedValues()
    {
        var bill = BuildDemoBill();
        var vm = SummaryPresenter.Build(bill, "", "3.8", "49.00");

        Assert.Equal("", vm.SubtotalInput);
        Assert.Equal("3.8", vm.TaxInput);
        Assert.Equal("49.00", vm.TotalInput);
    }

    private static DraftBill BuildDemoBill(int? receiptTotal = 4868)
    {
        return BuildBill(DemoItems(), 4488, 380, receiptTotal, "Metro", new[] { "Maya", "Alex", "Jordan", "Sam" });
    }

    private static DraftItem[] DemoItems()
    {
        return new[]
        {
            Item(1, "Oat Milk 2L", 549, false, 1, 1, new[] { 1, 1, 1, 1 }, true),
            Item(2, "Sourdough Loaf", 599, false, 1, 1, new[] { 1, 1, 1, 1 }, true),
            Item(3, "Dishwasher Pods 32ct", 1699, true, 1, 1, new[] { 1, 1, 1, 1 }, true),
            Item(4, "Kettle Chips Sea Salt", 475, true, 1, 1, new[] { 0, 1, 0, 0 }, true),
            Item(5, "Sparkling Water 6-pack", 749, true, 1, 6, new[] { 4, 2, 0, 0 }, true),
            Item(6, "Fresh Greens", 417, false, 1, 1, new[] { 1, 1, 1, 1 }, true)
        };
    }

    private static DraftBill BuildBill(
        DraftItem[] items,
        int? receiptSubtotal,
        int? receiptTax,
        int? receiptTotal,
        string storeName = "Store",
        string[]? memberNames = null)
    {
        memberNames ??= new[] { "Maya", "Alex" };
        var members = memberNames.Select((name, i) => new DraftMember("u" + i, name, i == 0)).ToList();
        var calcItems = items.Select(i => new CalcItem(i.ItemId, i.LineCents, i.HasHst, i.Units)).ToList();
        var calc = BillCalculator.Calculate(calcItems, members.Count, 13m, receiptTax);
        var rebuilt = items.Select((item, idx) =>
        {
            var c = calc.Items[idx];
            return item with { TaxCents = c.TaxCents, IsSplit = c.IsSplit };
        }).ToList();
        var check = ReceiptChecker.Check(
            rebuilt.Select(i => i.LineCents).ToList(),
            rebuilt.Select(i => i.HasHst).ToList(),
            13m, receiptSubtotal, receiptTax, receiptTotal);
        return new DraftBill(1, storeName, new DateOnly(2025, 12, 20), 13m, members, rebuilt, receiptSubtotal, receiptTax, receiptTotal, calc, check);
    }

    private static DraftItem Item(int id, string name, int lineCents, bool hasHst, int qty, int unitsPerPack, int[] units, bool isSplit)
    {
        return new DraftItem(id, id, name, null, qty, unitsPerPack, lineCents, hasHst, units, 0, isSplit);
    }
}
