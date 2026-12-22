using System.Globalization;
using Basket.Core;

namespace Basket.Services;

public static class BillPresenter
{
    public static MoneyTabVm BuildMoneyTab(IReadOnlyList<BillListItem> bills)
    {
        if (bills.Count == 0)
        {
            return new MoneyTabVm(null, Array.Empty<BillCardVm>());
        }

        var cards = bills.Select(ToCard).ToList();
        return new MoneyTabVm(cards[0], cards.Skip(1).ToList());
    }

    public static BillDetailVm BuildDetail(BillDetail detail)
    {
        var onlyYours = detail.Result.OnlyYours.Select(line => ToLine(line, isOnlyYours: true, detail)).ToList();
        var split = detail.Result.Split.Select(line => ToLine(line, isOnlyYours: false, detail)).ToList();

        return new BillDetailVm(
            $"{detail.StoreName} · {FormatDate(detail.PurchasedOn)} · {FormatPayer(detail.PaidByMe, detail.PayerName)}",
            MoneyFormat.Dollars(detail.Result.TotalCents),
            MoneyFormat.Dollars(detail.ReceiptTotalCents),
            MoneyFormat.Dollars(detail.Result.TaxCents),
            onlyYours,
            MoneyFormat.Dollars(detail.Result.OnlyYoursItemCents + detail.Result.OnlyYoursTaxCents),
            split,
            MoneyFormat.Dollars(detail.Result.SplitItemCents + detail.Result.SplitTaxCents));
    }

    private static BillCardVm ToCard(BillListItem bill)
    {
        return new BillCardVm(
            bill.BillId,
            bill.StoreName,
            FormatDate(bill.PurchasedOn),
            FormatPayer(bill.PaidByMe, bill.PayerName),
            MoneyFormat.Dollars(bill.TotalCents),
            "Your share " + MoneyFormat.Dollars(bill.MyShareCents));
    }

    private static LineVm ToLine(MemberBillLine line, bool isOnlyYours, BillDetail detail)
    {
        return new LineVm(
            line.Name,
            line.HasHst,
            BuildSubText(line, isOnlyYours, detail),
            MoneyFormat.Dollars(line.TotalCents));
    }

    private static string BuildSubText(MemberBillLine line, bool isOnlyYours, BillDetail detail)
    {
        var parts = new List<string>();

        if (isOnlyYours)
        {
            parts.Add("Only you");
        }
        else
        {
            var participantCount = line.OtherUserIds.Count + 1;
            if (line.IsEveryone)
            {
                parts.Add($"Shared by everyone ({participantCount.ToString(CultureInfo.InvariantCulture)})");
            }
            else
            {
                var otherNames = line.OtherUserIds
                    .Select(id => detail.Names.TryGetValue(id, out var name) ? name : "Someone")
                    .ToList();
                parts.Add("Split with " + NameHelper.JoinNames(otherNames));
            }

            if (line.TotalUnits != participantCount)
            {
                parts.Add(line.MyUnits.ToString(CultureInfo.InvariantCulture)
                    + " of "
                    + line.TotalUnits.ToString(CultureInfo.InvariantCulture)
                    + " units");
            }
        }

        if (line.TaxCents > 0)
        {
            parts.Add("incl. " + MoneyFormat.Dollars(line.TaxCents) + " HST");
        }

        return string.Join(" · ", parts);
    }

    private static string FormatDate(DateOnly date)
    {
        return date.ToString("MMM d", CultureInfo.InvariantCulture);
    }

    private static string FormatPayer(bool paidByMe, string payerName)
    {
        return paidByMe ? "Paid by you" : "Paid by " + payerName;
    }
}
