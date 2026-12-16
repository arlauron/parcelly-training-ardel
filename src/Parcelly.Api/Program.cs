using Microsoft.EntityFrameworkCore;
using Parcelly.Api.Data;
using Parcelly.Api.Data.Seed;
using Parcelly.Api.Infrastructure;
using Parcelly.Api.Repositories;
using Parcelly.Api.Services;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddDbContext<ParcellyDbContext>(options =>
{
    options.UseNpgsql(builder.Configuration.GetConnectionString("Parcelly"));
    if (builder.Environment.IsDevelopment())
        options.AddInterceptors(new QueryCountingInterceptor());
});

builder.Services.AddScoped<IParcelRepository, ParcelRepository>();
builder.Services.AddScoped<IParcelService, ParcelService>();
builder.Services.AddControllers();

var app = builder.Build();

if (args.Contains("seed"))
    return await SeedRunner.RunAsync(app.Services, reset: args.Contains("--reset"));

if (app.Environment.IsDevelopment())
    app.UseQueryCountHeaders();

app.MapGet("/health", () => Results.Ok(new { status = "ok" }));
app.MapControllers();

app.Run();
return 0;

public partial class Program;
