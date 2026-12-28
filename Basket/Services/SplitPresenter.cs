using System.Globalization;
using Basket.Core;

namespace Basket.Services;

public static class SplitPresenter
{
    public static string? CleanMode(string? mode) => mode is "one" or "some" or "everyone" ? mode : null;

    public static string? CleanStyle(string? style) => style is "equal" or "units" ? style : null;

    public static DraftItem? NextByPosition(IReadOnlyList<DraftItem> items, int itemId)
    {
        var ordered = items.OrderBy(i => i.Position).ToArray();
        for (var i = 0; i < ordered.Length; i++)
        {
            if (ordered[i].ItemId == itemId)
            {
                return i + 1 < ordered.Length ? ordered[i + 1] : null;
            }
        }

        return null;
    }

    public static SplitItemVm? Build(DraftBill bill, int itemId, string currentUserId, string? modeOverride = null, string? styleOverride = null, string? error = null)
    {
        var index = -1;
        for (var i = 0; i < bill.Items.Count; i++)
        {
            if (bill.Items[i].ItemId == itemId)
            {
                index = i;
                break;
            }
        }

        if (index < 0)
        {
            return null;
        }

        var item = bill.Items[index];
        var totalUnits = item.Quantity * item.UnitsPerPack;
        var mode = CleanMode(modeOverride) ?? DetectMode(item, bill.Members.Count);
        var shareStyle = ResolveShareStyle(item, totalUnits, mode, CleanStyle(styleOverride));

        int[] displayUnits;
        if (mode == "everyone" && !item.IsSplit)
        {
            displayUnits = Enumerable.Repeat(1, bill.Members.Count).ToArray();
        }
        else if (mode == "some" && shareStyle == "equal")
        {
            displayUnits = item.Units.Select(u => u > 0 ? 1 : 0).ToArray();
        }
        else
        {
            displayUnits = item.Units;
        }

        var amountUnits = displayUnits;
        var amounts = SplitAmounts(item.LineCents, item.TaxCents, amountUnits, bill.Members.Count);

        var people = new List<SplitPersonVm>(bill.Members.Count);
        for (var i = 0; i < bill.Members.Count; i++)
        {
            var member = bill.Members[i];
            var units = i < displayUnits.Length ? displayUnits[i] : 0;
            people.Add(new SplitPersonVm(
                member.UserId,
                member.Name,
                NameHelper.Initials(member.Name),
                string.Equals(member.UserId, currentUserId, StringComparison.Ordinal),
                units,
                amounts[i]));
        }

        return new SplitItemVm(
            bill.BillId,
            item.ItemId,
            item.Name,
            item.HasHst,
            DraftPresenter.BuildQtyText(item.Quantity, item.UnitsPerPack),
            BuildHstText(item, bill.HstPercent),
            MoneyFormat.Dollars(item.LineCents),
            BuildTotalWithTaxText(item),
            totalUnits,
            mode,
            shareStyle,
            people,
            index + 1,
            bill.Items.Count,
            index > 0 ? bill.Items[index - 1].ItemId : null,
            index < bill.Items.Count - 1 ? bill.Items[index + 1].ItemId : null,
            error);
    }

    public static SplitPreviewResponse? Preview(DraftBill bill, int itemId, SplitPreviewRequest request, string currentUserId)
    {
        var item = bill.Items.FirstOrDefault(i => i.ItemId == itemId);
        if (item is null)
        {
            return null;
        }

        _ = currentUserId;
        var totalUnits = item.Quantity * item.UnitsPerPack;
        var memberCount = bill.Members.Count;
        var units = request.Units;
        if (units is null || units.Length != memberCount || !IsValidUnits(units))
        {
            return new SplitPreviewResponse(
                false,
                request.RequireTotal ? "0 / " + totalUnits.ToString(CultureInfo.InvariantCulture) + " assigned" : string.Empty,
                "Check the units.",
                ZeroPeople(bill));
        }

        var sum = units.Sum();
        var amounts = SplitAmounts(item.LineCents, item.TaxCents, units, memberCount);
        var people = new List<SplitPreviewPersonDto>(memberCount);
        for (var i = 0; i < memberCount; i++)
        {
            people.Add(new SplitPreviewPersonDto(bill.Members[i].UserId, amounts[i]));
        }

        var assigned = request.RequireTotal
            ? sum.ToString(CultureInfo.InvariantCulture) + " / " + totalUnits.ToString(CultureInfo.InvariantCulture) + " assigned"
            : string.Empty;

        if (sum <= 0)
        {
            return new SplitPreviewResponse(false, assigned, "Pick at least one person.", people);
        }

        if (request.RequireTotal && sum != totalUnits)
        {
            return new SplitPreviewResponse(false, assigned, "Give out all " + totalUnits.ToString(CultureInfo.InvariantCulture) + " units.", people);
        }

        return new SplitPreviewResponse(true, assigned, string.Empty, people);
    }

