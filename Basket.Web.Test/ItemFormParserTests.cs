using Basket.Services;

namespace Basket.Web.Test;

public class ItemFormParserTests
{
    [Fact]
    public void GoodForm_Parses()
    {
        var ok = ItemFormParser.TryParse(" Milk ", "2", "3", "12.50", true, out var item, out var errors);

        Assert.True(ok);
        Assert.Empty(errors);
        Assert.NotNull(item);
        Assert.Equal("Milk", item!.Name);
        Assert.Null(item.RawName);
        Assert.Equal(2, item.Quantity);
        Assert.Equal(3, item.UnitsPerPack);
        Assert.Equal(1250, item.LineCents);
        Assert.True(item.HasHst);
    }

    [Fact]
    public void EmptyQuantityAndUnits_DefaultToOne()
    {
        var ok = ItemFormParser.TryParse("Bread", "", " ", "$1.99", false, out var item, out var errors);

        Assert.True(ok);
        Assert.Empty(errors);
        Assert.Equal(1, item!.Quantity);
        Assert.Equal(1, item.UnitsPerPack);
    }

    [Theory]
    [InlineData("0")]
    [InlineData("1000")]
    [InlineData("abc")]
    [InlineData("1.5")]
    [InlineData("-1")]
    public void BadQuantity_IsRefused(string quantity)
    {
        var ok = ItemFormParser.TryParse("Bread", quantity, "1", "1.00", false, out var item, out var errors);

        Assert.False(ok);
        Assert.Null(item);
        Assert.Equal("Use a whole number from 1 to 999.", errors["quantity"]);
    }

    [Fact]
    public void TrimmedSpacesQuantity_IsAccepted()
    {
        var ok = ItemFormParser.TryParse("Bread", " 2 ", "1", "1.00", false, out var item, out var errors);

        Assert.True(ok);
        Assert.Empty(errors);
        Assert.Equal(2, item!.Quantity);
    }

    [Fact]
    public void QuantityTimesUnitsTooLarge_FailsOnUnitsPerPack()
    {
        var ok = ItemFormParser.TryParse("Milk bags", "500", "2", "5.00", false, out var item, out var errors);

        Assert.False(ok);
        Assert.Null(item);
        Assert.Equal("Quantity times units per pack must be 999 or less.", errors["unitsPerPack"]);
        Assert.False(errors.ContainsKey("quantity"));
    }

    [Theory]
    [InlineData("12.50", 1250)]
    [InlineData("$12.5", 1250)]
    [InlineData("1,234.50", 123450)]
    public void GoodPrices_Parse(string price, int expectedCents)
    {
        var ok = ItemFormParser.TryParse("Bread", "1", "1", price, false, out var item, out var errors);

        Assert.True(ok);
        Assert.Empty(errors);
        Assert.Equal(expectedCents, item!.LineCents);
    }

    [Theory]
    [InlineData("")]
    [InlineData("12.505")]
    [InlineData("12,50")]
    [InlineData("abc")]
    public void BadPrices_Fail(string price)
    {
        var ok = ItemFormParser.TryParse("Bread", "1", "1", price, false, out var item, out var errors);

        Assert.False(ok);
        Assert.Null(item);
        var expected = string.IsNullOrWhiteSpace(price)
            ? "Type the price from the right side of the receipt line."
            : "Type an amount like 12.50.";
        Assert.Equal(expected, errors["price"]);
    }

    [Fact]
    public void BlankName_Fails()
    {
        var ok = ItemFormParser.TryParse("   ", "1", "1", "1.00", false, out var item, out var errors);

        Assert.False(ok);
        Assert.Null(item);
        Assert.Equal("Type the item name.", errors["name"]);
    }

    [Fact]
    public void TooLongName_Fails()
    {
        var name = new string('a', 201);
        var ok = ItemFormParser.TryParse(name, "1", "1", "1.00", false, out var item, out var errors);

        Assert.False(ok);
        Assert.Null(item);
        Assert.Equal("Keep the name under 200 characters.", errors["name"]);
    }

    [Fact]
    public void BadFields_ReturnExpectedKeys()
    {
        var ok = ItemFormParser.TryParse("", "abc", "1000", "", false, out var item, out var errors);

        Assert.False(ok);
        Assert.Null(item);
        Assert.Equal(new[] { "name", "price", "quantity", "unitsPerPack" }, errors.Keys.OrderBy(x => x).ToArray());
    }
}
