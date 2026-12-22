namespace Basket.Core;

public static class MoneySplitter
{
    public static int[] SplitEvenly(int totalCents, int parts)
    {
        if (parts < 1)
        {
            throw new ArgumentOutOfRangeException(nameof(parts));
        }

        var result = new int[parts];
        var baseAmount = totalCents / parts;
        var remainder = totalCents % parts;

        if (remainder < 0)
        {
            remainder = -remainder;
        }

        var sign = totalCents < 0 ? -1 : 1;

        for (var i = 0; i < parts; i++)
        {
            result[i] = baseAmount;
            if (i < remainder)
            {
                result[i] += sign;
            }
        }

        return result;
    }
}
