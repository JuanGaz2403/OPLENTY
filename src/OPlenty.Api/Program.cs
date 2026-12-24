using System.Text.Json.Serialization;
using Microsoft.EntityFrameworkCore;
using OPlenty.Api.Data;
using OPlenty.Api.Services;
using Scalar.AspNetCore;

var builder = WebApplication.CreateBuilder(args);

var dbProvider = builder.Configuration["Database:Provider"] ?? "SqlServer";
var useSqlite = dbProvider.Equals("Sqlite", StringComparison.OrdinalIgnoreCase);

builder.Services.AddDbContext<OPlentyDbContext>(options =>
{
    if (useSqlite)
    {
        var sqliteConn = builder.Configuration.GetConnectionString("Sqlite") ?? "Data Source=oplenty.db";
        options.UseSqlite(sqliteConn);
    }
    else
    {
        var sqlConn = builder.Configuration.GetConnectionString("DefaultConnection")
                      ?? builder.Configuration.GetConnectionString("LocalDb")
                      ?? throw new InvalidOperationException("No se encontró la cadena de conexión para SQL Server.");
        options.UseSqlServer(sqlConn);
    }
});

builder.Services.AddMemoryCache();
builder.Services.AddScoped<IFieldInsightsService, FieldInsightsService>();
builder.Services.AddScoped<ITelemetryService, TelemetryService>();

builder.Services.AddHttpClient<IGroqAiService, GroqAiService>(c =>
{
    c.Timeout = TimeSpan.FromSeconds(25);
});
builder.Services.AddHttpClient<IWeatherService, WeatherService>(c =>
{
    c.Timeout = TimeSpan.FromSeconds(10);
});

builder.Services.AddControllers()
    .AddJsonOptions(o => o.JsonSerializerOptions.Converters.Add(new JsonStringEnumConverter()));

builder.Services.AddProblemDetails();
builder.Services.AddOpenApi();

builder.Services.AddCors(o => o.AddPolicy("DevCors", p =>
    p.AllowAnyOrigin()
     .AllowAnyMethod()
     .AllowAnyHeader()));

var app = builder.Build();

app.UseExceptionHandler();
app.UseCors("DevCors");

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
    app.UseSwaggerUI(o =>
    {
        o.SwaggerEndpoint("/openapi/v1.json", "O'Plenty API v1");
        o.RoutePrefix = "swagger";
    });
    app.MapScalarApiReference(o =>
    {
        o.WithTitle("O'Plenty API — Smart Crop & Field Intelligence");
    });
}
else
{
    app.UseHttpsRedirection();
}

app.UseAuthorization();
app.MapControllers();

app.MapGet("/health", (IConfiguration cfg) => Results.Ok(new
{
    status = "ok",
    provider = cfg["Database:Provider"] ?? "SqlServer",
    timestampUtc = DateTime.UtcNow
}));

await using (var scope = app.Services.CreateAsyncScope())
{
    var db = scope.ServiceProvider.GetRequiredService<OPlentyDbContext>();
    var logger = scope.ServiceProvider.GetRequiredService<ILogger<Program>>();

    if (useSqlite)
    {
        await db.Database.EnsureCreatedAsync();
    }
    else
    {
        await db.Database.MigrateAsync();
    }

    await SeedData.InitializeAsync(db, logger);
}

app.Run();
