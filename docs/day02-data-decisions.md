for each rule, how many rows break it, and what you do with them: **fix**, **delete**, or **keep and mark**, and why. Deleting delivery history is rarely right. Where the right answer is a business decision (for example what `lost?` should become), write who should decide and what you did until they do.

| R1 | `parcels.courier_id` points to a real courier (or is NULL) |
There are 35 parcels with a courier ID that does not match an existing courier. The original R1 query excludes parcels whose courier ID is NULL.
I would fix and mark these parcels to preserve their shipment history. For each invalid or NULL courier ID, the migration records the parcel ID, original courier ID, and placeholder courier ID in integrity_review so Logistics Operations can verify the assignment.
I would assign these parcels to one shared Unknown courier. This courier has is_placeholder = true, is inactive, and has zero capacity. Ordinary couriers default to is_placeholder = false.
To prevent future violations, the migration makes parcels.courier_id required and adds a foreign key that prevents deletion of a courier while parcels still reference it.

After implementing the changes, I expect the R1 query to return zero rows. Each affected parcel now references the placeholder courier and remains flagged for review until Logistics Operations identifies the correct courier.
Before:
-- parcel_id | courier_id | total_violations
-- ----------+------------+-----------------
-- 19957     | 907        | 35
-- 29930     | 930        | 35
-- 39903     | 903        | 35
-- 49876     | 926        | 35
-- 59849     | 949        | 35
-- 30 rows follows --
After:
-- parcel_id | courier_id | total_violations
-- ----------+------------+-----------------
-- 0 rows follows --

| R2 | `parcels.customer_id` points to a real customer |
There are 13 parcels with invalid customer references.
I would fix and mark these parcels to preserve their shipment history.
The migration records each parcel ID, its original customer ID, and the replacement customer ID in integrity_review. It assigns all 13 parcels to one shared Unknown customer with is_placeholder = true. Ordinary customers default to is_placeholder = false.
To prevent future violations, the migration keeps parcels.customer_id required and adds a validated foreign key. The database prevents deletion of a customer while parcels still reference that account.

After implementing the changes, I expect the R2 query to return zero parcels because every customer_id now references an existing customer. The 13 affected parcels remain flagged in integrity_review so Customer Operations and Logistics can identify the correct customers and replace the placeholder assignments.
Before:
-- parcel_id | customer_id | total_violations
-- ----------+-------------+-----------------
-- 399977    | 25077       | 13
-- 5         | 25005       | 13
-- 33336     | 25036       | 13
-- 10 rows follows --
After:
-- parcel_id | customer_id | total_violations
-- ----------+-------------+-----------------
-- 0 rows follows --

| R3 | `status` is one of the six statuses, exactly (lower case, no spaces) |
There are 194 rows with invalid status values or formatting.
I would fix recognized statuses using LOWER(TRIM(status)).
Five parcels marked `lost?` had successful attempts and existing delivery timestamps. The migration marks them delivered and preserves those timestamps. Logistics Operations approved classifying the remaining parcel as out_for_delivery based on two failed attempts and no delivery timestamp in the training data.
The database check allows exactly six statuses. The API should enforce the same list.

After implementing the changes, I expect the R3 query to return zero rows. The migration normalizes recognized statuses and uses delivery attempts to classify both `lost?` and `lost`. It preserves existing delivery timestamps and uses the latest successful attempt when a timestamp is missing.
Before:
-- parcel_id | status    | total_violations
-- ----------+-----------+-----------------
-- 1         | lost?     | 194
-- 3         | RETURNED  | 194
-- 2114      | DELIVERED | 194
-- 4225      | DELIVERED | 194
-- ...       | ...       | ...
-- (190 additional rows omitted)
After:
-- parcel_id | status    | total_violations
-- ----------+-----------+-----------------
-- 0 rows follows --

| R4 | `service_level` is `standard`, `express` or `same_day` |
I would fix and mark these records by temporarily changing overnight to express while preserving their original values for auditing.
I chose express because my SQL analysis of October 2026 deliveries showed that overnight parcels took an average of 42.16 hours to deliver, compared to 29.01 hours for express and 52.97 hours for standard.
Since the overnight deliveries took longer than 24 hours on average, I consider express a reasonable based on the observed delivery times.
Logistics Operations and Service Management approved the temporary mapping from overnight to express. The migration preserves the original service levels for review.
To prevent future violations, I would add API validation and a CHECK constraint restricting service levels to standard, express, and same_day.

After implementing the changes, the R4 query return zero rows. The migration changes `overnight` to `express` and records both values in `integrity_review` so Service Management can revisit the temporary mapping.
Before:
-- parcel_id | service_level | violations
-- ----------+---------------+-----------
-- 2         | overnight     | 9
-- 44451     | overnight     | 9
-- 88900     | overnight     | 9
-- 6 rows follows -- 
After:
-- parcel_id | service_level | violations
-- ----------+-----------+-----------------
-- 0 rows follows --

| R5 | `tracking_code` is unique |
There are 12 rows representing 6 pairs of duplicate tracking codes.
I would fix these records without deleting or automatically merging parcels.
With approval from the Logistics and Warehouse Operations Departments, I would correct the duplicate tracking codes using their corresponding parcel IDs while preserving their original values for auditing.
I would verify that all existing tracking codes are unique before applying the database constraint.
To prevent future violations, I would add a UNIQUE index on `tracking_code` at the database level and implement application-level validation to reject duplicate submissions.

