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

    [Fact]
    public void AllocateBillTax_MixedTaxableItems_AllocatesExpectedTax()
    {
        var result = TaxCalculator.AllocateBillTax(new[] { 1000, 500, 300 }, new[] { true, false, true }, 13m, null);

        Assert.Equal(new[] { 130, 0, 39 }, result);
    }

    [Fact]
    public void AllocateBillTax_EqualTaxableItems_SumMatchesBillTaxNotRoundedParts()
    {
        var result = TaxCalculator.AllocateBillTax(new[] { 333, 333, 333 }, new[] { true, true, true }, 13m, null);

        Assert.Equal(new[] { 44, 43, 43 }, result);
        Assert.Equal(130, result.Sum());
    }

    [Fact]
    public void AllocateBillTax_ReceiptTaxProvided_AllocatesReceiptTax()
    {
        var result = TaxCalculator.AllocateBillTax(new[] { 1000, 500 }, new[] { true, true }, 13m, 195);

        Assert.Equal(new[] { 130, 65 }, result);
    }

    [Fact]
    public void AllocateBillTax_ReceiptTaxProvidedSingleItem_UsesReceiptTax()
    {
        var result = TaxCalculator.AllocateBillTax(new[] { 1000 }, new[] { true }, 13m, 131);

        Assert.Equal(new[] { 131 }, result);
    }

    [Fact]
    public void AllocateBillTax_NoTaxableItemsAndNoReceiptTax_ReturnsZeros()
    {
        var result = TaxCalculator.AllocateBillTax(new[] { 500, 500 }, new[] { false, false }, 13m, null);

        Assert.Equal(new[] { 0, 0 }, result);
    }

    [Fact]
    public void AllocateBillTax_NonTaxableItemWithZeroReceiptTax_ReturnsZero()
    {
        var result = TaxCalculator.AllocateBillTax(new[] { 500 }, new[] { false }, 13m, 0);

        Assert.Equal(new[] { 0 }, result);
    }

    [Fact]
    public void AllocateBillTax_NonTaxableItemsWithPositiveReceiptTax_ThrowsInvalidOperationException()
    {
        Assert.Throws<InvalidOperationException>(() => TaxCalculator.AllocateBillTax(new[] { 500 }, new[] { false }, 13m, 50));
    }

    [Fact]
    public void AllocateBillTax_DifferentArrayLengths_ThrowsArgumentException()
    {
        Assert.Throws<ArgumentException>(() => TaxCalculator.AllocateBillTax(new[] { 100, 200 }, new[] { true }, 13m, null));
    }

    [Fact]
    public void AllocateBillTax_NegativeItem_ThrowsArgumentOutOfRangeException()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => TaxCalculator.AllocateBillTax(new[] { -1, 200 }, new[] { true, true }, 13m, null));
    }

    [Fact]
    public void AllocateBillTax_EmptyArrays_ReturnsEmpty()
    {
        var result = TaxCalculator.AllocateBillTax(Array.Empty<int>(), Array.Empty<bool>(), 13m, null);

        Assert.Empty(result);
    }

    [Fact]
    public void AllocateBillTax_RangeOfCases_SumMatchesTotalTaxAndNonTaxableGetZero()
    {
        var cases = new[]
        {
            (Items: new[] { 1000, 500, 300 }, Taxable: new[] { true, false, true }),
            (Items: new[] { 333, 333, 333 }, Taxable: new[] { true, true, true }),
            (Items: new[] { 100, 200, 300, 400 }, Taxable: new[] { false, true, false, true }),
            (Items: new[] { 0, 500, 0 }, Taxable: new[] { true, true, false })
        };

        foreach (var testCase in cases)
        {
            var taxableTotal = 0;
            for (var i = 0; i < testCase.Items.Length; i++)
            {
                if (testCase.Taxable[i])
                {
                    taxableTotal += testCase.Items[i];
                }
            }

            var computedTotalTax = TaxCalculator.CalculateTax(taxableTotal, 13m);
            var receiptTotals = new int?[] { null, computedTotalTax, computedTotalTax + 1 };

            foreach (var receiptTotal in receiptTotals)
            {
                var result = TaxCalculator.AllocateBillTax(testCase.Items, testCase.Taxable, 13m, receiptTotal);
                var expectedTotal = receiptTotal ?? computedTotalTax;

                Assert.Equal(testCase.Items.Length, result.Length);
                Assert.Equal(expectedTotal, result.Sum());

                for (var i = 0; i < result.Length; i++)
                {
                    if (!testCase.Taxable[i])
                    {
                        Assert.Equal(0, result[i]);
                    }
                }
            }
        }
    }
}
