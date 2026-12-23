using Basket.Core;

namespace Basket.Core.Test;

public class ReceiptCheckerTests
{
    [Fact]
    public void Check_AllReceiptNumbersNull_NotChecked()
    {
        var result = ReceiptChecker.Check(
            new[] { 1000, 500, 300 },
            new[] { true, false, true },
            13m,
            null,
            null,
            null);

        Assert.Equal(1800, result.ItemsCents);
        Assert.Equal(169, result.ExpectedTaxCents);
        Assert.Equal(169, result.UsedTaxCents);
        Assert.Equal(1969, result.ExpectedTotalCents);
        Assert.Null(result.SubtotalDiffCents);
        Assert.Null(result.TaxDiffCents);
        Assert.Null(result.TotalDiffCents);
        Assert.Equal(ReceiptCheckStatus.NotChecked, result.Status);
    }

    [Fact]
    public void Check_AllMatch_Matches()
    {
        var result = ReceiptChecker.Check(
            new[] { 1000, 500, 300 },
            new[] { true, false, true },
            13m,
            1800,
            169,
            1969);

        Assert.Equal(0, result.SubtotalDiffCents);
        Assert.Equal(0, result.TaxDiffCents);
        Assert.Equal(0, result.TotalDiffCents);
        Assert.Equal(ReceiptCheckStatus.Matches, result.Status);
    }

    [Fact]
    public void Check_SubtotalOff_Off()
    {
        var result = ReceiptChecker.Check(
            new[] { 1000, 500, 300 },
            new[] { true, false, true },
            13m,
            2000,
            169,
            1969);

        Assert.Equal(200, result.SubtotalDiffCents);
        Assert.Equal(ReceiptCheckStatus.Off, result.Status);
    }

    [Fact]
    public void Check_TaxFarOff_UsesReceiptTaxAndOff()
    {
        var result = ReceiptChecker.Check(
            new[] { 1000, 500, 300 },
            new[] { true, false, true },
            13m,
            1800,
            130,
            1930);

        Assert.Equal(-39, result.TaxDiffCents);
        Assert.Equal(130, result.UsedTaxCents);
        Assert.Equal(0, result.TotalDiffCents);
        Assert.Equal(ReceiptCheckStatus.Off, result.Status);
    }

    [Fact]
    public void Check_TaxOneCentOff_Matches()
    {
        var result = ReceiptChecker.Check(
            new[] { 1000, 500, 300 },
            new[] { true, false, true },
            13m,
            1800,
            170,
            1970);

        Assert.Equal(1, result.TaxDiffCents);
        Assert.Equal(ReceiptCheckStatus.Matches, result.Status);
    }

    [Fact]
    public void Check_OnlyTotalMatches_Matches()
    {
        var result = ReceiptChecker.Check(
            new[] { 1000, 500, 300 },
            new[] { true, false, true },
            13m,
            null,
            null,
            1969);

        Assert.Null(result.SubtotalDiffCents);
        Assert.Null(result.TaxDiffCents);
        Assert.Equal(0, result.TotalDiffCents);
        Assert.Equal(ReceiptCheckStatus.Matches, result.Status);
    }

    [Fact]
    public void Check_OnlyTotalOff_Off()
    {
        var result = ReceiptChecker.Check(
            new[] { 1000, 500, 300 },
            new[] { true, false, true },
            13m,
            null,
            null,
            2000);

        Assert.Equal(31, result.TotalDiffCents);
        Assert.Equal(ReceiptCheckStatus.Off, result.Status);
    }

    [Fact]
    public void Check_DifferentListLengths_Throws()
    {
        Assert.Throws<ArgumentException>(() =>
            ReceiptChecker.Check(new[] { 1000, 500 }, new[] { true }, 13m, null, null, null));
    }

    [Fact]
    public void Check_NegativeLine_Throws()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() =>
            ReceiptChecker.Check(new[] { 1000, -1 }, new[] { true, false }, 13m, null, null, null));
    }
}
