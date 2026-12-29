using Basket.Core;

namespace Basket.Core.Test;

public class ListItemValidatorTests
{
    [Fact]
    public void TryNormalize_NormalizesNameAndQuantity()
    {
        var ok = ListItemValidator.TryNormalize(" Oat   Milk ", "  2   cartons ", "Dairy", out var item, out var errors);

        Assert.True(ok);
        Assert.NotNull(item);
        Assert.Empty(errors);
        Assert.Equal("Oat Milk", item!.Name);
        Assert.Equal("2 cartons", item.Quantity);
        Assert.Equal(ListCategory.Dairy, item.Category);
    }

    [Fact]
    public void TryNormalize_BlankQuantityBecomesNull()
    {
        var ok = ListItemValidator.TryNormalize("Milk", "   ", "Dairy", out var item, out var errors);

        Assert.True(ok);
        Assert.Empty(errors);
        Assert.Null(item!.Quantity);
    }

    [Fact]
    public void TryNormalize_EmptyNameFails()
    {
        var ok = ListItemValidator.TryNormalize("   ", null, "Dairy", out var item, out var errors);

        Assert.False(ok);
        Assert.Null(item);
        Assert.Equal("Type the item name.", errors["name"]);
    }

    [Fact]
    public void TryNormalize_NameLengthRules()
    {
        var longName = new string('a', 101);
        var okLong = ListItemValidator.TryNormalize(longName, null, "Dairy", out var itemLong, out var errorsLong);

        Assert.False(okLong);
        Assert.Null(itemLong);
        Assert.Equal("Keep the name under 100 characters.", errorsLong["name"]);

        var maxName = new string('a', 100);
        var okMax = ListItemValidator.TryNormalize(maxName, null, "Dairy", out var itemMax, out var errorsMax);

        Assert.True(okMax);
        Assert.Empty(errorsMax);
        Assert.Equal(100, itemMax!.Name.Length);
    }

    [Fact]
    public void TryNormalize_QuantityLengthRules()
    {
        var tooLong = new string('b', 31);
        var okLong = ListItemValidator.TryNormalize("Milk", tooLong, "Dairy", out var itemLong, out var errorsLong);

        Assert.False(okLong);
        Assert.Null(itemLong);
        Assert.Equal("Keep the quantity under 30 characters.", errorsLong["quantity"]);

        var max = new string('b', 30);
        var okMax = ListItemValidator.TryNormalize("Milk", max, "Dairy", out var itemMax, out var errorsMax);

        Assert.True(okMax);
        Assert.Empty(errorsMax);
        Assert.Equal(30, itemMax!.Quantity!.Length);
    }

    [Fact]
    public void TryNormalize_ControlCharacterFails()
    {
        var ok = ListItemValidator.TryNormalize("Milk\u0007", null, "Dairy", out var item, out var errors);

        Assert.False(ok);
        Assert.Null(item);
        Assert.Equal("Use letters, numbers and normal punctuation.", errors["name"]);
    }

    [Fact]
    public void TryNormalize_BadCategoryFails()
    {
        var ok = ListItemValidator.TryNormalize("Milk", null, "Nope", out var item, out var errors);

        Assert.False(ok);
        Assert.Null(item);
        Assert.Equal("Pick a category.", errors["category"]);
    }

    [Fact]
    public void TryNormalize_SeveralBadFieldsGiveSeveralErrors()
    {
        var ok = ListItemValidator.TryNormalize(" ", new string('b', 31), "Nope", out var item, out var errors);

        Assert.False(ok);
        Assert.Null(item);
        Assert.Equal(3, errors.Count);
        Assert.True(errors.ContainsKey("name"));
        Assert.True(errors.ContainsKey("quantity"));
        Assert.True(errors.ContainsKey("category"));
    }

    [Fact]
    public void DuplicateKey_NormalizesAndIgnoresCase()
    {
        Assert.Equal(ListItemValidator.DuplicateKey(" oat milk"), ListItemValidator.DuplicateKey("Oat  Milk"));
        Assert.Equal(string.Empty, ListItemValidator.DuplicateKey(null));
    }
}
