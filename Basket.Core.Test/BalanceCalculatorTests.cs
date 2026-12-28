namespace Basket.Core.Test;

public class BalanceCalculatorTests
{
    private static readonly Debt[] DemoBillDebts =
    [
        new Debt("maya", "alex", 1690),
        new Debt("maya", "jordan", 871),
        new Debt("maya", "sam", 869)
    ];

    private static readonly Debt[] SecondBillDebts =
    [
        new Debt("maya", "alex", 2285),
        new Debt("maya", "jordan", 1895),
        new Debt("maya", "sam", 2498)
    ];

    private static readonly Debt[] ThirdBillDebts =
    [
        new Debt("alex", "maya", 1000),
        new Debt("alex", "jordan", 500)
    ];

    private static readonly Payment[] NoPayments = [];

    [Fact]
    public void DemoBill_DebtsToPayer_AndUserBalances()
    {
        var pairs = BalanceCalculator.Pairs(DemoBillDebts, NoPayments);

        Assert.Equal(
            new[]
            {
                new PairBalance("alex", "maya", 1690),
                new PairBalance("jordan", "maya", 871),
                new PairBalance("sam", "maya", 869)
            },
            pairs);

        var maya = BalanceCalculator.ForUser("maya", pairs);
        Assert.Empty(maya.YouOwe);
        Assert.Equal(pairs, maya.OwedToYou);
        Assert.Equal(0, maya.TotalYouOwe);
        Assert.Equal(3430, maya.TotalOwedToYou);
        Assert.Equal(3430, maya.NetCents);

        var alex = BalanceCalculator.ForUser("alex", pairs);
        Assert.Equal(new[] { new PairBalance("alex", "maya", 1690) }, alex.YouOwe);
        Assert.Empty(alex.OwedToYou);
        Assert.Equal(1690, alex.TotalYouOwe);
        Assert.Equal(0, alex.TotalOwedToYou);
        Assert.Equal(-1690, alex.NetCents);
    }

    [Fact]
    public void TwoBills_SumDebtsToPayer()
    {
        var debts = DemoBillDebts.Concat(SecondBillDebts).ToArray();
        var pairs = BalanceCalculator.Pairs(debts, NoPayments);

        Assert.Equal(
            new[]
            {
                new PairBalance("alex", "maya", 3975),
                new PairBalance("jordan", "maya", 2766),
                new PairBalance("sam", "maya", 3367)
            },
            pairs);

        var maya = BalanceCalculator.ForUser("maya", pairs);
        Assert.Equal(10108, maya.TotalOwedToYou);
        Assert.Equal(10108, maya.NetCents);
    }

    [Fact]
    public void ThirdBill_NetsOnlyDirectPairs_NoChainNetting()
    {
        var debts = DemoBillDebts.Concat(SecondBillDebts).Concat(ThirdBillDebts).ToArray();
        var pairs = BalanceCalculator.Pairs(debts, NoPayments);

        Assert.Equal(
            new[]
            {
                new PairBalance("jordan", "alex", 500),
                new PairBalance("alex", "maya", 2975),
                new PairBalance("jordan", "maya", 2766),
                new PairBalance("sam", "maya", 3367)
            },
            pairs);

        var alex = BalanceCalculator.ForUser("alex", pairs);
        Assert.Equal(new[] { new PairBalance("alex", "maya", 2975) }, alex.YouOwe);
        Assert.Equal(new[] { new PairBalance("jordan", "alex", 500) }, alex.OwedToYou);
        Assert.Equal(2975, alex.TotalYouOwe);
        Assert.Equal(500, alex.TotalOwedToYou);
        Assert.Equal(-2475, alex.NetCents);
    }

    [Fact]
    public void PartialPayment_ReducesDebt()
    {
        var debts = DemoBillDebts.Concat(SecondBillDebts).Concat(ThirdBillDebts).ToArray();
        var pairs = BalanceCalculator.Pairs(debts, new[] { new Payment("alex", "maya", 2000) });

        Assert.Contains(new PairBalance("alex", "maya", 975), pairs);
    }

    [Fact]
    public void ExactPayment_RemovesPair()
    {
        var debts = DemoBillDebts.Concat(SecondBillDebts).Concat(ThirdBillDebts).ToArray();
        var pairs = BalanceCalculator.Pairs(debts, new[] { new Payment("alex", "maya", 2975) });

        Assert.DoesNotContain(pairs, p => p.DebtorId == "alex" && p.CreditorId == "maya");
        Assert.Equal(3, pairs.Count);
    }

    [Fact]
    public void Overpayment_FlipsPair()
    {
        var debts = DemoBillDebts.Concat(SecondBillDebts).Concat(ThirdBillDebts).ToArray();
        var pairs = BalanceCalculator.Pairs(debts, new[] { new Payment("alex", "maya", 5000) });

        Assert.Contains(new PairBalance("maya", "alex", 2025), pairs);
        Assert.DoesNotContain(pairs, p => p.DebtorId == "alex" && p.CreditorId == "maya");
    }

    [Fact]
    public void PaymentFromCreditorToDebtor_IncreasesDebt()
    {
        var debts = DemoBillDebts.Concat(SecondBillDebts).Concat(ThirdBillDebts).ToArray();
        var pairs = BalanceCalculator.Pairs(debts, new[] { new Payment("maya", "alex", 100) });

        Assert.Equal(
            new[]
            {
                new PairBalance("jordan", "alex", 500),
                new PairBalance("alex", "maya", 3075),
                new PairBalance("jordan", "maya", 2766),
                new PairBalance("sam", "maya", 3367)
            },
            pairs);
    }

