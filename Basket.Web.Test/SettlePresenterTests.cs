using Basket.Services;

namespace Basket.Web.Test;

public class SettlePresenterTests
{
    [Fact]
    public void MayaView_ShowsOwedToYouCards()
    {
        var overview = new SettleOverview(
            new[]
            {
                new SettleCard("alex", "Alex", "AL", false, 3975, 2),
                new SettleCard("sam", "Sam", "SA", false, 3367, 2),
                new SettleCard("jordan", "Jordan", "JO", false, 2766, 2)
            },
            0,
            10108,
            []);

        var vm = SettlePresenter.Build(overview);

        Assert.Equal("$0.00", vm.YouOweText);
        Assert.Equal("$101.08", vm.OwedToYouText);
        Assert.False(vm.AllSettled);
        Assert.Collection(vm.Cards,
            card =>
            {
                Assert.Equal("alex", card.OtherUserId);
                Assert.Equal("Alex", card.Name);
                Assert.Equal("AL", card.Initials);
                Assert.False(card.YouOwe);
                Assert.Equal("Alex owes you", card.Title);
                Assert.Equal("From 2 bills", card.SubText);
                Assert.Equal("$39.75", card.AmountText);
                Assert.Equal("39.75", card.AmountPlain);
            },
            card =>
            {
                Assert.Equal("sam", card.OtherUserId);
                Assert.Equal("Sam owes you", card.Title);
                Assert.Equal("$33.67", card.AmountText);
                Assert.Equal("33.67", card.AmountPlain);
            },
            card =>
            {
                Assert.Equal("jordan", card.OtherUserId);
                Assert.Equal("Jordan owes you", card.Title);
                Assert.Equal("$27.66", card.AmountText);
                Assert.Equal("27.66", card.AmountPlain);
            });
    }

    [Fact]
    public void AlexView_ShowsYouOweCard()
    {
        var overview = new SettleOverview(
            new[] { new SettleCard("maya", "Maya", "MA", true, 3975, 1) },
            3975,
            0,
            []);

        var vm = SettlePresenter.Build(overview);

        var card = Assert.Single(vm.Cards);
        Assert.True(card.YouOwe);
        Assert.Equal("You owe Maya", card.Title);
        Assert.Equal("From 1 bill", card.SubText);
        Assert.Equal("$39.75", card.AmountText);
        Assert.Equal("39.75", card.AmountPlain);
        Assert.Equal("$39.75", vm.YouOweText);
        Assert.Equal("$0.00", vm.OwedToYouText);
        Assert.False(vm.AllSettled);
    }

    [Fact]
    public void EmptyOverview_IsAllSettled()
    {
        var overview = new SettleOverview([], 0, 0, []);

        var vm = SettlePresenter.Build(overview);

        Assert.True(vm.AllSettled);
        Assert.Equal("$0.00", vm.YouOweText);
        Assert.Equal("$0.00", vm.OwedToYouText);
        Assert.Empty(vm.Cards);
        Assert.Empty(vm.Recent);
    }

    [Fact]
    public void RecentRows_FormatTextDateAndUndo()
    {
        var overview = new SettleOverview(
            [],
            0,
            0,
            new[]
            {
                new PaymentRow(1, "Alex", "Maya", true, 2000, new DateTimeOffset(2026, 12, 29, 8, 0, 0, TimeSpan.Zero), false, true),
                new PaymentRow(2, "Alex", "Maya", false, 1500, new DateTimeOffset(2026, 1, 5, 8, 0, 0, TimeSpan.Zero), true, false)
            });

        var vm = SettlePresenter.Build(overview);

        Assert.Collection(vm.Recent,
            row =>
            {
                Assert.Equal(1, row.PaymentId);
                Assert.Equal("Alex paid you", row.Text);
                Assert.Equal("Dec 29", row.DateText);
                Assert.Equal("$20.00", row.AmountText);
                Assert.False(row.Undone);
                Assert.True(row.CanUndo);
            },
            row =>
            {
                Assert.Equal(2, row.PaymentId);
                Assert.Equal("You paid Maya", row.Text);
                Assert.Equal("Jan 5", row.DateText);
                Assert.Equal("$15.00", row.AmountText);
                Assert.True(row.Undone);
                Assert.False(row.CanUndo);
            });
    }

    [Fact]
    public void BuildBalance_MatchesSummaryTexts()
    {
        var overview = new SettleOverview(
            new[] { new SettleCard("maya", "Maya", "MA", true, 3975, 1) },
            3975,
            0,
            []);

        var vm = SettlePresenter.BuildBalance(overview);

        Assert.Equal("$39.75", vm.YouOweText);
        Assert.Equal("$0.00", vm.OwedToYouText);
        Assert.False(vm.AllSettled);

        var empty = SettlePresenter.BuildBalance(new SettleOverview([], 0, 0, []));
        Assert.True(empty.AllSettled);
        Assert.Equal("$0.00", empty.YouOweText);
        Assert.Equal("$0.00", empty.OwedToYouText);
    }
}
