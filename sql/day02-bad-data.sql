In `sql/day02-bad-data.sql`, one query per rule below that returns the rows breaking it, with the count:

| Rule | |
|---|---|
| R1 | `parcels.courier_id` points to a real courier (or is NULL) |
| R2 | `parcels.customer_id` points to a real customer |
| R3 | `status` is one of the six statuses, exactly (lower case, no spaces) |
| R4 | `service_level` is `standard`, `express` or `same_day` |
| R5 | `tracking_code` is unique |
| R6 | `weight_grams` is positive |
| R7 | a `delivered` parcel has a `delivered_at` |
| R8 | every `delivery_attempts.parcel_id` points to a real parcel |
| R9 | customer email is unique, ignoring upper/lower case |


| R1 | `parcels.courier_id` points to a real courier (or is NULL) |
    select
        p.id as parcel_id,
        p.courier_id,
        count(*) over () as total_violations    
    from parcels p
    left join couriers c
    on p.courier_id = c.id
    where p.courier_id is not null
    and c.id is null;

    -- parcel_id | courier_id | total_violations
    -- ----------+------------+-----------------
    -- 19957     | 907        | 35
    -- 29930     | 930        | 35
    -- 39903     | 903        | 35
    -- 49876     | 926        | 35
    -- 59849     | 949        | 35
    -- 69822     | 922        | 35
    -- 79795     | 945        | 35
    -- 89768     | 918        | 35
    -- 99741     | 941        | 35
    -- 109714    | 914        | 35
    -- 119687    | 937        | 35
    -- 129660    | 910        | 35
    -- 139633    | 933        | 35
    -- 149606    | 906        | 35
    -- 159579    | 929        | 35
    -- 169552    | 902        | 35
    -- 179525    | 925        | 35
    -- 189498    | 948        | 35
    -- 199471    | 921        | 35
    -- 209444    | 944        | 35
    -- 219417    | 917        | 35
    -- 229390    | 940        | 35
    -- 239363    | 913        | 35
    -- 249336    | 936        | 35
    -- 259309    | 909        | 35
    -- 279255    | 905        | 35
    -- 299201    | 901        | 35
    -- 309174    | 924        | 35
    -- 319147    | 947        | 35
    -- 329120    | 920        | 35
    -- 339093    | 943        | 35
    -- 349066    | 916        | 35
    -- 359039    | 939        | 35
    -- 369012    | 912        | 35
    -- 378985    | 935        | 35

| R2 | `parcels.customer_id` points to a real customer |
    select
        p.id as parcel_id,
        p.customer_id,
        count(*) over () as total_violations
    from parcels p
            left join customers c
                    on p.customer_id = c.id
    where c.id is null;
    -- parcel_id | customer_id | total_violations
    -- ----------+-------------+-----------------
    -- 399977    | 25077       | 13
    -- 5         | 25005       | 13
    -- 33336     | 25036       | 13
    -- 66667     | 25067       | 13
    -- 99998     | 25098       | 13
    -- 133329    | 25029       | 13
    -- 166660    | 25060       | 13
    -- 199991    | 25091       | 13
    -- 233322    | 25022       | 13
    -- 266653    | 25053       | 13
    -- 299984    | 25084       | 13
    -- 333315    | 25015       | 13
    -- 366646    | 25046       | 13

| R3 | `status` is one of the six statuses, exactly (lower case, no spaces) |
    select
        p.id as parcel_id,
        p.status,
        count(*) over () as total_violations
    from parcels p
    where p.status is null
    or trim(p.status) not in (
                                'assigned',
                                'created',
                                'delivered',
                                'failed',
                                'out_for_delivery',
                                'returned'
        )
    order by p.id;
    -- parcel_id | status    | total_violations
    -- ----------+-----------+-----------------
    -- 1         | lost?     | 194
    -- 3         | RETURNED  | 194
    -- 2114      | DELIVERED | 194
    -- 4225      | DELIVERED | 194
    -- ...       | ...       | ...
    -- (190 additional rows omitted)

| R4 | `service_level` is `standard`, `express` or `same_day` |
    select
        id as parcel_id,
        service_level,
        count(*) over () as violations
    from parcels
    where  service_level is null or
        service_level not in (
            'standard',
            'express',
            'same_day'
        )
    order by id;

    -- parcel_id | service_level | violations
    -- ----------+---------------+-----------
    -- 2         | overnight     | 9
    -- 44451     | overnight     | 9
    -- 88900     | overnight     | 9
    -- 133349    | overnight     | 9
    -- 177798    | overnight     | 9
    -- 222247    | overnight     | 9
    -- 266696    | overnight     | 9
    -- 311145    | overnight     | 9
    -- 355594    | overnight     | 9

