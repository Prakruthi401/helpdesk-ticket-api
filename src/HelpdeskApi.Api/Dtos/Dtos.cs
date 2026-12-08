using System.ComponentModel.DataAnnotations;
using HelpdeskApi.Models;

namespace HelpdeskApi.Dtos;

public class CreateTicketRequest
{
    [Required, StringLength(120, MinimumLength = 5)]
    public string Title { get; set; } = string.Empty;

    [Required, StringLength(2000, MinimumLength = 10)]
    public string Description { get; set; } = string.Empty;

    [Required, EmailAddress]
    public string RequesterEmail { get; set; } = string.Empty;

    [Range(1, int.MaxValue)]
    public int CategoryId { get; set; }

    public TicketPriority Priority { get; set; } = TicketPriority.Medium;
}

public class UpdateTicketRequest
{
    [Required, StringLength(120, MinimumLength = 5)]
    public string Title { get; set; } = string.Empty;

    [Required, StringLength(2000, MinimumLength = 10)]
    public string Description { get; set; } = string.Empty;

    public TicketPriority Priority { get; set; }
}

public class ChangeStatusRequest
{
    public TicketStatus Status { get; set; }
}

public class AddCommentRequest
{
    [Required, StringLength(80, MinimumLength = 2)]
    public string Author { get; set; } = string.Empty;

    [Required, StringLength(1000, MinimumLength = 1)]
    public string Text { get; set; } = string.Empty;
}

public record CommentDto(int Id, string Author, string Text, DateTime CreatedAt);

public record TicketDto(
    int Id,
    string Title,
    string Description,
    string RequesterEmail,
    string Status,
    string Priority,
    string Category,
    DateTime CreatedAt,
    DateTime DueAt,
    DateTime? ResolvedAt,
    bool IsOverdue,
    List<CommentDto> Comments);

public record PagedResult<T>(int Page, int PageSize, int TotalCount, List<T> Items);

public record TicketStats(
    int Total,
    int Overdue,
    Dictionary<string, int> ByStatus,
    Dictionary<string, int> ByPriority,
    double? AverageResolutionHours);
