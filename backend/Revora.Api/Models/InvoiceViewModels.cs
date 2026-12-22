using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc.Rendering;
using Revora.Application.Invoicing;
using Revora.Domain.Entities;
using Revora.Domain.Enums;

namespace Revora.Api.Models;

public class InvoiceLineForm
{
    public string? Description { get; set; }
    public decimal? Quantity { get; set; }
    public decimal? UnitPrice { get; set; }
    public decimal? DiscountPercent { get; set; }
    public decimal? DiscountAmount { get; set; }
    public decimal? TaxRate { get; set; } = 19m;   // demo default, see "points to confirm" in the sheet

    public bool IsBlank =>
        string.IsNullOrWhiteSpace(Description) && Quantity is null && UnitPrice is null;
}

public class InvoiceFormViewModel
{
    [Range(1, int.MaxValue, ErrorMessage = "Select a customer")]
    public int CustomerId { get; set; }

    [DataType(DataType.Date)]
    public DateTime DueDate { get; set; } = DateTime.UtcNow.Date.AddDays(30);

    public List<InvoiceLineForm> Lines { get; set; } = new();
    public List<SelectListItem> Customers { get; set; } = new();
}

public class InvoiceRow
{
    public int InvoiceId { get; set; }
    public string InvoiceNumber { get; set; } = string.Empty;
    public string CustomerName { get; set; } = string.Empty;
    public DateTime DueDate { get; set; }
    public decimal Total { get; set; }
    public decimal Balance { get; set; }
    public InvoiceStatus Status { get; set; }
}

public class InvoiceLineRow
{
    public string Description { get; set; } = string.Empty;
    public decimal Quantity { get; set; }
    public decimal UnitPrice { get; set; }
    public LineResult Result { get; set; } = null!;
}

public class InvoiceDetailsViewModel
{
    public Invoice Invoice { get; set; } = null!;
    public string CustomerName { get; set; } = string.Empty;
    public List<InvoiceLineRow> Lines { get; set; } = new();
    public decimal Subtotal { get; set; }
    public decimal TaxTotal { get; set; }
}