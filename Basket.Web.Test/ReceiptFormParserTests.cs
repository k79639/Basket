using Basket.Services;

namespace Basket.Web.Test;

public class ReceiptFormParserTests
{
    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("  ")]
    public void AllBlank_ReportsErrorOnEachKey(string? blank)
    {
        var ok = ReceiptFormParser.TryParse(blank, blank, blank, out _, out _, out _, out var errors);

        Assert.False(ok);
        Assert.Equal(3, errors.Count);
        Assert.Equal("Type this number from the receipt.", errors["subtotal"]);
        Assert.Equal("Type this number from the receipt.", errors["tax"]);
        Assert.Equal("Type this number from the receipt.", errors["total"]);
    }

    [Fact]
    public void ValidAmounts_ParseToCents()
    {
        var ok = ReceiptFormParser.TryParse("44.88", "3.80", "48.68", out var subtotal, out var tax, out var total, out var errors);

        Assert.True(ok);
        Assert.Equal(4488, subtotal);
        Assert.Equal(380, tax);
        Assert.Equal(4868, total);
        Assert.Empty(errors);
    }

    [Fact]
    public void BadValues_ReportErrorOnTheRightKey()
    {
        Assert.False(ReceiptFormParser.TryParse("abc", "3.80", "48.68", out _, out _, out _, out var subtotalErrors));
        Assert.Equal("Type an amount like 12.50.", Assert.Single(subtotalErrors).Value);
        Assert.Equal("subtotal", Assert.Single(subtotalErrors).Key);

        Assert.False(ReceiptFormParser.TryParse("44.88", "12.505", "48.68", out _, out _, out _, out var taxErrors));
        Assert.Equal("tax", Assert.Single(taxErrors).Key);

        Assert.False(ReceiptFormParser.TryParse("44.88", "3.80", "-1.00", out _, out _, out _, out var totalErrors));
        Assert.Equal("total", Assert.Single(totalErrors).Key);
    }

    [Theory]
    [InlineData("  ", "3.80", "48.68", "subtotal")]
    [InlineData("44.88", "", "48.68", "tax")]
    [InlineData("44.88", "3.80", null, "total")]
    public void OneBlank_ReportsErrorOnlyOnThatKey(string? subtotal, string? tax, string? total, string expectedKey)
    {
        var ok = ReceiptFormParser.TryParse(subtotal, tax, total, out _, out _, out _, out var errors);

        Assert.False(ok);
        Assert.Equal("Type this number from the receipt.", Assert.Single(errors).Value);
        Assert.Equal(expectedKey, Assert.Single(errors).Key);
    }

    [Fact]
    public void SeveralBadKeys_EachGetsAnError()
    {
        var ok = ReceiptFormParser.TryParse("abc", "12.505", "xyz", out _, out _, out _, out var errors);

        Assert.False(ok);
        Assert.Equal(3, errors.Count);
        Assert.Equal("Type an amount like 12.50.", errors["subtotal"]);
        Assert.Equal("Type an amount like 12.50.", errors["tax"]);
        Assert.Equal("Type an amount like 12.50.", errors["total"]);
    }
}
