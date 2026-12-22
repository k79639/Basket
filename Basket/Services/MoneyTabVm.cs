namespace Basket.Services;

public sealed record MoneyTabVm(
    BillCardVm? Latest,
    IReadOnlyList<BillCardVm> History);
