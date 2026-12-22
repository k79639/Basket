using Basket.Core;

namespace Basket.Core.Test;

public class NameHelperTests
{
    [Fact]
    public void Initials_TwoWords_ReturnsFirstLetters()
    {
        var result = NameHelper.Initials("Alex Smith");

        Assert.Equal("AS", result);
    }

    [Fact]
    public void Initials_OneWord_ReturnsFirstTwoLetters()
    {
        var result = NameHelper.Initials("Maya");

        Assert.Equal("MA", result);
    }

    [Fact]
    public void Initials_SingleLetter_ReturnsThatLetter()
    {
        var result = NameHelper.Initials("J");

        Assert.Equal("J", result);
    }

    [Fact]
    public void Initials_Whitespace_ReturnsQuestionMark()
    {
        var result = NameHelper.Initials("  ");

        Assert.Equal("?", result);
    }

    [Fact]
    public void Initials_Null_ReturnsQuestionMark()
    {
        var result = NameHelper.Initials(null);

        Assert.Equal("?", result);
    }

    [Fact]
    public void Initials_ThreeWords_ReturnsFirstTwoInitials()
    {
        var result = NameHelper.Initials("jordan lee kim");

        Assert.Equal("JL", result);
    }

    [Fact]
    public void DisplayOrEmailName_DisplayNamePresent_ReturnsDisplayName()
    {
        var result = NameHelper.DisplayOrEmailName("Sam", "sam@example.com");

        Assert.Equal("Sam", result);
    }

    [Fact]
    public void DisplayOrEmailName_BlankDisplayName_UsesEmailLocalPartCapitalized()
    {
        var result = NameHelper.DisplayOrEmailName(" ", "alex@example.com");

        Assert.Equal("Alex", result);
    }

    [Fact]
    public void DisplayOrEmailName_BothBlank_ReturnsSomeone()
    {
        var result = NameHelper.DisplayOrEmailName("", " ");

        Assert.Equal("Someone", result);
    }
}
