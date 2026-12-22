namespace Basket.Services;

public sealed record LineVm(
    string Name,
    bool HasHst,
    string SubText,
    string PriceText);
