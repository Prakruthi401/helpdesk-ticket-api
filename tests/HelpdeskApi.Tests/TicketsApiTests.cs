using System.Net;
using System.Net.Http.Json;
using HelpdeskApi.Dtos;
using Microsoft.AspNetCore.Mvc.Testing;
using Xunit;

namespace HelpdeskApi.Tests;

public class TicketsApiTests : IClassFixture<WebApplicationFactory<Program>>
{
    private readonly HttpClient _client;

    public TicketsApiTests(WebApplicationFactory<Program> factory)
    {
        // Tests run against an in-memory SQLite database so no SQL Server is needed.
        Environment.SetEnvironmentVariable("Database__Provider", "Sqlite");
        Environment.SetEnvironmentVariable("ConnectionStrings__Default", "Data Source=helpdesk-tests.db");
        _client = factory.CreateClient();
    }

    private static CreateTicketRequest NewTicket(int categoryId = 1) => new()
    {
        Title = "Monitor flickers",
        Description = "The external monitor flickers when the laptop is on battery.",
        RequesterEmail = "test.user@example.com",
        CategoryId = categoryId
    };

    [Fact]
    public async Task Create_then_get_returns_the_ticket()
    {
        var created = await _client.PostAsJsonAsync("/api/tickets", NewTicket());
        Assert.Equal(HttpStatusCode.Created, created.StatusCode);

        var body = await created.Content.ReadFromJsonAsync<TicketDto>();
        var fetched = await _client.GetAsync($"/api/tickets/{body!.Id}");
        Assert.Equal(HttpStatusCode.OK, fetched.StatusCode);
    }

    [Fact]
    public async Task Invalid_body_returns_400()
    {
        var bad = NewTicket();
        bad.Title = "x";
        var res = await _client.PostAsJsonAsync("/api/tickets", bad);
        Assert.Equal(HttpStatusCode.BadRequest, res.StatusCode);
    }

    [Fact]
    public async Task Unknown_category_returns_400()
    {
        var res = await _client.PostAsJsonAsync("/api/tickets", NewTicket(categoryId: 999));
        Assert.Equal(HttpStatusCode.BadRequest, res.StatusCode);
    }

    [Fact]
    public async Task Skipping_a_status_returns_409()
    {
        var created = await (await _client.PostAsJsonAsync("/api/tickets", NewTicket()))
            .Content.ReadFromJsonAsync<TicketDto>();
        var res = await _client.PatchAsJsonAsync($"/api/tickets/{created!.Id}/status", new { status = "Resolved" });
        Assert.Equal(HttpStatusCode.Conflict, res.StatusCode);
    }

    [Fact]
    public async Task Missing_ticket_returns_404()
    {
        var res = await _client.GetAsync("/api/tickets/987654");
        Assert.Equal(HttpStatusCode.NotFound, res.StatusCode);
    }
}
