namespace Basket.Services;

public sealed record SplitPersonVm(string UserId, string Name, string Initials, bool IsYou, int Units, string AmountText);

public sealed record SplitItemVm(
    int BillId,
    int ItemId,
    string Name,
    bool HasHst,
    string QtyText,
    string HstText,
    string PriceText,
    string TotalWithTaxText,
    int TotalUnits,
    string Mode,
    string ShareStyle,
    IReadOnlyList<SplitPersonVm> People,
    int Index,
    int Count,
    int? PreviousItemId,
    int? NextItemId,
    string? Error);

public sealed record SplitPreviewRequest(int[] Units, bool RequireTotal);

public sealed record SplitPreviewPersonDto(string UserId, string AmountText);

public sealed record SplitPreviewResponse(bool Valid, string AssignedText, string Message, IReadOnlyList<SplitPreviewPersonDto> People);