| R5 | `tracking_code` is unique |
    select
        p.id as parcel_id,
        p.tracking_code,
        count(*) over () as violations
    from parcels p
    where p.tracking_code in (
        select tracking_code
        from parcels
        group by tracking_code
        having count(*) > 1
    )
    order by p.id;
    -- parcel_id | tracking_code | violations
    -- ----------+---------------+-----------
    -- 8         | PCL-000008-8  | 12
    -- 9         | PCL-000008-8  | 12
    -- 66675     | PCL-066675-0  | 12
    -- 66676     | PCL-066675-0  | 12
    -- 133342    | PCL-133342-6  | 12
    -- 133343    | PCL-133342-6  | 12
    -- 200009    | PCL-200009-1  | 12
    -- 200010    | PCL-200009-1  | 12
    -- 266676    | PCL-266676-3  | 12
    -- 266677    | PCL-266676-3  | 12
    -- 333343    | PCL-333343-9  | 12
    -- 333344    | PCL-333343-9  | 12

| R6 | `weight_grams` is positive |
    select 
        id as parcel_id,
        weight_grams,
        count(*) over () as violations
    from parcels 
    where weight_grams < 0
    group by parcel_id
    -- parcel_id | weight_grams | violations
    -- ----------+--------------+-----------
    -- 4         | -912         | 5
    -- 99995     | -699         | 5
    -- 199986    | -1213        | 5
    -- 299977    | -101         | 5
    -- 399968    | -2969        | 5

    -- Total violations: 5

| R7 | a `delivered` parcel has a `delivered_at` |
    select 
        id as parcel_id,
        status,
        delivered_at,
        count(*) over () as total_violations
    from parcels
    where delivered_at is null and lower(status) = 'delivered'
    -- parcel_id | status    | delivered_at | total_violations
    -- ----------+-----------+--------------+-----------------
    -- 20003     | delivered | NULL         | 18
    -- 40000     | delivered | NULL         | 18
    -- 59997     | delivered | NULL         | 18
    -- 79994     | delivered | NULL         | 18
    -- 119988    | delivered | NULL         | 18
    -- 139985    | delivered | NULL         | 18
    -- 159982    | delivered | NULL         | 18
    -- 179979    | delivered | NULL         | 18
    -- 199976    | delivered | NULL         | 18
    -- 219973    | delivered | NULL         | 18
    -- 239970    | delivered | NULL         | 18
    -- 259967    | delivered | NULL         | 18
    -- 279964    | delivered | NULL         | 18
    -- 299961    | delivered | NULL         | 18
    -- 319958    | delivered | NULL         | 18
    -- 339955    | delivered | NULL         | 18
    -- 359952    | delivered | NULL         | 18
    -- 379949    | delivered | NULL         | 18

| R8 | every `delivery_attempts.parcel_id` points to a real parcel |
    select
        p.id as parcel_id,
        da.id as attempt_id,
        da.parcel_id,
        count(*) over () as total_violations
    from delivery_attempts da
    left join parcels p 
    on da.parcel_id = p.id
    where p.id is null
    order by da.id;
    -- attempt_id | parcel_id | total_violations
    -- -----------+-----------+-----------------
    -- 461459     | 500001    | 8
    -- 461460     | 500002    | 8
    -- 461461     | 500003    | 8
    -- 461462     | 500004    | 8
    -- 461463     | 500005    | 8
    -- 461464     | 500006    | 8
    -- 461465     | 500007    | 8
    -- 461466     | 500008    | 8

| R9 | customer email is unique, ignoring upper/lower case |
    select
        c.id as customer_id,
        c.email,
        count(*) over () as total_violations
    from customers c
    where lower(c.email) in (
        select lower(email)
        from customers
        group by lower(email)
        having count(*) > 1
    )
    order by lower(c.email), c.id;
    -- customer_id | email                         | total_violations
    -- ------------+-------------------------------+-----------------
    -- 12019       | customer12019@example.test    | 10
    -- 12020       | CUSTOMER12019@EXAMPLE.TEST    | 10
    -- 16020       | customer16020@example.test    | 10
    -- 16021       | CUSTOMER16020@EXAMPLE.TEST    | 10
    -- 16          | customer16@example.test       | 10
    -- 17          | CUSTOMER16@EXAMPLE.TEST       | 10
    -- 4017        | customer4017@example.test     | 10
    -- 4018        | CUSTOMER4017@EXAMPLE.TEST     | 10
    -- 8018        | customer8018@example.test     | 10
    -- 8019        | CUSTOMER8018@EXAMPLE.TEST     | 10