using Revora.Application.Invoicing;
using Revora.Domain.Enums;
using Xunit;

namespace Revora.Tests;

public class PaymentRulesTests
{
    private static readonly DateTime Due = new(2026, 11, 30);
    private static readonly DateTime Nov20 = new(2026, 11, 20);

    [Fact]
    public void ExampleD_FullSequence()
    {
        // step 2: pay 400 on 1000
        Assert.Null(PaymentRules.Validate(400m, Nov20, Nov20, 1000m, InvoiceStatus.Issued));
        Assert.Equal(InvoiceStatus.PartiallyPaid, InvoiceStatusCalculator.Evaluate(InvoiceStatus.Issued, 1000m, 400m, Due, Nov20));

        // step 3: pay 100, balance 600 -> 500 (T-05)
        Assert.Null(PaymentRules.Validate(100m, Nov20, Nov20, 600m, InvoiceStatus.PartiallyPaid));

        // step 4: pay 600 on a balance of 500 (T-06a)
        var error = PaymentRules.Validate(600m, Nov20, Nov20, 500m, InvoiceStatus.PartiallyPaid);
        Assert.NotNull(error);
        Assert.Contains("500.00", error);

        // step 5: pay 500 -> Paid
        Assert.Null(PaymentRules.Validate(500m, Nov20, Nov20, 500m, InvoiceStatus.PartiallyPaid));
        Assert.Equal(InvoiceStatus.Paid, InvoiceStatusCalculator.Evaluate(InvoiceStatus.PartiallyPaid, 1000m, 1000m, Due, Nov20));

        // step 6: pay 10 on a paid invoice (T-06b)
        Assert.NotNull(PaymentRules.Validate(10m, Nov20, Nov20, 0m, InvoiceStatus.Paid));
    }

    [Theory]
    [InlineData(InvoiceStatus.Draft)]
    [InlineData(InvoiceStatus.Cancelled)]
    [InlineData(InvoiceStatus.Paid)]
    public void T06b_PaymentRefusedOnDraftCancelledOrPaid(InvoiceStatus status)
    {
        Assert.NotNull(PaymentRules.Validate(10m, Nov20, Nov20, 100m, status));
    }

    [Fact]
    public void ThreeDecimalsAndFutureDateAreRefused()
    {
        Assert.NotNull(PaymentRules.Validate(10.005m, Nov20, Nov20, 100m, InvoiceStatus.Issued));
        Assert.NotNull(PaymentRules.Validate(10m, Nov20.AddDays(1), Nov20, 100m, InvoiceStatus.Issued));
    }

    [Fact]
    public void T07a_DueDay_IsNotOverdue()
    {
        Assert.Equal(InvoiceStatus.PartiallyPaid, InvoiceStatusCalculator.Evaluate(InvoiceStatus.PartiallyPaid, 1000m, 400m, Due, Due));
    }

    [Fact]
    public void T07b_DayAfterDue_IsOverdue()
    {
        Assert.Equal(InvoiceStatus.Overdue, InvoiceStatusCalculator.Evaluate(InvoiceStatus.PartiallyPaid, 1000m, 400m, Due, Due.AddDays(1)));
    }

    [Fact]
    public void T07c_FullPaymentOnOverdue_IsPaid()
    {
        Assert.Equal(InvoiceStatus.Paid, InvoiceStatusCalculator.Evaluate(InvoiceStatus.Overdue, 1000m, 1000m, Due, Due.AddDays(2)));
    }

    [Fact]
    public void T07d_CancellingAPayment_ReEvaluatesTheStatus()
    {
        // paid 1000, the 100 payment is cancelled -> 900 paid
        Assert.Equal(InvoiceStatus.PartiallyPaid, InvoiceStatusCalculator.Evaluate(InvoiceStatus.Paid, 1000m, 900m, Due, Nov20));
        Assert.Equal(InvoiceStatus.Overdue, InvoiceStatusCalculator.Evaluate(InvoiceStatus.Paid, 1000m, 900m, Due, Due.AddDays(3)));
    }

    [Fact]
    public void DraftAndCancelledNeverChange_AndZeroTotalIsPaid()
    {
        Assert.Equal(InvoiceStatus.Draft, InvoiceStatusCalculator.Evaluate(InvoiceStatus.Draft, 100m, 0m, Due, Nov20));
        Assert.Equal(InvoiceStatus.Cancelled, InvoiceStatusCalculator.Evaluate(InvoiceStatus.Cancelled, 100m, 0m, Due, Nov20));
        Assert.Equal(InvoiceStatus.Paid, InvoiceStatusCalculator.Evaluate(InvoiceStatus.Issued, 0m, 0m, Due, Nov20));
    }
}