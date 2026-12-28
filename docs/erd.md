# Parcelly entity relationships

The diagram shows the PostgreSQL schema after `AddIntegrityConstraints`. Dashed lines show relationships. FK marks database-enforced references. A circle means zero is allowed, a bar means one, and a fork means many.

```mermaid
erDiagram
    hubs ||..o{ couriers : "has (logical)"
    customers ||..o{ parcels : places
    couriers |o..o{ parcels : handles
    parcels ||..o{ delivery_attempts : has

    customers {
        integer id PK
        text name
        text email
        text email_lower "stored lower(email), nullable"
        text phone "nullable"
        text city
        timestamptz created_at
        text status
    }

    parcels {
        bigint id PK
        text tracking_code
        integer customer_id FK
        integer courier_id FK "nullable"
        text status
        text service_level
        integer weight_grams
        bigint declared_value_cents
        timestamptz created_at
        timestamptz delivered_at "nullable unless delivered"
    }

    delivery_attempts {
        bigint id PK
        bigint parcel_id FK
        timestamptz attempted_at
        text outcome
        text note "nullable"
    }

    couriers {
        integer id PK
        text name
        integer hub_id
        boolean is_active
        integer max_active_parcels
        text status
    }

    hubs {
        integer id PK
        text code
        text name
        text city
    }

    integrity_review {
        text rule PK
        bigint record_id PK
        text original_value "nullable"
        text replacement_value "nullable"
        bigint evidence_id "nullable"
        boolean needs_review "defaults to true"
        timestamptz recorded_at "defaults to now()"
    }
```

## Relationships and constraints

- All three foreign keys restrict deletion of referenced records. The customer and delivery attempt foreign keys use `NOT VALID`, so existing orphaned rows can remain pending review while new references must be valid.
- `couriers.hub_id` identifies a hub by convention. The schema declares no foreign key to `hubs.id`.
- `integrity_review` uses the composite primary key `(rule, record_id)`. The rule determines which table owns the record. R7 stores the supporting delivery attempt ID in `evidence_id`. Neither ID has a foreign key.
- The indexes on `parcels.tracking_code` and `customers.email_lower` allow duplicates.
- Parcel status must be `created`, `assigned`, `out_for_delivery`, `delivered`, `failed`, or `returned`. Delivered parcels require a delivery timestamp.
- Service level must be `standard`, `express`, or `same_day`. Weight must be zero or greater.

See the [data decisions](day02-data-decisions.md) for the cleanup and review process.