    [Fact]
    public void SelfPairsAndZeroCents_AreIgnored()
    {
        var debts = new[]
        {
            new Debt("maya", "maya", 500),
            new Debt("maya", "alex", 0),
            new Debt("maya", "alex", 100)
        };
        var payments = new[]
        {
            new Payment("alex", "alex", 300),
            new Payment("alex", "maya", 0)
        };

        Assert.Equal(new[] { new PairBalance("alex", "maya", 100) }, BalanceCalculator.Pairs(debts, payments));
    }

    [Fact]
    public void EmptyLists_AndUnknownUser_GiveEmptyResults()
    {
        Assert.Empty(BalanceCalculator.Pairs(Array.Empty<Debt>(), Array.Empty<Payment>()));

        var pairs = BalanceCalculator.Pairs(DemoBillDebts, NoPayments);
        var unknown = BalanceCalculator.ForUser("nobody", pairs);

        Assert.Empty(unknown.YouOwe);
        Assert.Empty(unknown.OwedToYou);
        Assert.Equal(0, unknown.TotalYouOwe);
        Assert.Equal(0, unknown.TotalOwedToYou);
        Assert.Equal(0, unknown.NetCents);
    }

    [Fact]
    public void NegativeCents_Throws()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() =>
            BalanceCalculator.Pairs(new[] { new Debt("maya", "alex", -1) }, NoPayments));
        Assert.Throws<ArgumentOutOfRangeException>(() =>
            BalanceCalculator.Pairs(Array.Empty<Debt>(), new[] { new Payment("alex", "maya", -1) }));
    }

    [Fact]
    public void NullLists_Throw()
    {
        Assert.Throws<ArgumentNullException>(() => BalanceCalculator.Pairs(null!, NoPayments));
        Assert.Throws<ArgumentNullException>(() => BalanceCalculator.Pairs(Array.Empty<Debt>(), null!));
        Assert.Throws<ArgumentNullException>(() => BalanceCalculator.ForUser("maya", null!));
    }

    [Fact]
    public void EmptyIds_Throw()
    {
        Assert.Throws<ArgumentException>(() =>
            BalanceCalculator.Pairs(new[] { new Debt("", "alex", 100) }, NoPayments));
        Assert.Throws<ArgumentException>(() =>
            BalanceCalculator.Pairs(new[] { new Debt("maya", null!, 100) }, NoPayments));
        Assert.Throws<ArgumentException>(() =>
            BalanceCalculator.Pairs(Array.Empty<Debt>(), new[] { new Payment("", "maya", 100) }));
        Assert.Throws<ArgumentException>(() =>
            BalanceCalculator.Pairs(Array.Empty<Debt>(), new[] { new Payment("alex", "", 100) }));
    }

    [Fact]
    public void ResultDoesNotFitInInt_ThrowsOverflow()
    {
        var debts = new[]
        {
            new Debt("maya", "alex", 2_000_000_000),
            new Debt("maya", "alex", 2_000_000_000)
        };

        Assert.Throws<OverflowException>(() => BalanceCalculator.Pairs(debts, NoPayments));
    }

    [Fact]
    public void ReversedInputOrder_ProducesSameResult()
    {
        var debts = DemoBillDebts.Concat(SecondBillDebts).Concat(ThirdBillDebts).ToArray();
        var payments = new[] { new Payment("alex", "maya", 2000), new Payment("sam", "maya", 150) };
        var expected = BalanceCalculator.Pairs(debts, payments);

        var reversed = BalanceCalculator.Pairs(debts.Reverse().ToArray(), payments.Reverse().ToArray());

        Assert.Equal(expected, reversed);
    }

    [Fact]
    public void RandomFixedSeed_NetsToZeroAndHasNoDuplicatePairs()
    {
        var random = new Random(4242);
        var users = new[] { "maya", "alex", "jordan", "sam", "chris", "pat" };
        var userCount = 4 + random.Next(3);
        var pool = users.Take(userCount).ToArray();

        var debts = new List<Debt>(30);
        for (var i = 0; i < 30; i++)
        {
            var creditor = pool[random.Next(userCount)];
            var debtor = pool[random.Next(userCount)];
            debts.Add(new Debt(creditor, debtor, random.Next(1, 5001)));
        }

        var payments = new List<Payment>(10);
        for (var i = 0; i < 10; i++)
        {
            var from = pool[random.Next(userCount)];
            var to = pool[random.Next(userCount)];
            payments.Add(new Payment(from, to, random.Next(1, 5001)));
        }

        var pairs = BalanceCalculator.Pairs(debts, payments);

        var seen = new HashSet<(string Debtor, string Creditor)>();
        foreach (var pair in pairs)
        {
            Assert.True(pair.Cents > 0);
            Assert.NotEqual(pair.DebtorId, pair.CreditorId);
            Assert.True(seen.Add((pair.DebtorId, pair.CreditorId)));
        }

        var sumOfNet = pool.Sum(id => (long)BalanceCalculator.ForUser(id, pairs).NetCents);
        Assert.Equal(0, sumOfNet);
    }
}
