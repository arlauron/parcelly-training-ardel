using System.Net;
using System.Net.Http.Json;
using Parcelly.Api.Data.Entities;
using Parcelly.Api.Dtos;
using Parcelly.IntegrationTests.Infrastructure;

namespace Parcelly.IntegrationTests;

/// <summary>Example integration tests. Copy this pattern on Day 8.</summary>
public class HealthAndParcelTests(ParcellyApiFactory factory) : IClassFixture<ParcellyApiFactory>
{
    [Fact]
    public async Task Health_returns_ok()
    {
        var client = factory.CreateClient();
        var response = await client.GetAsync("/health", TestContext.Current.CancellationToken);
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }

    [Fact]
    public async Task Get_parcel_returns_the_stored_parcel()
    {
        await using (var db = factory.CreateDbContext())
        {
            db.Customers.Add(new Customer { Id = 1, Name = "Ana", Email = "ana@example.test", City = "Cebu City" });
            db.Parcels.Add(new Parcel { Id = 10, TrackingCode = "PCL-000010-1", CustomerId = 1, WeightGrams = 500, CreatedAt = DateTimeOffset.UtcNow });
            await db.SaveChangesAsync(TestContext.Current.CancellationToken);
        }

        var parcel = await factory.CreateClient().GetFromJsonAsync<ParcelDto>("/parcels/10", TestContext.Current.CancellationToken);

        Assert.NotNull(parcel);
        Assert.Equal("PCL-000010-1", parcel.TrackingCode);
    }
}
