-- Parcelly seed data. Deterministic: the same rows every time you run it.
-- Story: a courier company in the Visayas and Mindanao, data up to 2026-11-10.
-- Loaded by: dotnet run --project src/Parcelly.Api -- seed
SELECT setseed(0.42);

INSERT INTO hubs (id, code, name, city) VALUES
 (1,'CEB-1','Cebu City Hub','Cebu City'),(2,'CEB-2','Mandaue Hub','Mandaue'),(3,'LLC-1','Lapu-Lapu Hub','Lapu-Lapu'),
 (4,'DVO-1','Davao Hub','Davao City'),(5,'ILO-1','Iloilo Hub','Iloilo City'),(6,'BCD-1','Bacolod Hub','Bacolod'),
 (7,'CDO-1','Cagayan de Oro Hub','Cagayan de Oro'),(8,'TAC-1','Tacloban Hub','Tacloban');
SELECT setval(pg_get_serial_sequence('hubs','id'), 8);

-- 120 couriers, 15 per hub. Couriers 115-120 are inactive.
INSERT INTO couriers (id, hub_id, name, max_active_parcels, is_active)
SELECT i, ((i - 1) % 8) + 1, 'Courier ' || i, 150, i <= 114
FROM generate_series(1, 120) AS i;
SELECT setval(pg_get_serial_sequence('couriers','id'), 120);

-- 20,000 customers. Every 14th customer has no phone number on file.
INSERT INTO customers (id, name, email, phone, city, created_at)
SELECT i,
       'Customer ' || i,
       'customer' || i || '@example.test',
       CASE WHEN i % 14 = 0 THEN NULL ELSE '+63 9' || lpad(((i * 7919) % 1000000000)::text, 9, '0') END,
       (ARRAY['Cebu City','Cebu City','Cebu City','Mandaue','Lapu-Lapu','Davao City','Davao City','Iloilo City','Bacolod',
              'Cagayan de Oro','Tacloban','Talisay','Tagbilaran','Dumaguete','Cebu City','Mandaue','Davao City','Iloilo City',
              'Bacolod','Cagayan de Oro'])[1 + (i % 20)],
       timestamptz '2025-01-01 00:00+08' + (i * interval '23 minutes')
FROM generate_series(1, 20000) AS i;
SELECT setval(pg_get_serial_sequence('customers','id'), 20000);

-- 400,000 parcels, one every 35 seconds from 2026-06-01. The last 20,000 are still open.
INSERT INTO parcels (id, tracking_code, customer_id, courier_id, service_level, status, weight_grams, declared_value_cents, created_at, delivered_at)
SELECT i,
       'PCL-' || lpad(i::text, 6, '0') || '-' || ((SELECT sum(d::int) FROM unnest(string_to_array(lpad(i::text, 6, '0'), NULL)) d) % 10),
       1 + floor(random() * 20000)::int,
       NULL, -- set below
       CASE WHEN r_sl < 0.70 THEN 'standard' WHEN r_sl < 0.92 THEN 'express' ELSE 'same_day' END,
       CASE WHEN i > 380000 THEN
              CASE WHEN r_st < 0.30 THEN 'created' WHEN r_st < 0.75 THEN 'assigned' ELSE 'out_for_delivery' END
            ELSE
              CASE WHEN r_st < 0.90 THEN 'delivered' WHEN r_st < 0.94 THEN 'failed' ELSE 'returned' END
       END,
       100 + floor(random() * 9900)::int,
       (1 + floor(random() * 2000)::int) * 5000,
       timestamptz '2026-06-01 00:00+08' + (i * interval '35 seconds'),
       NULL
FROM (SELECT i, random() AS r_sl, random() AS r_st FROM generate_series(1, 400000) AS i) s;
SELECT setval(pg_get_serial_sequence('parcels','id'), 400000);

-- Every parcel that left the "created" state has a courier (active couriers 1-114, spread evenly).
UPDATE parcels SET courier_id = 1 + ((id * 7919) % 114) WHERE status <> 'created';
UPDATE parcels SET delivered_at = created_at + CASE service_level
    WHEN 'same_day' THEN (2 + id % 8) * interval '1 hour'
    WHEN 'express'  THEN interval '1 day' + (id % 600) * interval '1 minute'
    ELSE (1 + id % 3) * interval '1 day' + (id % 600) * interval '1 minute' END
WHERE status = 'delivered';

-- Courier 7 is at capacity: exactly 150 open (assigned or out for delivery) parcels.
WITH need AS (
  SELECT 150 - count(*) AS n FROM parcels WHERE courier_id = 7 AND status IN ('assigned','out_for_delivery')
)
UPDATE parcels SET courier_id = 7, status = 'assigned'
WHERE id IN (SELECT id FROM parcels WHERE status = 'created' ORDER BY id LIMIT (SELECT n FROM need));

-- Delivery attempts: one success per delivered parcel, three per failed/returned parcel,
-- and 0-2 failed attempts for parcels out for delivery.
INSERT INTO delivery_attempts (parcel_id, attempted_at, outcome, note)
SELECT id, delivered_at - interval '5 minutes', 'delivered', NULL FROM parcels WHERE status = 'delivered';
INSERT INTO delivery_attempts (parcel_id, attempted_at, outcome, note)
SELECT p.id, p.created_at + n * interval '1 day', 'failed', (ARRAY['nobody home','wrong address','refused'])[n]
FROM parcels p CROSS JOIN generate_series(1, 3) AS n WHERE p.status IN ('failed','returned');
INSERT INTO delivery_attempts (parcel_id, attempted_at, outcome, note)
SELECT p.id, p.created_at + n * interval '6 hours', 'failed', 'nobody home'
FROM parcels p CROSS JOIN generate_series(1, 2) AS n WHERE p.status = 'out_for_delivery' AND n <= p.id % 3;

-- Rows imported from the legacy system in 2025.
UPDATE parcels SET courier_id = 900 + (id % 50) WHERE id % 9973 = 11 AND status = 'delivered';
UPDATE parcels SET customer_id = 25000 + (id % 100) WHERE id % 33331 = 5;
UPDATE parcels SET status = upper(status) WHERE id % 2111 = 3 AND courier_id IS DISTINCT FROM 7;
UPDATE parcels SET status = status || ' ' WHERE id % 3001 = 7 AND courier_id IS DISTINCT FROM 7;
UPDATE parcels SET status = 'lost?' WHERE id % 77777 = 1 AND courier_id IS DISTINCT FROM 7;
UPDATE parcels SET service_level = 'overnight' WHERE id % 44449 = 2;
UPDATE parcels p SET tracking_code = q.tracking_code FROM parcels q WHERE p.id % 66667 = 9 AND q.id = p.id - 1;
UPDATE parcels SET weight_grams = -weight_grams WHERE id % 99991 = 4;
UPDATE parcels SET delivered_at = NULL WHERE id % 19997 = 6 AND status = 'delivered';
UPDATE customers SET email = upper('customer' || (id - 1) || '@example.test') WHERE id % 4001 = 17;
INSERT INTO delivery_attempts (parcel_id, attempted_at, outcome, note)
SELECT 500000 + n, timestamptz '2026-03-01 09:00+08' + n * interval '1 hour', 'delivered', 'imported' FROM generate_series(1, 8) AS n;

ANALYZE;
