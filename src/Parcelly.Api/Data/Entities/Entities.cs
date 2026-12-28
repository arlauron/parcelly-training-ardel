namespace Parcelly.Api.Data.Entities;

public class Hub
{
    public int Id { get; set; }
    public string Code { get; set; } = "";
    public string Name { get; set; } = "";
    public string City { get; set; } = "";
}

public class Courier
{
    public int Id { get; set; }
    public int HubId { get; set; }
    public string Name { get; set; } = "";
    public string Status { get; set; } = "pending_verification";
    public int MaxActiveParcels { get; set; } = 25;
    public bool IsActive { get; set; } = true;
}

public class Customer
{
    public int Id { get; set; }
    public string Name { get; set; } = "";
    public string Email { get; set; } = "";
    public string? Phone { get; set; }
    public string City { get; set; } = "";
    public string Status { get; set; } = "pending_verification";
    public DateTimeOffset CreatedAt { get; set; }
}

public class Parcel
{
    public long Id { get; set; }
    public string TrackingCode { get; set; } = "";
    public int CustomerId { get; set; }
    public int? CourierId { get; set; }
    public string ServiceLevel { get; set; } = "standard";
    public string Status { get; set; } = "created";
    public int WeightGrams { get; set; }
    public long DeclaredValueCents { get; set; }
    public DateTimeOffset CreatedAt { get; set; }
    public DateTimeOffset? DeliveredAt { get; set; }
}

public class DeliveryAttempt
{
    public long Id { get; set; }
    public long ParcelId { get; set; }
    public DateTimeOffset AttemptedAt { get; set; }
    public string Outcome { get; set; } = "";
    public string? Note { get; set; }
}