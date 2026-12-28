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
            migrationBuilder.AddColumn<bool>(
                name: "is_placeholder",
                table: "customers",
                type: "boolean",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<string>(
                name: "status",
                table: "customers",
                type: "text",
                nullable: false,
                defaultValue: "active");

            migrationBuilder.AddColumn<bool>(
                name: "is_placeholder",
                table: "couriers",
                type: "boolean",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<string>(
                name: "status",
                table: "couriers",
                type: "text",
                nullable: false,
                defaultValue: "pending_verification");

            migrationBuilder.AddColumn<string>(
                name: "email_lower",
                table: "customers",
                type: "text",
                nullable: true,
                computedColumnSql: "lower(email)",
                stored: true);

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
                -- Capture missing references before creating the two placeholder accounts.
                INSERT INTO integrity_review (rule, record_id, original_value)
                SELECT 'R1', p.id, p.courier_id::text FROM parcels p
                WHERE NOT EXISTS (SELECT 1 FROM couriers c WHERE c.id = p.courier_id);

                INSERT INTO integrity_review (rule, record_id, original_value)
                SELECT 'R2', p.id, p.customer_id::text FROM parcels p
                WHERE NOT EXISTS (SELECT 1 FROM customers c WHERE c.id = p.customer_id);

                -- Allocate IDs below the existing range, leaving the identity sequences for real accounts.
                INSERT INTO couriers (id, hub_id, name, max_active_parcels, is_active, status, is_placeholder)
                SELECT least(0, min(id)) - 1, 0, 'Unknown courier', 0, false, 'pending_verification', true
                FROM couriers;

                INSERT INTO customers (id, name, email, city, created_at, status, is_placeholder)
                SELECT least(0, min(id)) - 1, 'Unknown customer', 'unknown@placeholder.invalid',
                       'Unknown', now(), 'pending_verification', true
                FROM customers;

                UPDATE integrity_review SET replacement_value = (SELECT id::text FROM couriers WHERE is_placeholder)
                WHERE rule = 'R1';
                UPDATE parcels p SET courier_id = r.replacement_value::integer
                FROM integrity_review r WHERE r.rule = 'R1' AND r.record_id = p.id;

                UPDATE integrity_review SET replacement_value = (SELECT id::text FROM customers WHERE is_placeholder)
                WHERE rule = 'R2';
                UPDATE parcels p SET customer_id = r.replacement_value::integer
                FROM integrity_review r WHERE r.rule = 'R2' AND r.record_id = p.id;

                UPDATE couriers SET status = CASE WHEN is_active THEN 'active' ELSE 'deactivated' END
                WHERE NOT is_placeholder;
                """);

            migrationBuilder.AlterColumn<int>(
                name: "courier_id",
                table: "parcels",
                type: "integer",
                nullable: false,
                oldClrType: typeof(int),
                oldType: "integer",
                oldNullable: true);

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
                INSERT INTO integrity_review (rule, record_id, original_value, replacement_value, needs_review)
                SELECT 'R3', id, status, lower(trim(status)), false
                FROM parcels
                WHERE status <> lower(trim(status))
                  AND lower(trim(status)) IN ('created', 'assigned', 'out_for_delivery', 'delivered', 'failed', 'returned');

                WITH history AS (
                    SELECT p.id, count(*) AS attempts,
                           count(*) FILTER (WHERE a.outcome = 'failed') AS failed,
                           count(*) FILTER (WHERE a.outcome = 'delivered') AS delivered
                    FROM parcels p JOIN delivery_attempts a ON a.parcel_id = p.id
                    WHERE lower(trim(p.status)) IN ('lost', 'lost?')
                    GROUP BY p.id
                )
                INSERT INTO integrity_review (rule, record_id, original_value, replacement_value, needs_review)
                SELECT 'R3', p.id, p.status,
                       CASE WHEN h.delivered > 0 THEN 'delivered' ELSE 'out_for_delivery' END, false
                FROM history h JOIN parcels p ON p.id = h.id
                WHERE h.delivered > 0 OR (h.attempts = 2 AND h.failed = 2 AND p.delivered_at IS NULL);

                UPDATE parcels p SET status = r.replacement_value
                FROM integrity_review r WHERE r.rule = 'R3' AND r.record_id = p.id;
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
                  AND p.delivered_at IS NULL;
                """);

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
                -- Existing ordinary customers start active. New accounts start pending verification.
                ALTER TABLE customers ALTER COLUMN status SET DEFAULT 'pending_verification';

                WITH duplicate_emails AS (
                    SELECT email_lower
                    FROM customers
                    WHERE NOT is_placeholder
                    GROUP BY email_lower
                    HAVING count(*) > 1
                )
                UPDATE customers c
                SET status = 'pending_verification'
                FROM duplicate_emails d
                WHERE NOT c.is_placeholder AND c.email_lower = d.email_lower;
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

            migrationBuilder.AddForeignKey(
                name: "FK_parcels_customers_customer_id",
                table: "parcels",
                column: "customer_id",
                principalTable: "customers",
                principalColumn: "id",
                onDelete: ReferentialAction.Restrict);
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

            migrationBuilder.AlterColumn<int>(
                name: "courier_id",
                table: "parcels",
                type: "integer",
                nullable: true,
                oldClrType: typeof(int),
                oldType: "integer");

            migrationBuilder.Sql("""
                UPDATE parcels p SET courier_id = r.original_value::integer
                FROM integrity_review r WHERE r.rule = 'R1' AND r.record_id = p.id
                  AND p.courier_id = r.replacement_value::integer;

                UPDATE parcels p SET customer_id = r.original_value::integer
                FROM integrity_review r WHERE r.rule = 'R2' AND r.record_id = p.id
                  AND p.customer_id = r.replacement_value::integer;

                -- Retain placeholders still used by parcels added after the upgrade.
                DELETE FROM couriers c WHERE c.is_placeholder
                  AND NOT EXISTS (SELECT 1 FROM parcels p WHERE p.courier_id = c.id);
                DELETE FROM customers c WHERE c.is_placeholder
                  AND NOT EXISTS (SELECT 1 FROM parcels p WHERE p.customer_id = c.id);

                UPDATE parcels p SET delivered_at = NULL
                FROM integrity_review r WHERE r.rule = 'R7' AND r.record_id = p.id
                  AND p.delivered_at = r.replacement_value::timestamptz;
                UPDATE parcels p SET weight_grams = r.original_value::integer
                FROM integrity_review r WHERE r.rule = 'R6' AND r.record_id = p.id
                  AND p.weight_grams = r.replacement_value::integer;
                UPDATE parcels p SET service_level = r.original_value
                FROM integrity_review r WHERE r.rule = 'R4' AND r.record_id = p.id
                  AND p.service_level = r.replacement_value;
                UPDATE parcels p SET status = r.original_value
                FROM integrity_review r WHERE r.rule = 'R3' AND r.record_id = p.id
                  AND p.status = r.replacement_value;

                DROP TABLE integrity_review;
                """);

            migrationBuilder.DropColumn(
                name: "email_lower",
                table: "customers");

            migrationBuilder.DropColumn(
                name: "is_placeholder",
                table: "customers");

            migrationBuilder.DropColumn(
                name: "status",
                table: "customers");

            migrationBuilder.DropColumn(
                name: "is_placeholder",
                table: "couriers");

            migrationBuilder.DropColumn(
                name: "status",
                table: "couriers");

        }
    }
}
