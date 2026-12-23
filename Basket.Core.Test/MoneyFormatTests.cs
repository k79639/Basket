using Basket.Core;

namespace Basket.Core.Test;

public class MoneyFormatTests
{
    [Theory]
    [InlineData(2180, "$21.80")]
    [InlineData(5, "$0.05")]
    [InlineData(0, "$0.00")]
    [InlineData(123456, "$1,234.56")]
    [InlineData(-299, "-$2.99")]
    public void Dollars_ReturnsExpectedString(int cents, string expected)
    {
        var result = MoneyFormat.Dollars(cents);

        Assert.Equal(expected, result);
    }

    [Theory]
    [InlineData(1250, "12.50")]
    [InlineData(5, "0.05")]
    [InlineData(0, "0.00")]
    [InlineData(123456, "1234.56")]
    [InlineData(-299, "-2.99")]
    public void Plain_ReturnsExpectedString(int cents, string expected)
    {
        var result = MoneyFormat.Plain(cents);

        Assert.Equal(expected, result);
    }
}
