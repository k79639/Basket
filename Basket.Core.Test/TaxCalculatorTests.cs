using Basket.Core;

namespace Basket.Core.Test;

public class TaxCalculatorTests
{
    [Theory]
    [InlineData(1000, 13, 130)]
    [InlineData(499, 13, 65)]
    [InlineData(899, 13, 117)]
    [InlineData(50, 13, 7)]
    [InlineData(1, 13, 0)]
    [InlineData(0, 13, 0)]
    [InlineData(1398, 13, 182)]
    public void CalculateTax_ReturnsExpectedRoundedCents(int taxableCents, decimal ratePercent, int expected)
    {
        var result = TaxCalculator.CalculateTax(taxableCents, ratePercent);

        Assert.Equal(expected, result);
    }

    [Fact]
    public void AllocateProportionally_EqualWeights_SplitsEvenly()
    {
        var result = TaxCalculator.AllocateProportionally(new[] { 100, 100, 100 }, 39);

        Assert.Equal(new[] { 13, 13, 13 }, result);
    }

    [Fact]
    public void AllocateProportionally_CloseWeights_DistributesByLargestRemainder()
    {
        var result = TaxCalculator.AllocateProportionally(new[] { 333, 333, 334 }, 100);

        Assert.Equal(new[] { 33, 33, 34 }, result);
    }

    [Fact]
    public void AllocateProportionally_TieGivesLowerIndexFirst()
    {
        var result = TaxCalculator.AllocateProportionally(new[] { 1, 1 }, 1);

        Assert.Equal(new[] { 1, 0 }, result);
    }

    [Fact]
    public void AllocateProportionally_ZeroWeightGetsNone()
    {
        var result = TaxCalculator.AllocateProportionally(new[] { 0, 5 }, 10);

        Assert.Equal(new[] { 0, 10 }, result);
    }

    [Fact]
    public void AllocateProportionally_RealisticTaxWeights_MatchesExpectedTax()
    {
        var result = TaxCalculator.AllocateProportionally(new[] { 499, 899 }, 182);

        Assert.Equal(new[] { 65, 117 }, result);
    }

    [Fact]
    public void AllocateProportionally_NegativeWeight_ThrowsArgumentOutOfRangeException()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => TaxCalculator.AllocateProportionally(new[] { -1, 2 }, 10));
    }

    [Fact]
    public void AllocateProportionally_AllZeroWeightsWithNonZeroTotal_ThrowsInvalidOperationException()
    {
        Assert.Throws<InvalidOperationException>(() => TaxCalculator.AllocateProportionally(new[] { 0, 0 }, 5));
    }

    [Fact]
    public void AllocateProportionally_RangeOfWeightsAndTotals_SumIsAlwaysExact()
    {
        var weightLists = new[]
        {
            new[] { 1 },
            new[] { 1, 1 },
            new[] { 1, 2, 3 },
            new[] { 333, 333, 334 },
            new[] { 0, 5, 5 },
            new[] { 499, 899 },
            new[] { 10, 0, 0, 10 },
            new[] { 7, 7, 7, 7, 7 }
        };

        foreach (var weights in weightLists)
        {
            for (var total = 0; total <= 300; total++)
            {
                var result = TaxCalculator.AllocateProportionally(weights, total);

                Assert.Equal(weights.Length, result.Length);
                Assert.Equal(total, result.Sum());
            }
        }
    }
}
