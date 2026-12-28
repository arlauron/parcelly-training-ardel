using System.Text.RegularExpressions;
using Microsoft.EntityFrameworkCore;
using Parcelly.Api.Data.Entities;
using Parcelly.Api.Data.Configurations;

namespace Parcelly.Api.Data;

public class ParcellyDbContext(DbContextOptions<ParcellyDbContext> options) : DbContext(options)
{
    public DbSet<Hub> Hubs => Set<Hub>();
    public DbSet<Courier> Couriers => Set<Courier>();
    public DbSet<Customer> Customers => Set<Customer>();
    public DbSet<Parcel> Parcels => Set<Parcel>();
    public DbSet<DeliveryAttempt> DeliveryAttempts => Set<DeliveryAttempt>();

    protected override void OnModelCreating(ModelBuilder b)
    {
        b.Entity<Hub>().ToTable("hubs");
        b.Entity<Courier>().ToTable("couriers");
        // b.Entity<Customer>().ToTable("customers");
        // b.Entity<Parcel>().ToTable("parcels");
        // b.Entity<DeliveryAttempt>().ToTable("delivery_attempts");
        b.ApplyConfiguration(new CustomerConfiguration());
        b.ApplyConfiguration(new ParcelConfiguration());
        b.ApplyConfiguration(new DeliveryAttemptConfiguration());

        // Column names in snake_case (TrackingCode -> tracking_code).
        foreach (var entity in b.Model.GetEntityTypes())
            foreach (var property in entity.GetProperties())
                property.SetColumnName(ToSnakeCase(property.Name));
    }

    private static string ToSnakeCase(string name) =>
        Regex.Replace(name, "(?<=[a-z0-9])([A-Z])", "_$1").ToLowerInvariant();
}
