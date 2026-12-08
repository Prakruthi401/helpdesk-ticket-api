using HelpdeskApi.Dtos;
using HelpdeskApi.Models;
using HelpdeskApi.Services;
using Microsoft.AspNetCore.Mvc;

namespace HelpdeskApi.Controllers;

[ApiController]
[Route("api/tickets")]
[Produces("application/json")]
public class TicketsController : ControllerBase
{
    private readonly TicketService _service;

    public TicketsController(TicketService service) => _service = service;

    /// <summary>List tickets with optional filters and paging.</summary>
    [HttpGet]
    public async Task<ActionResult<PagedResult<TicketDto>>> List(
        [FromQuery] TicketStatus? status,
        [FromQuery] TicketPriority? priority,
        [FromQuery] int? categoryId,
        [FromQuery] string? search,
        [FromQuery] bool? overdue,
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 10)
        => Ok(await _service.SearchAsync(status, priority, categoryId, search, overdue, page, pageSize));

    /// <summary>Get one ticket with its comments.</summary>
    [HttpGet("{id:int}")]
    public async Task<ActionResult<TicketDto>> Get(int id)
    {
        var t = await _service.GetAsync(id);
        return t == null ? NotFound() : Ok(t);
    }

    /// <summary>Create a ticket. The due date is set from the priority.</summary>
    [HttpPost]
    public async Task<ActionResult<TicketDto>> Create(CreateTicketRequest req)
    {
        var t = await _service.CreateAsync(req);
        if (t == null)
            return Problem(statusCode: 400, title: "Unknown category", detail: $"Category {req.CategoryId} does not exist.");
        return CreatedAtAction(nameof(Get), new { id = t.Id }, t);
    }

    /// <summary>Edit title, description or priority.</summary>
    [HttpPut("{id:int}")]
    public async Task<ActionResult<TicketDto>> Update(int id, UpdateTicketRequest req)
    {
        var t = await _service.UpdateAsync(id, req);
        return t == null ? NotFound() : Ok(t);
    }

    /// <summary>Move a ticket to a new status. Invalid moves return 409.</summary>
    [HttpPatch("{id:int}/status")]
    public async Task<ActionResult<TicketDto>> ChangeStatus(int id, ChangeStatusRequest req)
    {
        var (ticket, error) = await _service.ChangeStatusAsync(id, req.Status);
        if (error == "not_found") return NotFound();
        if (error != null) return Problem(statusCode: 409, title: "Invalid status change", detail: error);
        return Ok(ticket);
    }

    /// <summary>Add a comment to a ticket.</summary>
    [HttpPost("{id:int}/comments")]
    public async Task<ActionResult<CommentDto>> AddComment(int id, AddCommentRequest req)
    {
        var c = await _service.AddCommentAsync(id, req);
        return c == null ? NotFound() : Created($"/api/tickets/{id}", c);
    }

    /// <summary>Delete a ticket and its comments.</summary>
    [HttpDelete("{id:int}")]
    public async Task<IActionResult> Delete(int id)
        => await _service.DeleteAsync(id) ? NoContent() : NotFound();

    /// <summary>Counts by status and priority, overdue count, average resolution time.</summary>
    [HttpGet("stats")]
    public async Task<ActionResult<TicketStats>> Stats() => Ok(await _service.StatsAsync());
}
