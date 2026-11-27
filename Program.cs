using Microsoft.EntityFrameworkCore;

var builder = WebApplication.CreateBuilder(args);
builder.Services.AddDbContext<AppDbContext>(options =>
    options.UseNpgsql(builder.Configuration.GetConnectionString("DefaultConnection")));

var app = builder.Build();

using (var scope = app.Services.CreateScope()) {
    var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
    db.Database.EnsureCreated();
}

app.MapGet("/health", () => Results.Ok(new { status = "OK" }));

app.MapGet("/health/db", async (AppDbContext db) => {
    var canConnect = await db.Database.CanConnectAsync();
    return canConnect ? Results.Ok(new { status = "DB_OK" }) : Results.StatusCode(503);
});

app.MapGet("/api/tickets", async (AppDbContext db) => await db.Tickets.ToListAsync());

app.MapGet("/api/tickets/{id}", async (int id, AppDbContext db) => {
    var ticket = await db.Tickets.FindAsync(id);
    return ticket is null ? Results.NotFound() : Results.Ok(ticket);
});

app.MapPost("/api/tickets", async (Ticket ticket, AppDbContext db) => {
    ticket.Status = "New";
    ticket.CreatedAt = DateTime.UtcNow;
    db.Tickets.Add(ticket);
    await db.SaveChangesAsync();
    return Results.Created($"/api/tickets/{ticket.Id}", ticket);
});

app.MapPatch("/api/tickets/{id}/status", async (int id, StatusUpdate update, AppDbContext db) => {
    var ticket = await db.Tickets.FindAsync(id);
    if (ticket is null) return Results.NotFound();
    ticket.Status = update.Status;
    await db.SaveChangesAsync();
    return Results.Ok(ticket);
});

app.Run();

public static class TicketStatuses
{
    public static bool IsValid(string? status)
    {
        return status == "New" || status == "InProgress" || status == "Closed";
    }
}

public class AppDbContext(DbContextOptions<AppDbContext> options) : DbContext(options) {
    public DbSet<Ticket> Tickets => Set<Ticket>();
}
public class Ticket {
    public int Id { get; set; }
    public string Title { get; set; } = "";
    public string Description { get; set; } = "";
    public string Status { get; set; } = "New";
    public DateTime CreatedAt { get; set; }
}
public class StatusUpdate { public string Status { get; set; } = ""; }