using HelpdeskApi.Models;

namespace HelpdeskApi.Services;

// Business rules kept in one small static class so they are easy to unit test.
public static class TicketRules
{
    // Hours allowed to resolve a ticket, by priority.
    public static TimeSpan SlaFor(TicketPriority priority) => priority switch
    {
        TicketPriority.Critical => TimeSpan.FromHours(4),
        TicketPriority.High => TimeSpan.FromHours(24),
        TicketPriority.Medium => TimeSpan.FromHours(72),
        _ => TimeSpan.FromHours(120)
    };

    public static bool CanMove(TicketStatus from, TicketStatus to) => (from, to) switch
    {
        (TicketStatus.Open, TicketStatus.InProgress) => true,
        (TicketStatus.Open, TicketStatus.Closed) => true,
        (TicketStatus.InProgress, TicketStatus.Resolved) => true,
        (TicketStatus.InProgress, TicketStatus.Open) => true,
        (TicketStatus.Resolved, TicketStatus.Closed) => true,
        (TicketStatus.Resolved, TicketStatus.InProgress) => true,
        _ => false
    };

    public static bool IsOverdue(Ticket t, DateTime nowUtc) =>
        t.Status is TicketStatus.Open or TicketStatus.InProgress && t.DueAt < nowUtc;
}
