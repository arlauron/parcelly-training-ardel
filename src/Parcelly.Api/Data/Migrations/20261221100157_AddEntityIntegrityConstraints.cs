using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Parcelly.Api.Data.Migrations
{
    /// <inheritdoc />
    public partial class AddEntityIntegrityConstraints : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            // R3: Normalize only recognized statuses
            migrationBuilder.Sql("""
                                 UPDATE parcels
                                 SET status = LOWER(TRIM(status))
                                 WHERE LOWER(TRIM(status)) IN (
                                     'created',
                                     'assigned',
                                     'out_for_delivery',
                                     'delivered',
                                     'failed',
                                     'returned'
                                 )
                                 AND status IS DISTINCT FROM LOWER(TRIM(status));
                                 """);
            
            migrationBuilder.Sql("""
                                 UPDATE parcels
                                 SET weight_grams = 1
                                 WHERE weight_grams IS NULL
                                    OR weight_grams <= 0;
                                 """);
            
            migrationBuilder.AddColumn<string>(
                name: "email_lower",
                table: "customers",
                type: "text",
                nullable: true,
                computedColumnSql: "lower(email)",
                stored: true);

            migrationBuilder.CreateIndex(
                name: "IX_parcels_courier_id",
                table: "parcels",
                column: "courier_id");

            migrationBuilder.CreateIndex(
                name: "IX_parcels_customer_id",
                table: "parcels",
                column: "customer_id");

            migrationBuilder.CreateIndex(
                name: "IX_parcels_tracking_code",
                table: "parcels",
                column: "tracking_code");
            

            migrationBuilder.Sql("""
                                 -- R1: Courier must exist if assigned
                                 ALTER TABLE parcels
                                 ADD CONSTRAINT "FK_parcels_couriers_courier_id"
                                 FOREIGN KEY (courier_id)
                                 REFERENCES couriers(id)
                                 ON DELETE RESTRICT
                                 NOT VALID;

                                 -- R2: Customer must exist
                                 ALTER TABLE parcels
                                 ADD CONSTRAINT "FK_parcels_customers_customer_id"
                                 FOREIGN KEY (customer_id)
                                 REFERENCES customers(id)
                                 ON DELETE RESTRICT
                                 NOT VALID;

                                 -- R3: Status must be one of the six approved values
                                 ALTER TABLE parcels
                                 ADD CONSTRAINT "CK_Parcel_Status"
                                 CHECK (
                                     status IS NOT NULL
                                     AND status IN (
                                         'created',
                                         'assigned',
                                         'out_for_delivery',
                                         'delivered',
                                         'failed',
                                         'returned'
                                     )
                                 )
                                 NOT VALID;

                                 -- R4: Service level must be approved
                                 ALTER TABLE parcels
                                 ADD CONSTRAINT "CK_Parcel_ServiceLevel"
                                 CHECK (
                                     service_level IS NOT NULL
                                     AND service_level IN (
                                         'standard',
                                         'express',
                                         'same_day'
                                     )
                                 )
                                 NOT VALID;

                                 -- R7: Delivered parcels must have a timestamp
                                 ALTER TABLE parcels
                                 ADD CONSTRAINT "CK_Parcel_DeliveredAt"
                                 CHECK (
                                     status <> 'delivered'
                                     OR delivered_at IS NOT NULL
                                 )
                                 NOT VALID;
                                 """);

            migrationBuilder.AddCheckConstraint(
                name: "CK_Parcel_Weight",
                table: "parcels",
                sql: "weight_grams IS NOT NULL AND weight_grams > 0");

            migrationBuilder.CreateIndex(
                name: "IX_delivery_attempts_parcel_id",
                table: "delivery_attempts",
                column: "parcel_id");

            migrationBuilder.CreateIndex(
                name: "IX_Customers_Email_Lower",
                table: "customers",
                column: "email_lower");

            // R8: Preserve legacy delivery history until the missing parcel references are resolved.
            migrationBuilder.Sql("""
                                 ALTER TABLE delivery_attempts
                                 ADD CONSTRAINT "FK_delivery_attempts_parcels_parcel_id"
                                 FOREIGN KEY (parcel_id)
                                 REFERENCES parcels(id)
                                 ON DELETE RESTRICT
                                 NOT VALID;
                                 """);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_delivery_attempts_parcels_parcel_id",
                table: "delivery_attempts");

            migrationBuilder.DropForeignKey(
                name: "FK_parcels_couriers_courier_id",
                table: "parcels");

            migrationBuilder.DropForeignKey(
                name: "FK_parcels_customers_customer_id",
                table: "parcels");

            migrationBuilder.DropIndex(
                name: "IX_parcels_courier_id",
                table: "parcels");

            migrationBuilder.DropIndex(
                name: "IX_parcels_customer_id",
                table: "parcels");

            migrationBuilder.DropIndex(
                name: "IX_parcels_tracking_code",
                table: "parcels");

            migrationBuilder.DropCheckConstraint(
                name: "CK_Parcel_DeliveredAt",
                table: "parcels");

            migrationBuilder.DropCheckConstraint(
                name: "CK_Parcel_ServiceLevel",
                table: "parcels");

            migrationBuilder.DropCheckConstraint(
                name: "CK_Parcel_Status",
                table: "parcels");

            migrationBuilder.DropCheckConstraint(
                name: "CK_Parcel_Weight",
                table: "parcels");

            migrationBuilder.DropIndex(
                name: "IX_delivery_attempts_parcel_id",
                table: "delivery_attempts");

            migrationBuilder.DropIndex(
                name: "IX_Customers_Email_Lower",
                table: "customers");

            migrationBuilder.DropColumn(
                name: "email_lower",
                table: "customers");
        }
    }
}
