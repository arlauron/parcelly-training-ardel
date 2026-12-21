for each rule, how many rows break it, and what you do with them: **fix**, **delete**, or **keep and mark**, and why. Deleting delivery history is rarely right. Where the right answer is a business decision (for example what `lost?` should become), write who should decide and what you did until they do.

| R1 | `parcels.courier_id` points to a real courier (or is NULL) |
There are 35 rows that violate or referenced to a null courier ID.
I would keep and mark these parcels because they may represent actual shipments. 
I would consult the logistics team to verify the correct courier assignments or approve setting them to NULL. 
Until then, I would preserve the records and mark them for review.
To prevent this from happening again, I would add a nullable foreign key constraint referencing couriers.id.

| R2 | `parcels.customer_id` points to a real customer |
There are 13 rows where parcels referenced a null customer_id.
I would mark these parcels until verified then fix.
Because these parcels are actual shipments  and deleting these could result in losses.
To fix this problem, I would consult the logistics team to help find the customer and update the references.
To prevent this from happening again, I would add a required foreign key constraint referencing customers.id.

| R3 | `status` is one of the six statuses, exactly (lower case, no spaces) |
There are 194 rows with invalid status formatting based on my earlier validation.
I would fix known statuses using LOWER(TRIM(status)) to remove whitespace and convert them to lowercase.
For unknown statuses like lost?, I would keep and mark them until the logistics team decides the correct value.
To prevent future violations, I would add API validation and a CHECK constraint using NOT VALID to preserve existing invalid records.

| R4 | `service_level` is `standard`, `express` or `same_day` |
There are 9 rows affected where it was not between the three values.
My action for this situation is to keep these values, mark them consult with the team responsible for these.
I would not automatically change overnight to another value because it may have different delivery conditions.
To prevent this from happening again, I would add API validation and a database CHECK constraint allowing only the three valid service levels.

| R5 | `tracking_code` is unique |
There are 12 rows with duplicate tracking codes.
I would keep and mark these records until the logistics team verifies the correct tracking codes.
For now, I would use a non-unique index and a temporary trigger to prevent new duplicates.
Once verified, I would correct the tracking codes and enforce a UNIQUE constraint.

| R6 | `weight_grams` is positive |
There are 5 rows with negative weights.
I would temporarily fix these records by setting their weights to 1 gram while marking them for review.
I would consult warehouse operations to verify the actual weights and update them later.
To prevent future violations, I would add API validation and a CHECK constraint requiring weight_grams > 0.

| R7 | a `delivered` parcel has a `delivered_at` |
There are 18 delivered parcels with NULL delivered_at values.
I would keep and mark these records until their actual delivery timestamps are verified from logs.
To prevent future violations, I would update the delivery status and timestamp in one atomic transaction.
I would also add a CHECK constraint using NOT VALID to preserve existing records.

| R8 | every `delivery_attempts.parcel_id` points to a real parcel |
There are 8 rows affected attempts where parcel reference was invalid.
This situation means that an attampt was been made while there wereno parcel identifier being referenced.
My solution is to check delivery logs, recover missing parcel records, or correct the parcel references.
To fix and prevent this in the future is to add a required foreign key constraint on delivery_attempts.parcel_id referencing parcels.id, using ON DELETE RESTRICT or NO ACTION to preserve delivery history.
The migration adds this foreign key using `NOT VALID` to preserve the eight existing orphaned attempts while rejecting new invalid parcel references. Once the correct parcel records or references are recovered, validate it with `ALTER TABLE delivery_attempts VALIDATE CONSTRAINT "FK_delivery_attempts_parcels_parcel_id";`.

| R9 | customer email is unique, ignoring upper/lower case |
There are 10 affected rows representing 5 pairs of duplicate emails.
I would keep and mark these accounts until customer operations verifies whether they belong to the same customer.
For now, I would use a generated email_lower column, a non-unique index, and a temporary trigger to prevent new duplicates.
Once verified, I would merge or correct the accounts and enforce a case-insensitive UNIQUE index.
