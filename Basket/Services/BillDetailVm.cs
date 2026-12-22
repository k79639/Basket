namespace Basket.Services;

public sealed record BillDetailVm(
    string HeaderLine,
    string ShareText,
    string ReceiptTotalText,
    string HstText,
    IReadOnlyList<LineVm> OnlyYours,
    string OnlyYoursTotalText,
    IReadOnlyList<LineVm> Split,
    string SplitTotalText);
