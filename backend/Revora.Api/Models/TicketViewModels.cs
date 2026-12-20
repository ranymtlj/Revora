using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc.Rendering;
using Revora.Domain.Entities;
using Revora.Domain.Enums;

namespace Revora.Api.Models;

public class TicketFormViewModel
{
    [Range(1, int.MaxValue, ErrorMessage = "Select a customer")]
    public int CustomerId { get; set; }

    [Required, StringLength(200)]
    public string Title { get; set; } = string.Empty;

    [Required]
    public string Description { get; set; } = string.Empty;

    public TicketPriority Priority { get; set; } = TicketPriority.Medium;

    public List<SelectListItem> Customers { get; set; } = new();
}

public class TicketRow
{
    public int TicketId { get; set; }
    public string Title { get; set; } = string.Empty;
    public string CustomerName { get; set; } = string.Empty;
    public TicketPriority Priority { get; set; }
    public TicketStatus Status { get; set; }
    public int? AssignedTo { get; set; }
    public string? AssigneeName { get; set; }
    public DateTime CreatedAt { get; set; }
}

public class TicketDetailsViewModel
{
    public SupportTicket Ticket { get; set; } = null!;
    public string CustomerName { get; set; } = string.Empty;
    public string? AssigneeName { get; set; }
    public List<TicketStatus> NextStatuses { get; set; } = new();
    public List<SelectListItem> Agents { get; set; } = new();
    public List<TimelineEvent> Events { get; set; } = new();
}