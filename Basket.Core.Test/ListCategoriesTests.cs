using Basket.Core;

namespace Basket.Core.Test;

public class ListCategoriesTests
{
    [Fact]
    public void All_Has11Items_InOrder()
    {
        Assert.Equal(
            new[]
            {
                ListCategory.Produce,
                ListCategory.Dairy,
                ListCategory.Meat,
                ListCategory.Bakery,
                ListCategory.Pantry,
                ListCategory.Frozen,
                ListCategory.Snacks,
                ListCategory.Drinks,
                ListCategory.Household,
                ListCategory.PersonalCare,
                ListCategory.Other
            },
            ListCategories.All.ToArray());
        Assert.Equal(11, ListCategories.All.Count);
    }

    [Fact]
    public void DisplayName_SpecialCases()
    {
        Assert.Equal("Dairy & eggs", ListCategories.DisplayName(ListCategory.Dairy));
        Assert.Equal("Personal care", ListCategories.DisplayName(ListCategory.PersonalCare));
    }

    [Fact]
    public void TryParse_AcceptsExactNamesIgnoringCase()
    {
        Assert.True(ListCategories.TryParse("Dairy", out var dairy));
        Assert.Equal(ListCategory.Dairy, dairy);

        Assert.True(ListCategories.TryParse("dairy", out var lower));
        Assert.Equal(ListCategory.Dairy, lower);

        Assert.True(ListCategories.TryParse("PersonalCare", out var personal));
        Assert.Equal(ListCategory.PersonalCare, personal);
    }

    [Fact]
    public void TryParse_RefusesInvalidValues()
    {
        Assert.False(ListCategories.TryParse("7", out _));
        Assert.False(ListCategories.TryParse("", out _));
        Assert.False(ListCategories.TryParse(null, out _));
        Assert.False(ListCategories.TryParse("Nope", out _));
        Assert.False(ListCategories.TryParse("99", out _));
    }
}
