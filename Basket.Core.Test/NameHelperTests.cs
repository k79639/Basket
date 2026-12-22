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

    [Fact]
    public void JoinNames_Empty_ReturnsEmpty()
    {
        Assert.Equal("", NameHelper.JoinNames(Array.Empty<string>()));
    }

    [Fact]
    public void JoinNames_One_ReturnsName()
    {
        Assert.Equal("A", NameHelper.JoinNames(new[] { "A" }));
    }

    [Fact]
    public void JoinNames_Two_UsesAnd()
    {
        Assert.Equal("A and B", NameHelper.JoinNames(new[] { "A", "B" }));
    }

    [Fact]
    public void JoinNames_Three_UsesCommasAndAnd()
    {
        Assert.Equal("A, B and C", NameHelper.JoinNames(new[] { "A", "B", "C" }));
    }

    [Fact]
    public void JoinNames_Four_UsesCommasAndAnd()
    {
        Assert.Equal("A, B, C and D", NameHelper.JoinNames(new[] { "A", "B", "C", "D" }));
    }
}
