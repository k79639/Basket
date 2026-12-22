namespace Basket.Core;

public static class TaxCalculator
{
    public static int CalculateTax(int taxableCents, decimal ratePercent)
    {
        var tax = taxableCents * ratePercent / 100m;
        return (int)Math.Round(tax, 0, MidpointRounding.AwayFromZero);
    }

    public static int[] AllocateProportionally(int[] weights, int totalCents)
    {
        if (weights.Length == 0)
        {
            if (totalCents == 0)
            {
                return Array.Empty<int>();
            }

            throw new InvalidOperationException("Cannot allocate total cents when there are no weights.");
        }

        long weightSum = 0;
        for (var i = 0; i < weights.Length; i++)
        {
            if (weights[i] < 0)
            {
                throw new ArgumentOutOfRangeException(nameof(weights));
            }

            weightSum += weights[i];
        }

        if (weightSum == 0)
        {
            if (totalCents == 0)
            {
                return new int[weights.Length];
            }

            throw new InvalidOperationException("Cannot allocate total cents when all weights are zero.");
        }

        var sign = totalCents < 0 ? -1 : 1;
        var absTotal = (long)Math.Abs((long)totalCents);
        var result = new int[weights.Length];
        var remainders = new long[weights.Length];
        long allocated = 0;

        for (var i = 0; i < weights.Length; i++)
        {
            var product = absTotal * weights[i];
            result[i] = (int)(product / weightSum);
            remainders[i] = product % weightSum;
            allocated += result[i];
        }

        var leftover = absTotal - allocated;
        var indices = new int[weights.Length];
        for (var i = 0; i < indices.Length; i++)
        {
            indices[i] = i;
        }

        Array.Sort(indices, (a, b) =>
        {
            var cmp = remainders[b].CompareTo(remainders[a]);
            if (cmp != 0)
            {
                return cmp;
            }

            return a.CompareTo(b);
        });

        for (var k = 0; k < leftover; k++)
        {
            result[indices[k]] += 1;
        }

        if (sign < 0)
        {
            for (var i = 0; i < result.Length; i++)
            {
                result[i] = -result[i];
            }
        }

        return result;
    }
}
