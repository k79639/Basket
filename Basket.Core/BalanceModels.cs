namespace Basket.Core;

public sealed record Debt(string CreditorId, string DebtorId, int Cents);

public sealed record Payment(string FromId, string ToId, int Cents);

public sealed record PairBalance(string DebtorId, string CreditorId, int Cents);

public sealed record UserBalance(
    IReadOnlyList<PairBalance> YouOwe,
    IReadOnlyList<PairBalance> OwedToYou,
    int TotalYouOwe,
    int TotalOwedToYou,
    int NetCents);
