using HelpdeskApi.Models;
using HelpdeskApi.Services;
using Xunit;

namespace HelpdeskApi.Tests;

public class TicketRulesTests
{
    [Theory]
    [InlineData(TicketStatus.Open, TicketStatus.InProgress, true)]
    [InlineData(TicketStatus.Open, TicketStatus.Resolved, false)]
    [InlineData(TicketStatus.InProgress, TicketStatus.Resolved, true)]
    [InlineData(TicketStatus.Resolved, TicketStatus.Closed, true)]
    [InlineData(TicketStatus.Closed, TicketStatus.Open, false)]
    public void Status_moves_follow_the_workflow(TicketStatus from, TicketStatus to, bool allowed)
    {
        Assert.Equal(allowed, TicketRules.CanMove(from, to));
    }

    [Fact]
    public void Critical_tickets_have_a_shorter_deadline_than_low_ones()
    {
        Assert.True(TicketRules.SlaFor(TicketPriority.Critical) < TicketRules.SlaFor(TicketPriority.Low));
    }

    [Fact]
    public void Only_active_tickets_can_be_overdue()
    {
        var now = DateTime.UtcNow;
        var open = new Ticket { Status = TicketStatus.Open, DueAt = now.AddHours(-1) };
        var closed = new Ticket { Status = TicketStatus.Closed, DueAt = now.AddHours(-1) };
        var onTime = new Ticket { Status = TicketStatus.InProgress, DueAt = now.AddHours(1) };

        Assert.True(TicketRules.IsOverdue(open, now));
        Assert.False(TicketRules.IsOverdue(closed, now));
        Assert.False(TicketRules.IsOverdue(onTime, now));
    }
}