    private static string[] SplitAmounts(int lineCents, int taxCents, int[] units, int memberCount)
    {
        var result = new string[memberCount];
        if (units.Length == 0 || units.All(u => u <= 0))
        {
            for (var i = 0; i < memberCount; i++)
            {
                result[i] = "$0.00";
            }

            return result;
        }

        var shares = ItemSplitter.SplitItem(lineCents, taxCents, units);
        for (var i = 0; i < memberCount; i++)
        {
            var share = i < shares.Length ? shares[i] : new PersonShare(0, 0);
            result[i] = FormatAmount(share.ItemCents, share.TaxCents);
        }

        return result;
    }

    private static string FormatAmount(int itemCents, int taxCents)
    {
        if (itemCents == 0 && taxCents == 0)
        {
            return "$0.00";
        }

        if (taxCents > 0)
        {
            return MoneyFormat.Dollars(itemCents) + " + " + MoneyFormat.Dollars(taxCents) + " HST";
        }

        return MoneyFormat.Dollars(itemCents);
    }

    private static string DetectMode(DraftItem item, int memberCount)
    {
        if (item.Units.Length == 0 || item.Units.All(u => u == 0))
        {
            return "everyone";
        }

        var nonZero = 0;
        var first = -1;
        var allSame = true;
        for (var i = 0; i < item.Units.Length; i++)
        {
            var value = item.Units[i];
            if (value > 0)
            {
                nonZero++;
                if (first < 0)
                {
                    first = value;
                }
                else if (value != first)
                {
                    allSame = false;
                }
            }
        }

        if (nonZero == 1)
        {
            return "one";
        }

        if (nonZero == memberCount && allSame)
        {
            return "everyone";
        }

        return "some";
    }

    private static string ResolveShareStyle(DraftItem item, int totalUnits, string mode, string? styleOverride)
    {
        if (string.Equals(mode, "one", StringComparison.Ordinal))
        {
            return "equal";
        }

        if (string.Equals(mode, "everyone", StringComparison.Ordinal))
        {
            return "equal";
        }

        if (string.Equals(styleOverride, "units", StringComparison.Ordinal) && totalUnits > 1)
        {
            return "units";
        }

        if (string.Equals(styleOverride, "equal", StringComparison.Ordinal))
        {
            return "equal";
        }

        if (totalUnits <= 1)
        {
            return "equal";
        }

        if (item.Units.Length == 0 || item.Units.All(u => u == 0))
        {
            return "equal";
        }

        var first = -1;
        for (var i = 0; i < item.Units.Length; i++)
        {
            var value = item.Units[i];
            if (value <= 0)
            {
                continue;
            }

            if (first < 0)
            {
                first = value;
            }
            else if (value != first)
            {
                return "units";
            }
        }

        return "equal";
    }

    private static bool IsValidUnits(int[] units)
    {
        for (var i = 0; i < units.Length; i++)
        {
            if (units[i] < 0 || units[i] > 999)
            {
                return false;
            }
        }

        return true;
    }

    private static IReadOnlyList<SplitPreviewPersonDto> ZeroPeople(DraftBill bill)
    {
        return bill.Members.Select(m => new SplitPreviewPersonDto(m.UserId, "$0.00")).ToList();
    }

    private static string BuildHstText(DraftItem item, decimal hstPercent)
    {
        if (!item.HasHst)
        {
            return "No HST";
        }

        return MoneyFormat.Dollars(item.TaxCents) + " HST (" + hstPercent.ToString("0.##", CultureInfo.InvariantCulture) + "%)";
    }

    private static string BuildTotalWithTaxText(DraftItem item)
    {
        if (item.TaxCents > 0)
        {
            return MoneyFormat.Dollars(item.LineCents + item.TaxCents) + " w/ tax";
        }

        return MoneyFormat.Dollars(item.LineCents);
    }
}
