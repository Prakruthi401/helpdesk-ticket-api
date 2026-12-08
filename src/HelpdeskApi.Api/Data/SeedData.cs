using HelpdeskApi.Models;
using HelpdeskApi.Services;

namespace HelpdeskApi.Data;

public static class SeedData
{
    public static void Load(HelpdeskContext db)
    {
        if (db.Tickets.Any()) return;

        var now = DateTime.UtcNow;
        Ticket Make(string title, string desc, string email, int cat, TicketPriority p, TicketStatus s, double ageHours)
        {
            var created = now.AddHours(-ageHours);
            return new Ticket
            {
                Title = title, Description = desc, RequesterEmail = email, CategoryId = cat,
                Priority = p, Status = s, CreatedAt = created, DueAt = created + TicketRules.SlaFor(p),
                ResolvedAt = s is TicketStatus.Resolved or TicketStatus.Closed ? created.AddHours(5) : null
            };
        }

        db.Tickets.AddRange(
            Make("Laptop will not boot", "The laptop shows a black screen after the logo and restarts in a loop.",
                "ravi.kumar@example.com", 1, TicketPriority.High, TicketStatus.Open, 30),
            Make("VPN drops every 10 minutes", "The office VPN disconnects on the home Wi-Fi and has to be reconnected.",
                "meena.rao@example.com", 3, TicketPriority.Medium, TicketStatus.InProgress, 20),
            Make("Reset my email password", "I am locked out of my mailbox after three wrong attempts.",
                "arjun.s@example.com", 4, TicketPriority.Critical, TicketStatus.Resolved, 12),
            Make("Install Visual Studio 2022", "Need Visual Studio 2022 with the ASP.NET workload on my new machine.",
                "divya.n@example.com", 2, TicketPriority.Low, TicketStatus.Open, 6),
            Make("Printer on 2nd floor offline", "Nobody on the second floor can print since this morning.",
                "kiran.p@example.com", 1, TicketPriority.Medium, TicketStatus.Closed, 80));
        db.SaveChanges();

        db.Comments.AddRange(
            new Comment { TicketId = 2, Author = "Support", Text = "Collected the VPN client logs, checking the keep alive settings.", CreatedAt = now.AddHours(-18) },
            new Comment { TicketId = 3, Author = "Support", Text = "Password reset link sent to the registered phone.", CreatedAt = now.AddHours(-8) });
        db.SaveChanges();
    }
}
