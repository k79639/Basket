namespace Basket.Core;

public readonly record struct PersonShare(int ItemCents, int TaxCents)
{
    public int TotalCents => ItemCents + TaxCents;
}
