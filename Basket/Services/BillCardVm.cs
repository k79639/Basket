namespace Basket.Services;

public sealed record BillCardVm(
    int BillId,
    string StoreName,
    string DateText,
    string PayerText,
    string TotalText,
    string ShareText);
