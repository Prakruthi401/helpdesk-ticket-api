using HelpdeskApi.Data;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace HelpdeskApi.Controllers;

[ApiController]
[Route("api/categories")]
public class CategoriesController : ControllerBase
{
    private readonly HelpdeskContext _db;

    public CategoriesController(HelpdeskContext db) => _db = db;

    /// <summary>List ticket categories with how many tickets each has.</summary>
    [HttpGet]
    public async Task<IActionResult> List()
    {
        var items = await _db.Categories.AsNoTracking()
            .OrderBy(c => c.Name)
            .Select(c => new { c.Id, c.Name, TicketCount = c.Tickets.Count })
            .ToListAsync();
        return Ok(items);
    }
}
