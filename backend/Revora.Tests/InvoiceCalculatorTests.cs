using Revora.Application.Invoicing;
using Xunit;

namespace Revora.Tests;

public class InvoiceCalculatorTests
{
    [Fact]
    public void T04_ExampleA_Totals()
    {
        var totals = InvoiceCalculator.Calculate(new[]
        {
            new LineInput(3m, 100.00m, 10m, null, 19m),
            new LineInput(2m, 49.99m, null, null, 19m)
        });

        Assert.Equal(369.98m, totals.Subtotal);
        Assert.Equal(70.30m, totals.TaxTotal);
        Assert.Equal(440.28m, totals.Total);
    }

    [Fact]
    public void T04b_MidpointRoundsAwayFromZero()
    {
        var line = InvoiceCalculator.CalculateLine(new LineInput(1m, 10.50m, null, null, 5m));

        Assert.Equal(0.53m, line.Tax);
        Assert.Equal(11.03m, line.LineTotal);
    }

    [Fact]
    public void T04c_RoundingIsPerLine()
    {
        var oneLine = new LineInput(1m, 1.50m, null, null, 5m);
        var totals = InvoiceCalculator.Calculate(new[] { oneLine, oneLine, oneLine });

        Assert.Equal(0.24m, totals.TaxTotal);
        Assert.Equal(4.74m, totals.Total);
    }

    [Fact]
    public void FixedDiscountLargerThanLine_IsRefused()
    {
        var errors = InvoiceCalculator.Validate(new[]
        {
            new LineInput(1m, 10.00m, null, 15.00m, 0m)
        });

        Assert.NotEmpty(errors);
    }
}