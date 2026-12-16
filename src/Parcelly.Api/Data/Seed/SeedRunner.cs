using Microsoft.EntityFrameworkCore;
using Npgsql;

namespace Parcelly.Api.Data.Seed;

/// <summary>
/// dotnet run --project src/Parcelly.Api -- seed          applies migrations, loads data if the database is empty
/// dotnet run --project src/Parcelly.Api -- seed --reset  drops the database first (use this to start over)
/// </summary>
public static class SeedRunner
{
    public static async Task<int> RunAsync(IServiceProvider services, bool reset)
    {
        using var scope = services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<ParcellyDbContext>();
        if (reset)
        {
            Console.WriteLine("Dropping database...");
            await db.Database.EnsureDeletedAsync();
        }

        Console.WriteLine("Applying migrations...");
        await db.Database.MigrateAsync();

        if (await db.Parcels.AnyAsync())
        {
            Console.WriteLine("Data already present. Use 'seed --reset' to start over.");
            return 0;
        }

        var sql = await File.ReadAllTextAsync(Path.Combine(AppContext.BaseDirectory, "Data", "Seed", "seed.sql"));
        Console.WriteLine("Loading seed data (about a minute)...");
        var conn = (NpgsqlConnection)db.Database.GetDbConnection();
        await conn.OpenAsync();
        await using (var cmd = new NpgsqlCommand(sql, conn) { CommandTimeout = 600 })
            await cmd.ExecuteNonQueryAsync();

        Console.WriteLine($"Done: {await db.Parcels.CountAsync()} parcels, {await db.Customers.CountAsync()} customers, {await db.Couriers.CountAsync()} couriers.");
        return 0;
    }
}
