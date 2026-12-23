namespace Basket.Services;

public sealed record BannerVm(string State, string Title, string Detail);

public sealed record DraftRowVm(
    int ItemId,
    string Name,
    bool HasHst,
    string QtyText,
    string SplitText,
    bool IsSplit,
    string PriceText);

public sealed record DraftPageVm(
    int BillId,
    string StoreName,
    string HeaderLine,
    BannerVm Banner,
    IReadOnlyList<DraftRowVm> Rows,
    string ItemsText,
    string TaxText,
    string TotalText,
    bool HasItems);

public sealed record DraftCardVm(
    int BillId,
    string StoreName,
    string DateText,
    string ItemsText);
