using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Npgsql;
using Parcelly.Api.Data;

namespace Parcelly.IntegrationTests.Infrastructure;

/// <summary>
/// Starts the API in memory against a fresh, empty PostgreSQL database (migrations applied, no seed data).
/// One database per test class: use it with IClassFixture&lt;ParcellyApiFactory&gt;.
/// Server: PARCELLY_TEST_DB environment variable, or the docker compose database on localhost:5432.
/// </summary>
public class ParcellyApiFactory : WebApplicationFactory<Program>, IAsyncLifetime
{
    private static readonly string ServerConnection =
        Environment.GetEnvironmentVariable("PARCELLY_TEST_DB")
        ?? "Host=localhost;Port=5432;Username=parcelly;Password=parcelly";

    public string DatabaseName { get; } = "parcelly_test_" + Guid.NewGuid().ToString("N")[..12];

    public string ConnectionString => new NpgsqlConnectionStringBuilder(ServerConnection) { Database = DatabaseName }.ConnectionString;

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Testing");
        builder.UseSetting("ConnectionStrings:Parcelly", ConnectionString);
    }

    public async ValueTask InitializeAsync()
    {
        await using var db = CreateDbContext();
        await db.Database.MigrateAsync();
    }

    public ParcellyDbContext CreateDbContext() =>
        new(new DbContextOptionsBuilder<ParcellyDbContext>().UseNpgsql(ConnectionString).Options);

    public override async ValueTask DisposeAsync()
    {
        await base.DisposeAsync();
        await using var db = CreateDbContext();
        await db.Database.EnsureDeletedAsync();
        GC.SuppressFinalize(this);
    }
}
