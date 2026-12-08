using System.Text.Json.Serialization;
using HelpdeskApi.Data;
using HelpdeskApi.Services;
using Microsoft.EntityFrameworkCore;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddControllers()
    .AddJsonOptions(o => o.JsonSerializerOptions.Converters.Add(new JsonStringEnumConverter()));
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(o =>
{
    o.SwaggerDoc("v1", new() { Title = "Helpdesk Ticket API", Version = "v1" });
    var xml = Path.Combine(AppContext.BaseDirectory, "HelpdeskApi.Api.xml");
    if (File.Exists(xml)) o.IncludeXmlComments(xml);
});

// SQL Server is the default. "Sqlite" is only a convenience for running without a SQL Server instance.
var provider = builder.Configuration["Database:Provider"] ?? "SqlServer";
var connection = builder.Configuration.GetConnectionString("Default")
    ?? throw new InvalidOperationException("Connection string 'Default' is missing.");

builder.Services.AddDbContext<HelpdeskContext>(o =>
{
    if (provider.Equals("Sqlite", StringComparison.OrdinalIgnoreCase)) o.UseSqlite(connection);
    else o.UseSqlServer(connection);
});
builder.Services.AddScoped<TicketService>();

var app = builder.Build();

using (var scope = app.Services.CreateScope())
{
    var db = scope.ServiceProvider.GetRequiredService<HelpdeskContext>();
    db.Database.EnsureCreated();
    SeedData.Load(db);
}

app.UseSwagger();
app.UseSwaggerUI();
app.MapGet("/", () => Results.Redirect("/swagger"));
app.MapControllers();
app.Run();

public partial class Program { }
