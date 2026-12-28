namespace Basket.Services;

public sealed record SettleCard(
    string OtherUserId,
    string OtherName,
    string OtherInitials,
    bool YouOwe,
    int Cents,
    int BillCount);

public sealed record PaymentRow(
    int PaymentId,
    string FromName,
    string ToName,
    bool IReceived,
    int Cents,
    DateTimeOffset CreatedAt,
    bool Undone,
    bool CanUndo);

public sealed record SettleOverview(
    IReadOnlyList<SettleCard> Cards,
    int TotalYouOwe,
    int TotalOwedToYou,
    IReadOnlyList<PaymentRow> Recent);
