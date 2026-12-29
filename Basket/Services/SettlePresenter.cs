using System.Globalization;
using Basket.Core;

namespace Basket.Services;

public sealed record SettleCardVm(
    string OtherUserId,
    string Name,
    string Initials,
    bool YouOwe,
    string Title,
    string SubText,
    string AmountText,
    string AmountPlain);

public sealed record PaymentRowVm(
    int PaymentId,
    string Text,
    string DateText,
    string AmountText,
    bool Undone,
    bool CanUndo);

public sealed record SettleVm(
    string YouOweText,
    string OwedToYouText,
    bool AllSettled,
    IReadOnlyList<SettleCardVm> Cards,
    IReadOnlyList<PaymentRowVm> Recent);

public sealed record BalanceVm(string YouOweText, string OwedToYouText, bool AllSettled);

public static class SettlePresenter
{
    public static SettleVm Build(SettleOverview overview)
    {
        ArgumentNullException.ThrowIfNull(overview);

        var cards = overview.Cards
            .Select(c =>
            {
                var title = c.YouOwe ? "You owe " + c.OtherName : c.OtherName + " owes you";
                var subText = c.BillCount == 1 ? "From 1 bill" : "From " + c.BillCount.ToString(CultureInfo.InvariantCulture) + " bills";
                return new SettleCardVm(
                    c.OtherUserId,
                    c.OtherName,
                    c.OtherInitials,
                    c.YouOwe,
                    title,
                    subText,
                    MoneyFormat.Dollars(c.Cents),
                    MoneyFormat.Plain(c.Cents));
            })
            .ToList();

        var recent = overview.Recent
            .Select(p => new PaymentRowVm(
                p.PaymentId,
                p.IReceived ? p.FromName + " paid you" : "You paid " + p.ToName,
                p.CreatedAt.ToString("MMM d", CultureInfo.InvariantCulture),
                MoneyFormat.Dollars(p.Cents),
                p.Undone,
                p.CanUndo))
            .ToList();

        return new SettleVm(
            MoneyFormat.Dollars(overview.TotalYouOwe),
            MoneyFormat.Dollars(overview.TotalOwedToYou),
            cards.Count == 0,
            cards,
            recent);
    }

    public static BalanceVm BuildBalance(SettleOverview overview)
    {
        ArgumentNullException.ThrowIfNull(overview);

        return new BalanceVm(
            MoneyFormat.Dollars(overview.TotalYouOwe),
            MoneyFormat.Dollars(overview.TotalOwedToYou),
            overview.Cards.Count == 0);
    }
}
