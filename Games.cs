#:sdk Microsoft.NET.Sdk.Web
#:package Microsoft.EntityFrameworkCore.Sqlite@*
#:property PublishAot=false

using Microsoft.EntityFrameworkCore;

var builder = WebApplication.CreateBuilder(args);
builder.Services.AddDbContext<GamesDb>(opt =>
    opt.UseSqlite("Data Source=games.db"));

var app = builder.Build();

using (var scope = app.Services.CreateScope())
    scope.ServiceProvider
    .GetRequiredService<GamesDb>()
    .Database.EnsureCreated();

app.MapGet("/games", async (GamesDb db) =>
    await db.Games.ToListAsync());

app.MapGet("/games/{id}", async (Guid id, GamesDb db) =>
    await db.Games.FindAsync(id) is Game game
        ? Results.Ok(game)
        : Results.NotFound());

app.MapPost("/games", async (Game game, GamesDb db) =>
{
    if(string.IsNullOrWhiteSpace(game.Title))
        return Results.BadRequest("Title is Required");
    
    if (await db.Games
        .AnyAsync(g => g.Title == game.Title))
        return Results.Conflict();
    
    db.Games.Add(game);
    await db.SaveChangesAsync();
    return Results.Created($"/games/{game.Id}", game);
});

app.MapDelete("/games/{id}", async (Guid id, GamesDb db) =>
{
    if (await db.Games.FindAsync(id) is not Game game)
        return Results.NotFound();

    db.Games.Remove(game);
    await db.SaveChangesAsync();
    return Results.NoContent();
});

app.Run();
sealed class Game
{
    public Guid Id { get; set; } = Guid.CreateVersion7();
    public required string Title { get; set; }
    public string? Notes { get; set; }
    public DateTime AddedAt { get; set; } = DateTime.UtcNow;
}

class GamesDb(DbContextOptions<GamesDb> options) : DbContext(options)
{
    public DbSet<Game> Games => Set<Game>();
}
