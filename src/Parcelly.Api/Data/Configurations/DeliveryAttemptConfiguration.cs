using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Parcelly.Api.Data.Entities;
namespace Parcelly.Api.Data.Configurations;

public class DeliveryAttemptConfiguration : IEntityTypeConfiguration<DeliveryAttempt>
{
    public void Configure(EntityTypeBuilder<DeliveryAttempt> builder)
    {
        builder.ToTable("delivery_attempts");

        builder.HasOne<Parcel>()
            .WithMany()
            .HasForeignKey(p => p.ParcelId)
            .IsRequired()
            .OnDelete(DeleteBehavior.Restrict);
    }
}