using Basket.Core;

namespace Basket.Core.Test;

public class MoneyParserTests
{
    [Theory]
    [InlineData("12.50", 1250)]
    [InlineData("12", 1200)]
    [InlineData("12.5", 1250)]
    [InlineData("$12.50", 1250)]
    [InlineData(".99", 99)]
    [InlineData("0", 0)]
    [InlineData("1,234.50", 123450)]
    [InlineData(" 7.05 ", 705)]
    [InlineData("12.", 1200)]
    [InlineData("12,345", 1234500)]
    public void TryParseCents_Accepted_ReturnsExpected(string text, int expected)
    {
        var ok = MoneyParser.TryParseCents(text, out var cents);

        Assert.True(ok);
        Assert.Equal(expected, cents);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("abc")]
    [InlineData("12.505")]
    [InlineData("1.2.3")]
    [InlineData("-5")]
    [InlineData("1,23")]
    [InlineData("12,50")]
    [InlineData("$")]
    [InlineData(".")]
    [InlineData("1e5")]
    [InlineData("1 000")]
    [InlineData("100000000")]
    public void TryParseCents_Refused_ReturnsFalse(string? text)
    {
        var ok = MoneyParser.TryParseCents(text, out var cents);

        Assert.False(ok);
        Assert.Equal(0, cents);
    }

    [Fact]
    public void TryParseCents_AllowNegative_ParsesNegativeValues()
    {
        Assert.True(MoneyParser.TryParseCents("-2.99", out var cents, allowNegative: true));
        Assert.Equal(-299, cents);

        Assert.True(MoneyParser.TryParseCents("-$2.99", out cents, allowNegative: true));
        Assert.Equal(-299, cents);
    }
}
