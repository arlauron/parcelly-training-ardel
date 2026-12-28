-- 1. Open parcels (`assigned` or `out_for_delivery`) per hub, through the courier's hub, largest first.
    select
        c.hub_id,
        count(p.id) as parcel_count_per_hub
    from couriers c
    inner join parcels p
        on p.courier_id = c.id
    where lower(p.status) in ('assigned', 'out_for_delivery')
    group by c.hub_id
    order by parcel_count_per_hub desc;

    -- hub_id | parcel_count_per_hub
    -- -------+---------------------
    -- 2      | 1865
    -- 1      | 1864
    -- 7      | 1771
    -- 4      | 1739
    -- 8      | 1737
    -- 3      | 1731
    -- 5      | 1720
    -- 6      | 1710

--2. Couriers with zero open parcels. Include their `is_active` flag. (A plain JOIN will miss them.)
    select
        c.id AS courier_id_with_no_open_parcels,
        c.is_active
    from couriers c
    where c.id not in (
        select p.courier_id
        from parcels p
        where lower(p.status) in ('assigned', 'out_for_delivery')
        and p.courier_id is not null
    )
    order by c.id;

    -- courier_id_with_no_open_parcels | is_active
    -- --------------------------------+----------
    -- 115                             | false
    -- 116                             | false
    -- 117                             | false
    -- 118                             | false
    -- 119                             | false
    -- 120                             | false

--3. The board in SQL: courier 42's open parcels per service level, with the count and the oldest `created_at`.
    select
        p.service_level,
        count(p.service_level) as parcels_per_service_level,
        MIN(p.created_at) AS oldest_created_at
    from couriers c
            left join parcels p
                    on c.id = p.courier_id
    where
        c.id = 42 and
        lower(p.status) in ('out_for_delivery', 'assigned')
    group by p.service_level
    order by p.service_level;

    -- service_level | parcels_per_service_level | oldest_created_at
    -- --------------+---------------------------+----------------------------------
    -- express       | 33                        | 2026-11-02 09:30:35.000000 +00:00
    -- same_day      | 13                        | 2026-11-01 14:40:05.000000 +00:00
    -- standard      | 90                        | 2026-11-01 15:46:35.000000 +00:00

--4. Top 5 customers by number of `returned` parcels. Break ties by customer id.
    with returned_parcels as (
        select *
        from parcels
        where lower(status) = 'returned'
    )
    select
        c.id,
        count(rp.id) as returned_customer_parcels
    from customers c 
    left join returned_parcels rp
    on rp.customer_id = c.id
    group by c.id 
    order by returned_customer_parcels desc, c.id desc
    limit 5;

    -- customer_id | returned_customer_parcels
    -- ------------+--------------------------
    -- 15662       | 7
    -- 1027        | 7
    -- 19507       | 6
    -- 16156       | 6
    -- 14706       | 6

--5. Average hours from `created_at` to `delivered_at` per service level, for delivered parcels created in October 2026 (Manila time). Ignore rows with no `delivered_at`. Does anything in the result look wrong?
    select 
        service_level,
        round(
            extract(epoch  from avg(delivered_at-created_at))/3600, 
        2) as average_arrival_time_in_hours
    from parcels
    where 
        delivered_at is not null and 
        (created_at >= timestamptz '2026-10-01 00:00:00+08:00'
        AND created_at < timestamptz '2026-11-01 00:00:00+08:00')
    group by service_level;
    -- service_level | average_delivery_hours
    -- --------------+-----------------------
    -- express       | 29.01
    -- overnight     | 42.16
    -- same_day      | 5.50
    -- standard      | 52.97
    -- From the results, the express average delivery hours is lower compared to overnight service. The result or the data is wrong since overnight delivieries should have been the faster option.

--6. How many parcels are `out_for_delivery` with 2 or more delivery attempts? *(If your EM has told you Day 2's fallback applies, this one is optional.)*
    select count(*) as total_parcels_attempted_two_or_more_times
    from (
            select
                p.id,
                count(da.id) as attempts
            from parcels p
                    inner join delivery_attempts da
                                on p.id = da.parcel_id
            where lower(p.status) = 'out_for_delivery'
            group by p.id
            having count(da.id) >= 2
        ) as out_of_delivery

    -- total_parcels_attempted_two_or_more_times
    -- -----------------------------------------
    -- 1692
