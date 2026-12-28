namespace Basket.Services;

public sealed record SummaryPersonVm(
    string Name,
    string Initials,
    bool IsPayer,
    string TotalText,
    string HstText);

public sealed record SummaryUnsplitVm(
    int ItemId,
    string Name,
    string PriceText);

public sealed record SummaryVm(
    int BillId,
    string StoreName,
    string HeaderLine,
    BannerVm Banner,
    string ItemsText,
    string TaxText,
    string TotalText,
    IReadOnlyList<SummaryPersonVm> People,
    string OwedText,
    IReadOnlyList<SummaryUnsplitVm> Unsplit,
    IReadOnlyList<string> Blockers,
    bool CanFinalize,
    bool NeedsAcceptance,
    string SubtotalInput,
    string TaxInput,
    string TotalInput,
    string SubtotalHint,
    string TaxHint,
    string TotalHint);
