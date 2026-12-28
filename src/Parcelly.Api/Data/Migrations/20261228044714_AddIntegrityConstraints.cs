using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Parcelly.Api.Data.Migrations
{
    /// <inheritdoc />
    public partial class AddIntegrityConstraints : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("""
                                 CREATE TABLE integrity_review (
                                     rule text NOT NULL,
                                     record_id bigint NOT NULL,
                                     original_value text,
                                     replacement_value text,
                                     evidence_id bigint,
                                     needs_review boolean NOT NULL DEFAULT true,
                                     recorded_at timestamptz NOT NULL DEFAULT now(),
                                     PRIMARY KEY (rule, record_id)
                                 );
                                 """);
            migrationBuilder.Sql("""
                                 INSERT INTO integrity_review (rule, record_id, original_value)
                                 SELECT 'R1', p.id, p.courier_id::text
                                 FROM parcels p
                                 WHERE p.courier_id IS NOT NULL
                                   AND NOT EXISTS (
                                       SELECT 1 FROM couriers c WHERE c.id = p.courier_id
                                   );

                                 UPDATE parcels p
                                 SET courier_id = NULL
                                 FROM integrity_review r
                                 WHERE r.rule = 'R1'
                                   AND r.record_id = p.id
                                   AND p.courier_id::text = r.original_value;
                                 """);
            migrationBuilder.Sql("""
                                 INSERT INTO integrity_review (rule, record_id, original_value)
                                 SELECT 'R2', p.id, p.customer_id::text
                                 FROM parcels p
                                 WHERE NOT EXISTS (
                                     SELECT 1 FROM customers c WHERE c.id = p.customer_id
                                 );
                                 """);
            migrationBuilder.Sql("""
                                 -- Preserve shipment status and flag every possible owner.
                                 WITH duplicates AS (
                                     SELECT tracking_code FROM parcels
                                     GROUP BY tracking_code HAVING count(*) > 1
                                 )
                                 INSERT INTO integrity_review
                                     (rule, record_id, original_value, needs_review)
                                 SELECT 'R5', p.id, p.tracking_code, true
                                 FROM parcels p JOIN duplicates d USING (tracking_code);
                                 """);
            migrationBuilder.Sql("""
                                 UPDATE parcels
                                 SET status = lower(trim(status))
                                 WHERE status <> lower(trim(status))
                                   AND lower(trim(status)) IN (
                                       'created', 'assigned', 'out_for_delivery',
                                       'delivered', 'failed', 'returned'
                                   );

                                 WITH attempt_history AS (
                                     SELECT
                                         p.id AS parcel_id,
                                         COUNT(*) AS total_attempts,
                                         COUNT(*) FILTER (
                                             WHERE a.outcome = 'delivered'
                                         ) AS successful_attempts,
                                         COUNT(*) FILTER (
                                             WHERE a.outcome = 'failed'
                                         ) AS failed_attempts,
                                         MAX(a.attempted_at) FILTER (
                                             WHERE a.outcome = 'delivered'
                                         ) AS successful_delivered_at
                                     FROM parcels p
                                     JOIN delivery_attempts a
                                         ON a.parcel_id = p.id
                                     WHERE LOWER(TRIM(p.status)) IN ('lost?', 'lost')
                                     GROUP BY p.id
                                 )
                                 UPDATE parcels p
                                 SET
                                     status = CASE
                                         WHEN h.successful_attempts >= 1
                                             THEN 'delivered'
                                         ELSE 'out_for_delivery'
                                     END,
                                     delivered_at = CASE
                                         WHEN h.successful_attempts >= 1
                                             THEN COALESCE(p.delivered_at, h.successful_delivered_at)
                                         ELSE p.delivered_at
                                     END
                                 FROM attempt_history h
                                 WHERE p.id = h.parcel_id
                                   AND (
                                       (
                                           h.successful_attempts >= 1
                                           AND h.successful_delivered_at IS NOT NULL
                                       )
                                       OR
                                       (
                                           h.total_attempts = 2
                                           AND h.failed_attempts = 2
                                           AND p.delivered_at IS NULL
                                       )
                                   )
                                 RETURNING
                                     p.id,
                                     p.status,
                                     p.delivered_at;
                                 """);
            migrationBuilder.Sql("""
                                 INSERT INTO integrity_review
                                     (rule, record_id, original_value, replacement_value)
                                 SELECT 'R4', id, service_level, 'express'
                                 FROM parcels
                                 WHERE service_level = 'overnight';

                                 UPDATE parcels p
                                 SET service_level = r.replacement_value
                                 FROM integrity_review r
                                 WHERE r.rule = 'R4'
                                   AND r.record_id = p.id
                                   AND p.service_level = r.original_value;
                                 """);
            migrationBuilder.Sql("""
                                 INSERT INTO integrity_review
                                     (rule, record_id, original_value, replacement_value)
                                 SELECT 'R6', id, weight_grams::text, '0'
                                 FROM parcels WHERE weight_grams < 0;

                                 UPDATE parcels SET weight_grams = 0
                                 WHERE weight_grams < 0;

                                 INSERT INTO integrity_review
                                     (rule, record_id, replacement_value, evidence_id, needs_review)
                                 SELECT 'R7', p.id, a.attempted_at::text, a.id, false
                                 FROM parcels p
                                 JOIN LATERAL (
                                     SELECT id, attempted_at
                                     FROM delivery_attempts
                                     WHERE parcel_id = p.id AND outcome = 'delivered'
                                     ORDER BY attempted_at DESC, id DESC
                                     LIMIT 1
                                 ) a ON true
                                 WHERE p.status = 'delivered' AND p.delivered_at IS NULL;

                                 UPDATE parcels p
                                 SET delivered_at = a.attempted_at
                                 FROM integrity_review r
                                 JOIN delivery_attempts a ON a.id = r.evidence_id
                                 WHERE r.rule = 'R7' AND r.record_id = p.id
                                   AND a.parcel_id = p.id
                                   AND p.status = 'delivered'
                                   AND p.delivered_at IS NULL
                                 RETURNING
                                     p.id,
                                     p.status,
                                     p.delivered_at;
                                 """);
            migrationBuilder.AddColumn<string>(
                name: "status",
                table: "customers",
                type: "text",
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<string>(
                name: "status",
                table: "couriers",
                type: "text",
                nullable: false,
                defaultValue: "");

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

            migrationBuilder.AddCheckConstraint(
                name: "CK_Parcel_DeliveredAt",
                table: "parcels",
                sql: "status <> 'delivered'\nOR delivered_at IS NOT NULL");

            migrationBuilder.AddCheckConstraint(
                name: "CK_Parcel_ServiceLevel",
                table: "parcels",
                sql: "service_level IS NOT NULL AND service_level IN\n('standard', 'express', 'same_day')");

            migrationBuilder.AddCheckConstraint(
                name: "CK_Parcel_Status",
                table: "parcels",
                sql: "status IS NOT NULL AND status IN\n('created', 'assigned', 'out_for_delivery',\n 'delivered', 'failed', 'returned')");

            migrationBuilder.AddCheckConstraint(
                name: "CK_Parcel_Weight",
                table: "parcels",
                sql: "weight_grams IS NOT NULL AND weight_grams >= 0");

            migrationBuilder.CreateIndex(
                name: "IX_delivery_attempts_parcel_id",
                table: "delivery_attempts",
                column: "parcel_id");

            migrationBuilder.Sql("""
                -- Flag uppercase emails and every account sharing a case-insensitive address.
                UPDATE customers
                SET status = CASE
                    WHEN email IS NULL OR email <> email_lower THEN 'pending_verification'
                    WHEN email_lower IN (
                        SELECT email_lower FROM customers
                        GROUP BY email_lower HAVING count(*) > 1
                    ) THEN 'pending_verification'
                    ELSE 'active'
                END;

                INSERT INTO integrity_review (rule, record_id, original_value)
                SELECT 'R9', c.id, c.email
                FROM customers c
                WHERE c.status = 'pending_verification';
                """);

            migrationBuilder.CreateIndex(
                name: "IX_Customers_Email_Lower",
                table: "customers",
                column: "email_lower");

            migrationBuilder.Sql("""
                INSERT INTO integrity_review (rule, record_id, original_value)
                SELECT 'R8', a.id, a.parcel_id::text
                FROM delivery_attempts a
                WHERE NOT EXISTS (SELECT 1 FROM parcels p WHERE p.id = a.parcel_id);

                ALTER TABLE delivery_attempts
                ADD CONSTRAINT "FK_delivery_attempts_parcels_parcel_id"
                FOREIGN KEY (parcel_id) REFERENCES parcels(id)
                ON DELETE RESTRICT NOT VALID;
                """);

            migrationBuilder.AddForeignKey(
                name: "FK_parcels_couriers_courier_id",
                table: "parcels",
                column: "courier_id",
                principalTable: "couriers",
                principalColumn: "id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.Sql("""
                ALTER TABLE parcels
                ADD CONSTRAINT "FK_parcels_customers_customer_id"
                FOREIGN KEY (customer_id) REFERENCES customers(id)
                ON DELETE RESTRICT NOT VALID;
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

            migrationBuilder.DropColumn(
                name: "status",
                table: "customers");

            migrationBuilder.DropColumn(
                name: "status",
                table: "couriers");
        }
    }
}


