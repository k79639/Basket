namespace Basket.Core;

public static class BalanceCalculator
{
    public static IReadOnlyList<PairBalance> Pairs(IReadOnlyList<Debt> debts, IReadOnlyList<Payment> payments)
    {
        ArgumentNullException.ThrowIfNull(debts);
        ArgumentNullException.ThrowIfNull(payments);

        var nets = new Dictionary<(string First, string Second), long>();

        foreach (var debt in debts)
        {
            if (debt is null)
            {
                throw new ArgumentException("Debt cannot be null.", nameof(debts));
            }

            if (debt.Cents < 0)
            {
                throw new ArgumentOutOfRangeException(nameof(debts), "Debt cents cannot be negative.");
            }

            var key = CanonicalPair(debt.CreditorId, debt.DebtorId, nameof(debts));
            if (key.First == key.Second || debt.Cents == 0)
            {
                continue;
            }

            var debtorIsFirst = StringComparer.Ordinal.Equals(key.First, debt.DebtorId);
            Add(nets, key, (debtorIsFirst ? 1L : -1L) * debt.Cents);
        }

        foreach (var payment in payments)
        {
            if (payment is null)
            {
                throw new ArgumentException("Payment cannot be null.", nameof(payments));
            }

            if (payment.Cents < 0)
            {
                throw new ArgumentOutOfRangeException(nameof(payments), "Payment cents cannot be negative.");
            }

            var key = CanonicalPair(payment.FromId, payment.ToId, nameof(payments));
            if (key.First == key.Second || payment.Cents == 0)
            {
                continue;
            }

            var senderIsFirst = StringComparer.Ordinal.Equals(key.First, payment.FromId);
            Add(nets, key, (senderIsFirst ? -1L : 1L) * payment.Cents);
        }

        var result = new List<PairBalance>();
        foreach (var ((first, second), net) in nets)
        {
            if (net == 0)
            {
                continue;
            }

            if (net > int.MaxValue || net < -int.MaxValue)
            {
                throw new OverflowException("Balance does not fit in int.");
            }

            var debtor = net > 0 ? first : second;
            var creditor = net > 0 ? second : first;
            result.Add(new PairBalance(debtor, creditor, (int)(net > 0 ? net : -net)));
        }

        result.Sort((x, y) =>
        {
            var byCreditor = StringComparer.Ordinal.Compare(x.CreditorId, y.CreditorId);
            return byCreditor != 0
                ? byCreditor
                : StringComparer.Ordinal.Compare(x.DebtorId, y.DebtorId);
        });
        return result;
    }

    public static UserBalance ForUser(string userId, IReadOnlyList<PairBalance> pairs)
    {
        ArgumentNullException.ThrowIfNull(pairs);

        var youOwe = new List<PairBalance>();
        var owedToYou = new List<PairBalance>();
        long totalYouOwe = 0;
        long totalOwedToYou = 0;

        if (!string.IsNullOrWhiteSpace(userId))
        {
            foreach (var pair in pairs)
            {
                if (pair is null)
                {
                    continue;
                }

                if (StringComparer.Ordinal.Equals(pair.DebtorId, userId))
                {
                    youOwe.Add(pair);
                    totalYouOwe += pair.Cents;
                }
                else if (StringComparer.Ordinal.Equals(pair.CreditorId, userId))
                {
                    owedToYou.Add(pair);
                    totalOwedToYou += pair.Cents;
                }
            }
        }

        return new UserBalance(
            youOwe,
            owedToYou,
            ToInt(totalYouOwe),
            ToInt(totalOwedToYou),
            ToInt(totalOwedToYou - totalYouOwe));
    }

    private static (string First, string Second) CanonicalPair(string? a, string? b, string paramName)
    {
        if (string.IsNullOrWhiteSpace(a) || string.IsNullOrWhiteSpace(b))
        {
            throw new ArgumentException("Ids cannot be empty.", paramName);
        }

        return StringComparer.Ordinal.Compare(a, b) <= 0 ? (a, b) : (b, a);
    }

    private static void Add(Dictionary<(string First, string Second), long> nets, (string First, string Second) key, long delta)
    {
        nets.TryGetValue(key, out var current);
        nets[key] = checked(current + delta);
    }

    private static int ToInt(long value)
    {
        if (value > int.MaxValue || value < int.MinValue)
        {
            throw new OverflowException("Balance does not fit in int.");
        }

        return (int)value;
    }
}
