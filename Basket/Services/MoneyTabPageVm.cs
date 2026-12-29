namespace Basket.Services;

public sealed record MoneyTabPageVm(
    bool CanStartBill,
    IReadOnlyList<DraftCardVm> Drafts,
    MoneyTabVm Bills,
    BalanceVm? Balance = null);