After implementing the changes, I expect the R5 query to return 12 parcels across six duplicate pairs. The migration keeps each tracking code and shipment status unchanged and flags both parcels in each pair in `integrity_review`. The current index allows duplicates. Once Logistics and Warehouse Operations verify the codes, I’ll correct them, confirm the query returns zero rows, and add the unique index.

| R6 | `weight_grams` is nonnegative, with zero reserved for unverified weights |
There are 5 rows with negative weights.
I would fix and mark these records by temporarily setting their weights to 0 grams and marking them for verification, while preserving their original values for auditing.
With approval from the Warehouse Operations Department, I would use 0 grams to represent an unverified weight rather than assigning an arbitrary positive weight.
I would require Warehouse Operations to verify the actual weights before the parcels are used for weight-dependent operations.
To prevent future violations, I would add API validation and a CHECK constraint requiring weight_grams >= 0.

After implementing the changes, I expect the negative-weight query to return zero rows. The migration records the five original weights in `integrity_review` and sets each weight to zero. Warehouse Operations still needs to weigh those parcels before any weight-dependent operation.
Before:
-- parcel_id | weight_grams | violations
-- ----------+--------------+-----------
-- 4         | -912         | 5
-- 99995     | -699         | 5
-- 199986    | -1213        | 5
-- 299977    | -101         | 5
-- 399968    | -2969        | 5
After:
-- parcel_id | weight_grams | violations
-- ----------+--------------+-----------
-- 0 rows follows --


| R7 | a `delivered` parcel has a `delivered_at` |
There are 18 delivered parcels with NULL `delivered_at` values.
I would fix these records by restoring their missing delivery timestamps using the corresponding successful delivery attempts.
After investigating the delivery attempts, I confirmed that all 18 affected parcels have a recorded attempt with an outcome of `delivered`.
With approval from the Logistics and Warehouse Operations Departments, I would use the verified `attempted_at` values as the missing `delivered_at` timestamps while preserving the original values and supporting attempt records for auditing.
I would keep the parcels' statuses as `delivered` because their delivery attempts provide supporting evidence that delivery was completed.
To prevent future violations, I would update the delivery status and timestamp atomically and add a CHECK constraint requiring parcels with a `delivered` status to have a non-NULL `delivered_at` value.

After implementing the changes, I expect the R7 query to return zero rows. The migration fills each missing timestamp from the latest successful delivery attempt and records the timestamp and attempt ID in `integrity_review` for auditing.
Before:
-- parcel_id | status    | delivered_at | total_violations
-- ----------+-----------+--------------+-----------------
-- 20003     | delivered | NULL         | 18
-- 40000     | delivered | NULL         | 18
-- 16 rows follows --
After:
-- parcel_id | status    | delivered_at | total_violations
-- ----------+-----------+--------------+-----------------
-- 0 rows follows --

| R8 | every `delivery_attempts.parcel_id` points to a real parcel |
There are 8 rows affected attempts where parcel reference was invalid.
This situation means that an attempt has been made while there were no parcel identifier being referenced.
My solution is to check delivery logs, recover missing parcel records, or correct the parcel references.
To fix and prevent this in the future is to add a required foreign key constraint on delivery_attempts.parcel_id referencing parcels.id, using ON DELETE RESTRICT or NO ACTION to preserve delivery history.
The migration adds this foreign key using `NOT VALID` to preserve the eight existing orphaned attempts while rejecting new invalid parcel references. Once the correct parcel records or references are recovered, validate it with `ALTER TABLE delivery_attempts VALIDATE CONSTRAINT "FK_delivery_attempts_parcels_parcel_id";`.

After implementing the changes, I still expect the R8 query to return eight attempts. The migration records each attempt ID and its original parcel ID in `integrity_review` and flags it for review. After recovering the missing parcels or correcting the references, I’ll confirm the query returns zero rows and validate the foreign key.

| R9 | customer email is unique, ignoring upper/lower case |
There are 10 affected rows representing 5 pairs of duplicate emails.
I would fix and mark these accounts by changing their statuses to `pending_verification` until the Customer Operations Department verifies whether they belong to the same customer.
Customer Operations approved restoring the original addresses for the five accounts overwritten by the training seed. The migration preserves both addresses in each pair for auditing and flags all ten accounts for verification. Unresolved collisions block the unique index until verified addresses are available.
I would preserve all customer records and their historical references without automatically deleting or merging accounts.
Once verified, I would correct the email addresses or merge the accounts if necessary, ensuring that all historical references are preserved.
To prevent future violations, I would add a case-insensitive UNIQUE index on `lower(email)` and implement application-level validation to reject duplicate email registrations.

After implementing the changes, I still expect the R9 duplicate-email query to return ten accounts across five pairs. The migration leaves the current addresses unchanged and records them in `integrity_review`. It also marks accounts with uppercase letters in their email or a missing email as `pending_verification`, so the review count can exceed ten. The index on `email_lower` allows duplicates until Customer Operations verifies the addresses and I resolve the collisions and add the unique index.