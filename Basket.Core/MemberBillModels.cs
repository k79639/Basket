namespace Basket.Core;

public sealed record ShareInput(string UserId, int Units, int ItemCents, int TaxCents);

public sealed record ItemInput(
    int ItemId,
    int Position,
    string Name,
    bool HasHst,
    int Quantity,
    int UnitsPerPack,
    int LineCents,
    IReadOnlyList<ShareInput> Shares);

public sealed record MemberBillLine(
    int ItemId,
    string Name,
    bool HasHst,
    int ItemCents,
    int TaxCents,
    int TotalCents,
    int MyUnits,
    int TotalUnits,
    IReadOnlyList<string> OtherUserIds,
    bool IsEveryone);

public sealed record MemberBillResult(
    IReadOnlyList<MemberBillLine> OnlyYours,
    IReadOnlyList<MemberBillLine> Split,
    int OnlyYoursItemCents,
    int OnlyYoursTaxCents,
    int SplitItemCents,
    int SplitTaxCents,
    int ItemCents,
    int TaxCents,
    int TotalCents);
