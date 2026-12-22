using Basket.Core;

namespace Basket.Services;

public sealed record BillListItem(
    int BillId,
    string StoreName,
    DateOnly PurchasedOn,
    string PayerName,
    bool PaidByMe,
    int TotalCents,
    int MyShareCents);

public sealed record BillDetail(
    int BillId,
    string StoreName,
    DateOnly PurchasedOn,
    string PayerName,
    bool PaidByMe,
    int ReceiptTotalCents,
    int MemberCount,
    MemberBillResult Result,
    IReadOnlyDictionary<string, string> Names);
