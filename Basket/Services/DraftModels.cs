using Basket.Core;

namespace Basket.Services;

public enum DraftStatus
{
    Ok,
    NotFound,
    Locked,
    Invalid
}

public sealed record DraftResult<T>(DraftStatus Status, T? Value, string? Error)
{
    public static DraftResult<T> Ok(T value) => new(DraftStatus.Ok, value, null);
    public static DraftResult<T> NotFound() => new(DraftStatus.NotFound, default, null);
    public static DraftResult<T> Locked() => new(DraftStatus.Locked, default, null);
    public static DraftResult<T> Invalid(string message) => new(DraftStatus.Invalid, default, message);
}

public sealed record DraftMember(string UserId, string Name, bool IsPayer);

public sealed record DraftItem(
    int ItemId,
    int Position,
    string Name,
    string? RawName,
    int Quantity,
    int UnitsPerPack,
    int LineCents,
    bool HasHst,
    int[] Units,
    int TaxCents,
    bool IsSplit);

public sealed record DraftBill(
    int BillId,
    string StoreName,
    DateOnly PurchasedOn,
    decimal HstPercent,
    IReadOnlyList<DraftMember> Members,
    IReadOnlyList<DraftItem> Items,
    int? ReceiptSubtotalCents,
    int? ReceiptTaxCents,
    int? ReceiptTotalCents,
    BillCalcResult Calc,
    ReceiptCheckResult Check);

public sealed record NewItem(
    string Name,
    string? RawName,
    int Quantity,
    int UnitsPerPack,
    int LineCents,
    bool HasHst);
