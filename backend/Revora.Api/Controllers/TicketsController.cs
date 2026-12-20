using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using Revora.Api.Models;
using Revora.Api.Security;
using Revora.Application.Common;
using Revora.Domain.Entities;
using Revora.Domain.Enums;
using Revora.Infrastructure.Persistence;

namespace Revora.Api.Controllers;

[Authorize(Roles = "Tenant Admin,Support Agent")]
[RequireModule("SERVIQ")]
public class TicketsController : Controller
{
    private readonly RevoraDbContext _db;
    private readonly ICurrentTenant _tenant;

    public TicketsController(RevoraDbContext db, ICurrentTenant tenant)
    {
        _db = db;
        _tenant = tenant;
    }

    private int CurrentUserId => int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);

    // which status can follow which (Open -> Assigned happens only through Assign)
    private static readonly Dictionary<TicketStatus, TicketStatus[]> AllowedTransitions = new()
    {
        [TicketStatus.Open] = Array.Empty<TicketStatus>(),
        [TicketStatus.Assigned] = new[] { TicketStatus.InProgress },
        [TicketStatus.InProgress] = new[] { TicketStatus.WaitingForCustomer, TicketStatus.Resolved },
        [TicketStatus.WaitingForCustomer] = new[] { TicketStatus.InProgress, TicketStatus.Resolved },
        [TicketStatus.Resolved] = new[] { TicketStatus.Closed, TicketStatus.InProgress },
        [TicketStatus.Closed] = Array.Empty<TicketStatus>()
    };

    // ---------- list ----------
    public async Task<IActionResult> Index(TicketStatus? status)
    {
        var query = from t in _db.SupportTickets
                    join c in _db.Customers on t.CustomerId equals c.CustomerId
                    select new TicketRow
                    {
                        TicketId = t.SupportTicketId,
                        Title = t.Title,
                        CustomerName = c.Name,
                        Priority = t.Priority,
                        Status = t.Status,
                        AssignedTo = t.AssignedTo,
                        CreatedAt = t.CreatedAt
                    };

        if (status is not null)
            query = query.Where(r => r.Status == status.Value);

        var rows = await query.OrderByDescending(r => r.CreatedAt).ToListAsync();

        var names = await _db.Users.ToDictionaryAsync(u => u.UserId, u => u.FullName);
        foreach (var r in rows)
            r.AssigneeName = r.AssignedTo is int uid && names.TryGetValue(uid, out var n) ? n : null;

        ViewData["Status"] = status;
        return View(rows);
    }

    // ---------- create ----------
    [HttpGet]
    public async Task<IActionResult> Create()
    {
        var model = new TicketFormViewModel();
        await FillCustomers(model);
        return View(model);
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(TicketFormViewModel model)
    {
        if (ModelState.IsValid)
        {
            // the tenant filter makes this false for another company's customer
            var customerExists = await _db.Customers.AnyAsync(c => c.CustomerId == model.CustomerId);
            if (!customerExists)
                ModelState.AddModelError(nameof(model.CustomerId), "Customer not found.");
        }

        if (!ModelState.IsValid)
        {
            await FillCustomers(model);
            return View(model);
        }

        var ticket = new SupportTicket
        {
            TenantId = _tenant.TenantId,
            CustomerId = model.CustomerId,
            CreatedBy = CurrentUserId,
            Title = model.Title.Trim(),
            Description = model.Description.Trim(),
            Priority = model.Priority
            // Status = Open by default
        };
        _db.SupportTickets.Add(ticket);
        await _db.SaveChangesAsync();

        AddEvent(ticket, "TicketOpened", $"Ticket #{ticket.SupportTicketId} opened: {ticket.Title}");
        await _db.SaveChangesAsync();

        return RedirectToAction(nameof(Details), new { id = ticket.SupportTicketId });
    }

    // ---------- details ----------
    public async Task<IActionResult> Details(int id)
    {
        var model = await BuildDetails(id);
        if (model is null) return NotFound();
        return View(model);
    }

    // ---------- assign ----------
    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Assign(int id, int userId)
    {
        var ticket = await _db.SupportTickets.FirstOrDefaultAsync(t => t.SupportTicketId == id);
        if (ticket is null) return NotFound();

        if (ticket.Status is TicketStatus.Resolved or TicketStatus.Closed)
        {
            TempData["Error"] = "A resolved or closed ticket cannot be assigned. Reopen it first.";
            return RedirectToAction(nameof(Details), new { id });
        }

        // filtered query: an agent from another company is "not found"
        var agent = await _db.Users.FirstOrDefaultAsync(u => u.UserId == userId && u.IsActive);
        if (agent is null)
        {
            TempData["Error"] = "Agent not found.";
            return RedirectToAction(nameof(Details), new { id });
        }

        ticket.AssignedTo = agent.UserId;
        if (ticket.Status == TicketStatus.Open) ticket.Status = TicketStatus.Assigned;
        ticket.UpdatedAt = DateTime.UtcNow;

        AddEvent(ticket, "TicketAssigned", $"Ticket #{ticket.SupportTicketId} assigned to {agent.FullName}");
        await _db.SaveChangesAsync();

        return RedirectToAction(nameof(Details), new { id });
    }

    // ---------- change status ----------
    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> ChangeStatus(int id, TicketStatus newStatus)
    {
        var ticket = await _db.SupportTickets.FirstOrDefaultAsync(t => t.SupportTicketId == id);
        if (ticket is null) return NotFound();

        if (!AllowedTransitions[ticket.Status].Contains(newStatus))
        {
            TempData["Error"] = $"A ticket cannot move from {ticket.Status} to {newStatus}.";
            return RedirectToAction(nameof(Details), new { id });
        }

        var old = ticket.Status;
        ticket.Status = newStatus;
        ticket.UpdatedAt = DateTime.UtcNow;

        if (newStatus == TicketStatus.Resolved) ticket.ResolvedAt = DateTime.UtcNow;
        else if (old == TicketStatus.Resolved) ticket.ResolvedAt = null;   // reopened

        var eventType = newStatus == TicketStatus.Resolved ? "TicketResolved" : "TicketStatusChanged";
        AddEvent(ticket, eventType, $"Ticket #{ticket.SupportTicketId}: {old} -> {newStatus}");
        await _db.SaveChangesAsync();

        return RedirectToAction(nameof(Details), new { id });
    }

    // ---------- helpers ----------
    private void AddEvent(SupportTicket ticket, string eventType, string description)
    {
        _db.TimelineEvents.Add(new TimelineEvent
        {
            TenantId = _tenant.TenantId,
            CustomerId = ticket.CustomerId,
            UserId = CurrentUserId,
            EventType = eventType,
            Description = description,
            SourceModule = "SERVIQ"
        });
    }

    private async Task FillCustomers(TicketFormViewModel model)
    {
        model.Customers = await _db.Customers
            .OrderBy(c => c.Name)
            .Select(c => new SelectListItem(c.Name, c.CustomerId.ToString()))
            .ToListAsync();
    }

    private async Task<TicketDetailsViewModel?> BuildDetails(int id)
    {
        var ticket = await _db.SupportTickets.FirstOrDefaultAsync(t => t.SupportTicketId == id);
        if (ticket is null) return null;

        var customerName = await _db.Customers
            .Where(c => c.CustomerId == ticket.CustomerId)
            .Select(c => c.Name)
            .FirstOrDefaultAsync();

        string? assignee = null;
        if (ticket.AssignedTo is int assignedId)
        {
            assignee = await _db.Users
                .Where(u => u.UserId == assignedId)
                .Select(u => u.FullName)
                .FirstOrDefaultAsync();
        }

        var agents = await _db.Users
            .Where(u => u.IsActive)
            .OrderBy(u => u.FullName)
            .Select(u => new SelectListItem(u.FullName, u.UserId.ToString()))
            .ToListAsync();

        var events = await _db.TimelineEvents
            .Where(e => e.CustomerId == ticket.CustomerId)
            .OrderByDescending(e => e.CreatedAt)
            .Take(10)
            .ToListAsync();

        return new TicketDetailsViewModel
        {
            Ticket = ticket,
            CustomerName = customerName ?? "(unknown)",
            AssigneeName = assignee,
            NextStatuses = AllowedTransitions[ticket.Status].ToList(),
            Agents = agents,
            Events = events
        };
    }
}