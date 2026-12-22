using Basket.Core;
using Basket.Services;

namespace Basket.Web.Test;

public class BillPresenterTests
{
    [Fact]
    public void OnlyYours_KettleChips_FormatsText()
    {
        var detail = BuildAlexDetail();
        var line = Assert.Single(detail.OnlyYours);

        Assert.Equal("$5.37", line.PriceText);
        Assert.Equal("Only you · incl. $0.62 HST", line.SubText);
        Assert.True(line.HasHst);
    }

    [Fact]
    public void Split_OatMilk_EveryoneNoUnitsNoTax()
    {
        var detail = BuildAlexDetail();
        var line = detail.Split[0];

        Assert.Equal("Oat Milk 2L", line.Name);
        Assert.Equal("$1.37", line.PriceText);
        Assert.Equal("Shared by everyone (4)", line.SubText);
        Assert.False(line.HasHst);
    }

    [Fact]
    public void Split_SparklingWater_NotEveryoneWithUnitsAndTax()
    {
        var detail = BuildAlexDetail();
        var line = detail.Split[1];

        Assert.Equal("$2.82", line.PriceText);
        Assert.Equal("Split with Maya · 2 of 6 units · incl. $0.32 HST", line.SubText);
        Assert.True(line.HasHst);
    }

    [Fact]
    public void Split_DishwasherPods_EveryoneWithTax()
    {
        var detail = BuildAlexDetail();
        var line = detail.Split[3];

        Assert.Equal("$4.80", line.PriceText);
        Assert.Equal("Shared by everyone (4) · incl. $0.55 HST", line.SubText);
        Assert.True(line.HasHst);
    }

    [Fact]
    public void Split_MissingName_UsesSomeone()
    {
        var line = new MemberBillLine(1, "Juice", false, 200, 0, 200, 1, 2, new[] { "missing-id" }, false);
        var result = new MemberBillResult(
            Array.Empty<MemberBillLine>(),
            new[] { line },
            0, 0, 200, 0, 200, 0, 200);

        var detail = BillPresenter.BuildDetail(new BillDetail(
            1, "Store", new DateOnly(2025, 12, 20), "Maya", false, 200, 2, result,
            new Dictionary<string, string>()));

        Assert.Equal("Split with Someone", Assert.Single(detail.Split).SubText);
    }

    [Fact]
    public void FullDetail_Alex_FormatsSummary()
    {
        var detail = BuildAlexDetail();

        Assert.Equal("Metro Market · Dec 20 · Paid by Maya", detail.HeaderLine);
        Assert.Equal("$16.90", detail.ShareText);
        Assert.Equal("$48.68", detail.ReceiptTotalText);
        Assert.Equal("$1.49", detail.HstText);
        Assert.Equal("$5.37", detail.OnlyYoursTotalText);
        Assert.Equal("$11.53", detail.SplitTotalText);
    }

    [Fact]
    public void MoneyTab_EmptyList_ReturnsNullLatest()
    {
        var vm = BillPresenter.BuildMoneyTab(Array.Empty<BillListItem>());

        Assert.Null(vm.Latest);
        Assert.Empty(vm.History);
    }

    [Fact]
    public void MoneyTab_ThreeBills_SplitsLatestAndHistory()
    {
        var bills = new[]
        {
            new BillListItem(30, "Metro Market", new DateOnly(2025, 12, 20), "Maya", false, 4868, 1690),
            new BillListItem(20, "No Frills", new DateOnly(2025, 12, 12), "Alex", true, 6215, 3100),
            new BillListItem(10, "Farm Boy", new DateOnly(2025, 10, 19), "Jordan", false, 7140, 2000)
        };

        var vm = BillPresenter.BuildMoneyTab(bills);

        Assert.NotNull(vm.Latest);
        Assert.Equal(30, vm.Latest.BillId);
        Assert.Equal("Dec 20", vm.Latest.DateText);
        Assert.Equal("Paid by Maya", vm.Latest.PayerText);
        Assert.Equal("$48.68", vm.Latest.TotalText);
        Assert.Equal("Your share $16.90", vm.Latest.ShareText);

        Assert.Collection(vm.History,
            b =>
            {
                Assert.Equal(20, b.BillId);
                Assert.Equal("Paid by you", b.PayerText);
            },
            b => Assert.Equal(10, b.BillId));
    }

    private static BillDetailVm BuildAlexDetail()
    {
        var onlyYours = new[]
        {
            new MemberBillLine(4, "Kettle Chips Sea Salt", true, 475, 62, 537, 1, 1, Array.Empty<string>(), false)
        };
        var split = new[]
        {
            new MemberBillLine(1, "Oat Milk 2L", false, 137, 0, 137, 1, 4, new[] { "maya", "sam", "jordan" }, true),
            new MemberBillLine(2, "Sparkling Water 12-pack", true, 250, 32, 282, 2, 6, new[] { "maya" }, false),
            new MemberBillLine(3, "Sourdough Loaf & Greens", false, 254, 0, 254, 1, 4, new[] { "maya", "sam", "jordan" }, true),
            new MemberBillLine(5, "Dishwasher Pods 32ct", true, 425, 55, 480, 1, 4, new[] { "maya", "sam", "jordan" }, true)
        };
        var result = new MemberBillResult(onlyYours, split, 475, 62, 1066, 87, 1541, 149, 1690);
        var detail = new BillDetail(
            1,
            "Metro Market",
            new DateOnly(2025, 12, 20),
            "Maya",
            false,
            4868,
            4,
            result,
            new Dictionary<string, string>
            {
                ["alex"] = "Alex",
                ["maya"] = "Maya",
                ["sam"] = "Sam",
                ["jordan"] = "Jordan"
            });

        return BillPresenter.BuildDetail(detail);
    }
}
