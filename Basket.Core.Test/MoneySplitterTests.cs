using Basket.Core;

namespace Basket.Core.Test;

public class MoneySplitterTests
{
    [Fact]
    public void SplitEvenly_899Into3_ReturnsExpectedShares()
    {
        var result = MoneySplitter.SplitEvenly(899, 3);

        Assert.Equal(new[] { 300, 300, 299 }, result);
    }

    [Fact]
    public void SplitEvenly_299Into4_ReturnsExpectedShares()
    {
        var result = MoneySplitter.SplitEvenly(299, 4);

        Assert.Equal(new[] { 75, 75, 75, 74 }, result);
    }

    [Fact]
    public void SplitEvenly_1000Into3_ReturnsExpectedShares()
    {
        var result = MoneySplitter.SplitEvenly(1000, 3);

        Assert.Equal(new[] { 334, 333, 333 }, result);
    }

    [Fact]
    public void SplitEvenly_1Into3_ReturnsExpectedShares()
    {
        var result = MoneySplitter.SplitEvenly(1, 3);

        Assert.Equal(new[] { 1, 0, 0 }, result);
    }

    [Fact]
    public void SplitEvenly_0Into5_ReturnsAllZeros()
    {
        var result = MoneySplitter.SplitEvenly(0, 5);

        Assert.Equal(new[] { 0, 0, 0, 0, 0 }, result);
    }

    [Fact]
    public void SplitEvenly_100Into1_ReturnsSingleShare()
    {
        var result = MoneySplitter.SplitEvenly(100, 1);

        Assert.Equal(new[] { 100 }, result);
    }

    [Fact]
    public void SplitEvenly_Negative299Into4_ReturnsExpectedShares()
    {
        var result = MoneySplitter.SplitEvenly(-299, 4);

        Assert.Equal(new[] { -75, -75, -75, -74 }, result);
    }

    [Fact]
    public void SplitEvenly_PartsZero_ThrowsArgumentOutOfRangeException()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => MoneySplitter.SplitEvenly(100, 0));
    }

    [Fact]
    public void SplitEvenly_RangeOfTotalsAndParts_SumIsExactAndSharesDifferByAtMostOne()
    {
        for (var total = -500; total <= 500; total++)
        {
            for (var parts = 1; parts <= 12; parts++)
            {
                var result = MoneySplitter.SplitEvenly(total, parts);

                Assert.Equal(parts, result.Length);
                Assert.Equal(total, result.Sum());

                var min = result.Min();
                var max = result.Max();
                Assert.True(max - min <= 1);
            }
        }
    }
}
