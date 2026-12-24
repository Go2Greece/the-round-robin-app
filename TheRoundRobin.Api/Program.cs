using TheRoundRobin.Api;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddSingleton<IContentStore, MongoContentStore>();

// Keep property names exactly as they are stored in the database.
builder.Services.AddControllers().AddJsonOptions(o => o.JsonSerializerOptions.PropertyNamingPolicy = null);

// The phone app is a bundled page with no web origin of its own, so the API accepts reads from anywhere.
// Everything here is read-only public content; nothing personal is served until sign-in exists.
builder.Services.AddCors(o => o.AddDefaultPolicy(p => p.AllowAnyOrigin().WithMethods("GET").AllowAnyHeader()));

var app = builder.Build();
app.UseCors();
app.MapControllers();
app.MapGet("/", () => Results.Redirect("/api/health"));
app.Run();

public partial class Program { }
