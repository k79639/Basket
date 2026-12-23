namespace Basket.Core;

public sealed record CalcItem(int ItemId, int LineCents, bool HasHst, int[] Units);

public sealed record ItemCalcResult(int ItemId, int TaxCents, bool IsSplit, PersonShare[] Shares);

public sealed record BillCalcResult(
    IReadOnlyList<ItemCalcResult> Items,
    PersonShare[] PersonTotals,
    IReadOnlyList<int> UnsplitItemIds,
    int UnsplitItemCents,
    int UnsplitTaxCents,
    int ItemsCents,
    int TaxCents,
    int UnallocatedTaxCents,
    int GrandTotalCents,
    int AssignedCents,
    int OwedToPayerCents);
