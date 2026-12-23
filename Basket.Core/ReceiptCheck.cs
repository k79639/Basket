namespace Basket.Core;

public enum ReceiptCheckStatus
{
    NotChecked,
    Matches,
    Off
}

public sealed record ReceiptCheckResult(
    int ItemsCents,
    int ExpectedTaxCents,
    int UsedTaxCents,
    int ExpectedTotalCents,
    int? SubtotalDiffCents,
    int? TaxDiffCents,
    int? TotalDiffCents,
    ReceiptCheckStatus Status);

public static class ReceiptChecker
{
    public static ReceiptCheckResult Check(
        IReadOnlyList<int> lineCents,
        IReadOnlyList<bool> hasHst,
        decimal hstPercent,
        int? receiptSubtotalCents,
        int? receiptTaxCents,
        int? receiptTotalCents)
    {
        ArgumentNullException.ThrowIfNull(lineCents);
        ArgumentNullException.ThrowIfNull(hasHst);

        if (lineCents.Count != hasHst.Count)
        {
            throw new ArgumentException("Line and tax lists must have the same length.");
        }

        var itemsCents = 0;
        var hstItemsCents = 0;
        for (var i = 0; i < lineCents.Count; i++)
        {
            var cents = lineCents[i];
            if (cents < 0)
            {
                throw new ArgumentOutOfRangeException(nameof(lineCents), "Line amounts cannot be negative.");
            }

            itemsCents = checked(itemsCents + cents);
            if (hasHst[i])
            {
                hstItemsCents = checked(hstItemsCents + cents);
            }
        }

        var expectedTaxCents = TaxCalculator.CalculateTax(hstItemsCents, hstPercent);
        var usedTaxCents = receiptTaxCents ?? expectedTaxCents;
        var expectedTotalCents = checked(itemsCents + usedTaxCents);

        var subtotalDiffCents = receiptSubtotalCents.HasValue ? receiptSubtotalCents.Value - itemsCents : (int?)null;
        var taxDiffCents = receiptTaxCents.HasValue ? receiptTaxCents.Value - expectedTaxCents : (int?)null;
        var totalDiffCents = receiptTotalCents.HasValue ? receiptTotalCents.Value - expectedTotalCents : (int?)null;

        var status = ReceiptCheckStatus.NotChecked;
        if (receiptSubtotalCents.HasValue || receiptTaxCents.HasValue || receiptTotalCents.HasValue)
        {
            var subtotalOk = !subtotalDiffCents.HasValue || subtotalDiffCents.Value == 0;
            var totalOk = !totalDiffCents.HasValue || totalDiffCents.Value == 0;
            var taxOk = !taxDiffCents.HasValue || Math.Abs(taxDiffCents.Value) <= 1;
            status = subtotalOk && totalOk && taxOk ? ReceiptCheckStatus.Matches : ReceiptCheckStatus.Off;
        }

        return new ReceiptCheckResult(
            itemsCents,
            expectedTaxCents,
            usedTaxCents,
            expectedTotalCents,
            subtotalDiffCents,
            taxDiffCents,
            totalDiffCents,
            status);
    }
}
