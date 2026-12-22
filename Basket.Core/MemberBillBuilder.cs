namespace Basket.Core;

public static class MemberBillBuilder
{
    public static MemberBillResult Build(IReadOnlyList<ItemInput> items, string userId, int memberCount)
    {
        ArgumentNullException.ThrowIfNull(items);
        if (memberCount < 1)
        {
            throw new ArgumentOutOfRangeException(nameof(memberCount));
        }

        var onlyYours = new List<MemberBillLine>();
        var split = new List<MemberBillLine>();

        foreach (var item in items.OrderBy(i => i.Position))
        {
            var participants = item.Shares.Where(s => s.Units > 0).ToList();
            var myShare = participants.FirstOrDefault(s => s.UserId == userId);
            if (myShare == null)
            {
                continue;
            }

            var otherUserIds = participants
                .Where(s => s.UserId != userId)
                .Select(s => s.UserId)
                .ToList();

            var line = new MemberBillLine(
                item.ItemId,
                item.Name,
                item.HasHst,
                myShare.ItemCents,
                myShare.TaxCents,
                myShare.ItemCents + myShare.TaxCents,
                myShare.Units,
                participants.Sum(s => s.Units),
                otherUserIds,
                participants.Count == memberCount && memberCount > 1);

            if (participants.Count == 1)
            {
                onlyYours.Add(line);
            }
            else
            {
                split.Add(line);
            }
        }

        var onlyYoursItemCents = onlyYours.Sum(l => l.ItemCents);
        var onlyYoursTaxCents = onlyYours.Sum(l => l.TaxCents);
        var splitItemCents = split.Sum(l => l.ItemCents);
        var splitTaxCents = split.Sum(l => l.TaxCents);

        return new MemberBillResult(
            onlyYours,
            split,
            onlyYoursItemCents,
            onlyYoursTaxCents,
            splitItemCents,
            splitTaxCents,
            onlyYoursItemCents + splitItemCents,
            onlyYoursTaxCents + splitTaxCents,
            onlyYoursItemCents + onlyYoursTaxCents + splitItemCents + splitTaxCents);
    }
}
