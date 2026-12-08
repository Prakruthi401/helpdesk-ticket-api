using HelpdeskApi.Data;
using HelpdeskApi.Dtos;
using HelpdeskApi.Models;
using Microsoft.EntityFrameworkCore;

namespace HelpdeskApi.Services;

public class TicketService
{
    private readonly HelpdeskContext _db;

    public TicketService(HelpdeskContext db) => _db = db;

    public async Task<PagedResult<TicketDto>> SearchAsync(
        TicketStatus? status, TicketPriority? priority, int? categoryId,
        string? search, bool? overdue, int page, int pageSize)
    {
        page = Math.Max(page, 1);
        pageSize = Math.Clamp(pageSize, 1, 50);
        var now = DateTime.UtcNow;

        IQueryable<Ticket> query = _db.Tickets.AsNoTracking().Include(t => t.Category);

        if (status.HasValue) query = query.Where(t => t.Status == status);
        if (priority.HasValue) query = query.Where(t => t.Priority == priority);
        if (categoryId.HasValue) query = query.Where(t => t.CategoryId == categoryId);
        if (!string.IsNullOrWhiteSpace(search))
        {
            var term = search.Trim();
            query = query.Where(t => t.Title.Contains(term) || t.Description.Contains(term));
        }
        if (overdue == true)
            query = query.Where(t => (t.Status == TicketStatus.Open || t.Status == TicketStatus.InProgress) && t.DueAt < now);

        var total = await query.CountAsync();
        var rows = await query
            .OrderByDescending(t => t.CreatedAt)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .Include(t => t.Comments)
            .ToListAsync();

        return new PagedResult<TicketDto>(page, pageSize, total, rows.Select(t => ToDto(t, now)).ToList());
    }

    public async Task<TicketDto?> GetAsync(int id)
    {
        var t = await _db.Tickets.AsNoTracking()
            .Include(x => x.Category).Include(x => x.Comments)
            .FirstOrDefaultAsync(x => x.Id == id);
        return t == null ? null : ToDto(t, DateTime.UtcNow);
    }

    public async Task<TicketDto?> CreateAsync(CreateTicketRequest req)
    {
        if (!await _db.Categories.AnyAsync(c => c.Id == req.CategoryId)) return null;

        var now = DateTime.UtcNow;
        var ticket = new Ticket
        {
            Title = req.Title.Trim(),
            Description = req.Description.Trim(),
            RequesterEmail = req.RequesterEmail.Trim().ToLowerInvariant(),
            CategoryId = req.CategoryId,
            Priority = req.Priority,
            Status = TicketStatus.Open,
            CreatedAt = now,
            DueAt = now + TicketRules.SlaFor(req.Priority)
        };
        _db.Tickets.Add(ticket);
        await _db.SaveChangesAsync();
        return await GetAsync(ticket.Id);
    }

    public async Task<TicketDto?> UpdateAsync(int id, UpdateTicketRequest req)
    {
        var t = await _db.Tickets.FindAsync(id);
        if (t == null) return null;

        t.Title = req.Title.Trim();
        t.Description = req.Description.Trim();
        if (t.Priority != req.Priority)
        {
            t.Priority = req.Priority;
            // Recalculate the deadline from the creation time so edits cannot extend it by accident.
            t.DueAt = t.CreatedAt + TicketRules.SlaFor(req.Priority);
        }
        await _db.SaveChangesAsync();
        return await GetAsync(id);
    }

    // Returns (ticket, error). Error is null on success.
    public async Task<(TicketDto? Ticket, string? Error)> ChangeStatusAsync(int id, TicketStatus next)
    {
        var t = await _db.Tickets.FindAsync(id);
        if (t == null) return (null, "not_found");
        if (!TicketRules.CanMove(t.Status, next))
            return (null, $"A ticket cannot move from {t.Status} to {next}.");

        t.Status = next;
        t.ResolvedAt = next is TicketStatus.Resolved or TicketStatus.Closed
            ? t.ResolvedAt ?? DateTime.UtcNow
            : null;
        await _db.SaveChangesAsync();
        return (await GetAsync(id), null);
    }

    public async Task<CommentDto?> AddCommentAsync(int ticketId, AddCommentRequest req)
    {
        if (!await _db.Tickets.AnyAsync(t => t.Id == ticketId)) return null;
        var c = new Comment
        {
            TicketId = ticketId,
            Author = req.Author.Trim(),
            Text = req.Text.Trim(),
            CreatedAt = DateTime.UtcNow
        };
        _db.Comments.Add(c);
        await _db.SaveChangesAsync();
        return new CommentDto(c.Id, c.Author, c.Text, c.CreatedAt);
    }

    public async Task<bool> DeleteAsync(int id)
    {
        var t = await _db.Tickets.FindAsync(id);
        if (t == null) return false;
        _db.Tickets.Remove(t);
        await _db.SaveChangesAsync();
        return true;
    }

    public async Task<TicketStats> StatsAsync()
    {
        var now = DateTime.UtcNow;
        var all = await _db.Tickets.AsNoTracking().ToListAsync();

        var byStatus = Enum.GetValues<TicketStatus>()
            .ToDictionary(s => s.ToString(), s => all.Count(t => t.Status == s));
        var byPriority = Enum.GetValues<TicketPriority>()
            .ToDictionary(p => p.ToString(), p => all.Count(t => t.Priority == p));

        var done = all.Where(t => t.ResolvedAt.HasValue).ToList();
        double? avg = done.Count == 0
            ? null
            : Math.Round(done.Average(t => (t.ResolvedAt!.Value - t.CreatedAt).TotalHours), 1);

        return new TicketStats(all.Count, all.Count(t => TicketRules.IsOverdue(t, now)), byStatus, byPriority, avg);
    }

    private static TicketDto ToDto(Ticket t, DateTime now) => new(
        t.Id, t.Title, t.Description, t.RequesterEmail,
        t.Status.ToString(), t.Priority.ToString(), t.Category?.Name ?? string.Empty,
        t.CreatedAt, t.DueAt, t.ResolvedAt, TicketRules.IsOverdue(t, now),
        t.Comments.OrderBy(c => c.CreatedAt)
            .Select(c => new CommentDto(c.Id, c.Author, c.Text, c.CreatedAt)).ToList());
}
