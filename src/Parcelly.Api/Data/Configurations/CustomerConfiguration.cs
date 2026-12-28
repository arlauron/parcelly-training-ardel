using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Parcelly.Api.Data.Entities;

namespace Parcelly.Api.Data.Configurations;

public class CustomerConfiguration : IEntityTypeConfiguration<Customer>
{
    public void Configure(EntityTypeBuilder<Customer> builder)
    {
        builder.ToTable("customers");

        builder.Property(c => c.Email)
            .IsRequired();

        builder.Property<string>("EmailLower")
            .HasColumnName("email_lower")
            .HasComputedColumnSql("lower(email)", stored: true);

        builder.HasIndex("EmailLower")
            .HasDatabaseName("IX_Customers_Email_Lower");
    }
}
