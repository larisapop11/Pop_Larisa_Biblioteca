using Microsoft.EntityFrameworkCore;
using Biblioteca.Data;
using Biblioteca.Api;
using Scalar.AspNetCore;
using Microsoft.Extensions.AI;
using OllamaSharp;

var builder = WebApplication.CreateBuilder(args);
var connectionString = builder.Configuration.GetConnectionString("BibliotecaContext") ?? throw new InvalidOperationException("Connection string 'BibliotecaContext' not found.");

builder.Services.AddDbContext<BibliotecaContext>(options => options.UseSqlServer(connectionString));

// Add services to the container.
builder.Services.AddControllersWithViews();
builder.Services.AddValidation();

builder.Services.AddOpenApi();
IChatClient chat = new OllamaApiClient(
    new Uri("http://localhost:11434"), "llama3.2");

builder.Services.AddChatClient(chat);
var app = builder.Build();
if (app.Environment.IsDevelopment())

{

    app.MapOpenApi();               // /openapi/v1.json  
    app.MapPost("/api/v2/books/{id:int}/pitch",
    async (int id, BibliotecaContext db, IChatClient ai) =>
    {
        var b = await db.Book
            .Include(x => x.Author)
            .Include(x => x.Genre)
            .FirstOrDefaultAsync(x => x.ID == id);

        if (b is null) return Results.NotFound();

        List<ChatMessage> messages =
        [
            new(ChatRole.System, "Ești bibliotecar. Răspunde în română, în cel mult 2 propoziții."),
        new(ChatRole.User, $"Recomandă „{b.Title}” de {b.Author?.FullName} " +
         $"({b.Genre?.Name}). Descriere: {b.Description}")
        ];

        ChatResponse r = await ai.GetResponseAsync(messages);

        return Results.Ok(new { b.Title, Pitch = r.Text });
    });

    app.MapGet("/api/v2/ask", async (string q, IChatClient ai) =>
        (await ai.GetResponseAsync(q)).Text);

    app.MapScalarApiReference();    // /scalar 

}


app.MapLibraryApi();

using (var scope = app.Services.CreateScope())
{
    var db = scope.ServiceProvider
        .GetRequiredService<BibliotecaContext>();

    db.Database.Migrate();
    LibrarySeed.Seed(db);
}

// Configure the HTTP request pipeline.
if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Home/Error");
    // The default HSTS value is 30 days. You may want to change this for production scenarios, see https://aka.ms/aspnetcore-hsts.
    app.UseHsts();
}

app.UseHttpsRedirection();
app.UseRouting();

app.UseAuthorization();

app.MapStaticAssets();

app.MapControllerRoute(
    name: "start",
    pattern: "start",
    defaults: new { controller = "Home", action = "Index" });

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}")
    .WithStaticAssets();


app.Run();