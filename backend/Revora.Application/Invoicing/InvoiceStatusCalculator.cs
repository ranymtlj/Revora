using Revora.Domain.Enums;

namespace Revora.Application.Invoicing;

public static class InvoiceStatusCalculator
{
    // current: the status stored now; validPaid: sum of Valid payments; today: UTC date
    public static InvoiceStatus Evaluate(InvoiceStatus current, decimal total, decimal validPaid, DateTime dueDate, DateTime today)
    {
        if (current == InvoiceStatus.Cancelled) return InvoiceStatus.Cancelled;   // 1. final
        if (current == InvoiceStatus.Draft) return InvoiceStatus.Draft;           // 2. not issued yet

        var balance = total - validPaid;

        if (balance <= 0) return InvoiceStatus.Paid;                              // 3.
        if (today.Date > dueDate.Date) return InvoiceStatus.Overdue;              // 4. wins over partially paid (D6)
        if (validPaid > 0) return InvoiceStatus.PartiallyPaid;                    // 5.
        return InvoiceStatus.Issued;                                              // 6.
    }
}