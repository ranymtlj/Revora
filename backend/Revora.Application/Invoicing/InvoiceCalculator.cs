namespace Revora.Application.Invoicing;

public record LineInput(decimal Quantity, decimal UnitPrice, decimal? DiscountPercent, decimal? DiscountAmount, decimal TaxRate);

public record LineResult(decimal Gross, decimal Discount, decimal Net, decimal Tax, decimal LineTotal);

public record InvoiceTotals(IReadOnlyList<LineResult> Lines, decimal Subtotal, decimal TaxTotal, decimal Total);

public static class InvoiceCalculator
{
    
    private static decimal Round(decimal x) => Math.Round(x, 2, MidpointRounding.AwayFromZero);

    public static LineResult CalculateLine(LineInput l)
    {
        var gross = Round(l.Quantity * l.UnitPrice);

        decimal discount = 0m;
        if (l.DiscountPercent is decimal percent)
            discount = Round(gross * percent / 100m);
        else if (l.DiscountAmount is decimal amount)
            discount = amount;

        var net = gross - discount;
        var tax = Round(net * l.TaxRate / 100m);

        return new LineResult(gross, discount, net, tax, net + tax);
    }

    public static InvoiceTotals Calculate(IEnumerable<LineInput> lines)
    {
        var results = lines.Select(CalculateLine).ToList();
        var subtotal = results.Sum(r => r.Net);
        var taxTotal = results.Sum(r => r.Tax);
        return new InvoiceTotals(results, subtotal, taxTotal, subtotal + taxTotal);
    }
    
    public static List<string> Validate(IReadOnlyList<LineInput> lines)
    {
        var errors = new List<string>();

        if (lines.Count == 0)
            errors.Add("An invoice needs at least one line.");

        for (var i = 0; i < lines.Count; i++)
        {
            var l = lines[i];
            var n = i + 1;

            if (l.Quantity <= 0 || decimal.Round(l.Quantity, 2) != l.Quantity)
                errors.Add($"Line {n}: quantity must be greater than 0 with at most two decimals.");

            if (l.UnitPrice < 0 || decimal.Round(l.UnitPrice, 2) != l.UnitPrice)
                errors.Add($"Line {n}: unit price must be 0 or more with at most two decimals.");

            if (l.TaxRate < 0 || l.TaxRate > 100)
                errors.Add($"Line {n}: tax rate must be between 0 and 100.");

            if (l.DiscountPercent is not null && l.DiscountAmount is not null)
                errors.Add($"Line {n}: use a percentage discount or a fixed discount, not both.");

            if (l.DiscountPercent is decimal p && (p < 0 || p > 100))
                errors.Add($"Line {n}: discount percentage must be between 0 and 100.");

            if (l.DiscountAmount is decimal a)
            {
                var gross = Round(l.Quantity * l.UnitPrice);
                if (a < 0 || a > gross)
                    errors.Add($"Line {n}: fixed discount cannot exceed the line amount ({gross}).");
            }
        }

        return errors;
    }
}