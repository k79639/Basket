using System.Globalization;
using Basket.Core;

namespace Basket.Services;

public static class DraftPresenter
{
    public static DraftPageVm Build(DraftBill bill)
    {
        var rows = bill.Items.Select(item => BuildRow(item, bill.Members)).ToList();
        return new DraftPageVm(
            bill.BillId,
            bill.StoreName,
            BuildHeaderLine(bill),
            BuildBanner(bill),
            rows,
            MoneyFormat.Dollars(bill.Calc.ItemsCents),
            MoneyFormat.Dollars(bill.Calc.TaxCents),
            MoneyFormat.Dollars(bill.Calc.GrandTotalCents),
            bill.Items.Count > 0);
    }

    public static DraftCardVm BuildCard(int billId, string storeName, DateOnly purchasedOn, int itemCount)
    {
        return new DraftCardVm(
            billId,
            storeName,
            FormatDate(purchasedOn),
            FormatItemCount(itemCount));
    }

    private static DraftRowVm BuildRow(DraftItem item, IReadOnlyList<DraftMember> members)
    {
        return new DraftRowVm(
            item.ItemId,
            item.Name,
            item.HasHst,
            BuildQtyText(item.Quantity, item.UnitsPerPack),
            BuildSplitText(item, members),
            item.IsSplit,
            MoneyFormat.Dollars(item.LineCents));
    }

    internal static string BuildHeaderLine(DraftBill bill)
    {
        var peopleCount = bill.Members.Count;
        var peopleText = peopleCount == 1
            ? "1 person"
            : peopleCount.ToString(CultureInfo.InvariantCulture) + " people";

        return $"{bill.StoreName} · {FormatDate(bill.PurchasedOn)} · {FormatItemCount(bill.Items.Count)} · {peopleText}";
    }

    internal static BannerVm BuildBanner(DraftBill bill, bool summaryPage = false)
    {
        var check = bill.Check;
        var calculated = MoneyFormat.Dollars(check.ExpectedTotalCents);

        if (check.Status == ReceiptCheckStatus.NotChecked)
        {
            var detail = summaryPage
                ? "Type the numbers from the receipt below"
                : $"Calculated {calculated} · type the receipt numbers on the summary";
            return new BannerVm("neutral", "Receipt not checked yet", detail);
        }

        if (check.Status == ReceiptCheckStatus.Matches)
        {
            var detail = bill.ReceiptTotalCents.HasValue
                ? $"Calculated {calculated} · Receipt {MoneyFormat.Dollars(bill.ReceiptTotalCents.Value)}"
                : $"Calculated {calculated}";
            return new BannerVm("ok", "Matches the receipt", detail);
        }

        string offDetail;
        if (check.TotalDiffCents.HasValue && check.TotalDiffCents.Value != 0)
        {
            offDetail = $"Off by {MoneyFormat.Dollars(Math.Abs(check.TotalDiffCents.Value))} · Calculated {calculated} · Receipt {MoneyFormat.Dollars(bill.ReceiptTotalCents!.Value)}";
        }
        else if (check.SubtotalDiffCents.HasValue && check.SubtotalDiffCents.Value != 0)
        {
            offDetail = $"Items are off by {MoneyFormat.Dollars(Math.Abs(check.SubtotalDiffCents.Value))}";
        }
        else
        {
            offDetail = "The tax is different from the receipt";
        }

        return new BannerVm("off", "Does not match the receipt", offDetail);
    }

    internal static string BuildQtyText(int quantity, int unitsPerPack)
    {
        if (unitsPerPack == 1)
        {
            return "Qty " + quantity.ToString(CultureInfo.InvariantCulture);
        }

        if (quantity == 1)
        {
            return "Qty 1 · " + unitsPerPack.ToString(CultureInfo.InvariantCulture) + " units";
        }

        return "Qty " + quantity.ToString(CultureInfo.InvariantCulture)
            + " · " + unitsPerPack.ToString(CultureInfo.InvariantCulture)
            + " units each";
    }

    private static string BuildSplitText(DraftItem item, IReadOnlyList<DraftMember> members)
    {
        if (!item.IsSplit)
        {
            return "Not split yet";
        }

        var selected = new List<string>();
        for (var i = 0; i < item.Units.Length && i < members.Count; i++)
        {
            if (item.Units[i] > 0)
            {
                selected.Add(members[i].Name);
            }
        }

        if (selected.Count == 0)
        {
            return "Not split yet";
        }

        if (selected.Count == members.Count && members.Count >= 2)
        {
            return "Everyone";
        }

        if (selected.Count == 1)
        {
            return "Only " + selected[0];
        }

        return selected.Count.ToString(CultureInfo.InvariantCulture) + " people";
    }

    private static string FormatItemCount(int count)
    {
        return count == 1 ? "1 item" : count.ToString(CultureInfo.InvariantCulture) + " items";
    }

    private static string FormatDate(DateOnly date)
    {
        return date.ToString("MMM d", CultureInfo.InvariantCulture);
    }
}
