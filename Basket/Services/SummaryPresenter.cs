using Basket.Core;

namespace Basket.Services;

public static class SummaryPresenter
{
    public static SummaryVm Build(
        DraftBill bill,
        string? subtotalInput = null,
        string? taxInput = null,
        string? totalInput = null)
    {
        var people = new List<SummaryPersonVm>(bill.Members.Count);
        for (var i = 0; i < bill.Members.Count; i++)
        {
            var member = bill.Members[i];
            var total = i < bill.Calc.PersonTotals.Length ? bill.Calc.PersonTotals[i] : new PersonShare(0, 0);
            var name = member.IsPayer ? member.Name + " (Your share)" : member.Name;
            var hstText = total.TaxCents > 0
                ? "Includes " + MoneyFormat.Dollars(total.TaxCents) + " HST"
                : "No HST";
            people.Add(new SummaryPersonVm(
                name,
                NameHelper.Initials(member.Name),
                member.IsPayer,
                MoneyFormat.Dollars(total.TotalCents),
                hstText));
        }

        var unsplit = bill.Items
            .Where(item => !item.IsSplit)
            .Select(item => new SummaryUnsplitVm(item.ItemId, item.Name, MoneyFormat.Dollars(item.LineCents)))
            .ToList();

        var blockers = new List<string>();
        if (bill.Items.Count == 0)
        {
            blockers.Add("Add at least one item.");
        }

        if (bill.Members.Count < 2)
        {
            blockers.Add("You are the only person on this bill.");
        }

        if (unsplit.Count > 0)
        {
            blockers.Add("Split every item first.");
        }

        if (bill.ReceiptSubtotalCents is null || bill.ReceiptTaxCents is null || bill.ReceiptTotalCents is null)
        {
            blockers.Add("Type the receipt subtotal, tax and total.");
        }

        var itemsText = MoneyFormat.Dollars(bill.Calc.ItemsCents);
        var taxText = MoneyFormat.Dollars(bill.Calc.TaxCents);
        var totalText = MoneyFormat.Dollars(bill.Calc.GrandTotalCents);

        return new SummaryVm(
            bill.BillId,
            bill.StoreName,
            DraftPresenter.BuildHeaderLine(bill),
            DraftPresenter.BuildBanner(bill, summaryPage: true),
            itemsText,
            taxText,
            totalText,
            people,
            MoneyFormat.Dollars(bill.Calc.OwedToPayerCents) + " total owed to you",
            unsplit,
            blockers,
            blockers.Count == 0,
            bill.Check.Status == ReceiptCheckStatus.Off,
            InputText(subtotalInput, bill.ReceiptSubtotalCents),
            InputText(taxInput, bill.ReceiptTaxCents),
            InputText(totalInput, bill.ReceiptTotalCents),
            "We calculated " + itemsText,
            "We calculated " + taxText,
            "We calculated " + totalText);
    }

    private static string InputText(string? typed, int? saved)
    {
        return typed ?? (saved.HasValue ? MoneyFormat.Plain(saved.Value) : string.Empty);
    }
}
