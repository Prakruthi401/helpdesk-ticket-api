# Helpdesk Ticket API

A REST API for an IT helpdesk, built with C#, ASP.NET Core 8 and SQL Server (Entity Framework Core). People raise support tickets, support staff move them through a workflow and comment on them, and a stats endpoint shows how the queue is doing.

![Demo](docs/demo.svg)

I built it to practise the pieces a normal business API needs: clean REST endpoints, validation, a real relational schema, business rules, and tests.

## What it does

- Create, read, update and delete tickets, with comments and categories
- Filter tickets by status, priority, category, free text or overdue, with paging
- Due date is set from priority (Critical 4h, High 24h, Medium 72h, Low 120h)
- Status follows a workflow: Open, InProgress, Resolved, Closed. Invalid jumps return 409
- Stats endpoint: counts by status and priority, overdue tickets, average resolution time
- Input validation with proper 400, 404 and 409 responses
- Swagger UI for trying every endpoint

## Endpoints

| Method | Route | Purpose |
| --- | --- | --- |
| GET | /api/tickets | List with filters and paging |
| GET | /api/tickets/{id} | One ticket with comments |
| POST | /api/tickets | Create a ticket |
| PUT | /api/tickets/{id} | Edit title, description, priority |
| PATCH | /api/tickets/{id}/status | Change status |
| POST | /api/tickets/{id}/comments | Add a comment |
| DELETE | /api/tickets/{id} | Delete a ticket |
| GET | /api/tickets/stats | Queue statistics |
| GET | /api/categories | Categories with ticket counts |

Query options for the list: `status`, `priority`, `categoryId`, `search`, `overdue`, `page`, `pageSize`.

## Tech

- C#, .NET 8, ASP.NET Core Web API (controllers)
- SQL Server with Entity Framework Core 8 (code first, indexes, foreign keys, seeded categories)
- Service layer for the business rules, DTOs for requests and responses
- xUnit for unit tests and API tests
- Swagger (Swashbuckle) for API docs

## Run it

You need the .NET 8 SDK and SQL Server (LocalDB or any instance).

```
git clone <this repo>
cd HelpdeskApi
dotnet run --project src/HelpdeskApi.Api
```

Then open the Swagger page at the address printed in the console, for example http://localhost:5133/swagger.

The connection string is in `src/HelpdeskApi.Api/appsettings.json`. The database and some sample tickets are created on first run. `database/schema.sql` has the same schema as a plain SQL script if you prefer to create it by hand.

No SQL Server available? Run with SQLite instead:

```
Database__Provider=Sqlite ConnectionStrings__Default="Data Source=helpdesk.db" dotnet run --project src/HelpdeskApi.Api
```

## Tests

```
dotnet test
```

The tests cover the workflow and deadline rules and the main API behaviour (create, validation, unknown category, invalid status change, missing ticket). They use SQLite so they run without SQL Server.

## Project layout

```
src/HelpdeskApi.Api
  Controllers/   HTTP endpoints
  Services/      business rules and queries
  Models/        entities
  Dtos/          request and response shapes
  Data/          DbContext and seed data
tests/HelpdeskApi.Tests
database/schema.sql
```

## Things I would add next

- Authentication with roles (requester, agent, admin)
- Assigning tickets to agents
- Email notification when a ticket is resolved
- EF Core migrations instead of creating the database on startup
