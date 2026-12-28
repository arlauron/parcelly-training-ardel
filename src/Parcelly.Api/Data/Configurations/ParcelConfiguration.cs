
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Parcelly.Api.Data.Entities;

namespace Parcelly.Api.Data.Configurations;

public class ParcelConfiguration : IEntityTypeConfiguration<Parcel>
{
    public void Configure(EntityTypeBuilder<Parcel> builder)
    {
        builder.ToTable("parcels");

        // R1: Required courier, including the placeholder for unresolved assignments
        builder.HasOne<Courier>()
            .WithMany()
            .HasForeignKey(p => p.CourierId)
            .IsRequired()
            .OnDelete(DeleteBehavior.Restrict);

        // R2: Customer must exist
        builder.HasOne<Customer>()
            .WithMany()
            .HasForeignKey(p => p.CustomerId)
            .IsRequired()
            .OnDelete(DeleteBehavior.Restrict);

        // R5: Non-unique index until duplicates are resolved
        builder.HasIndex(p => p.TrackingCode)
            .HasDatabaseName("IX_parcels_tracking_code");

        builder.ToTable(t =>
        {
            // R3: Valid statuses
            t.HasCheckConstraint(
                "CK_Parcel_Status",
                """
                status IS NOT NULL AND status IN
                ('created', 'assigned', 'out_for_delivery',
                 'delivered', 'failed', 'returned')
                """
            );

            // R4: Valid service levels
            t.HasCheckConstraint(
                "CK_Parcel_ServiceLevel",
                """
                service_level IS NOT NULL AND service_level IN
                ('standard', 'express', 'same_day')
                """
            );

            // R6: Positive weight
            t.HasCheckConstraint(
                "CK_Parcel_Weight",
                "weight_grams IS NOT NULL AND weight_grams >= 0"
            );

            // R7: Delivered parcels require a timestamp
            t.HasCheckConstraint(
                "CK_Parcel_DeliveredAt",
                """
                status <> 'delivered'
                OR delivered_at IS NOT NULL
                """
            );
        });
    }
}
