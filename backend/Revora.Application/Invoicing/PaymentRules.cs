using System.Globalization;
using Revora.Domain.Enums;

namespace Revora.Application.Invoicing;

public static class PaymentRules
{
    // returns an error message, or null when the payment is acceptable
    public static string? Validate(decimal amount, DateTime paymentDate, DateTime today, decimal balance, InvoiceStatus status)
    {
        // P3: only Issued, Partially paid or Overdue invoices accept payments
        if (status == InvoiceStatus.Paid)
            return "This invoice is already paid.";

        if (status is not (InvoiceStatus.Issued or InvoiceStatus.PartiallyPaid or InvoiceStatus.Overdue))
            return $"Payments are not accepted on a {status} invoice.";

        // M5: more than zero, at most two decimals
        if (amount <= 0 || decimal.Round(amount, 2) != amount)
            return "The amount must be greater than 0 with at most two decimals.";

        // P2 / D1: never more than the balance
        if (amount > balance)
            return $"Payment exceeds the balance of {balance.ToString("0.00", CultureInfo.InvariantCulture)}.";

        // section 7: no payment dated in the future
        if (paymentDate.Date > today.Date)
            return "The payment date cannot be in the future.";

        return null;
    }
}