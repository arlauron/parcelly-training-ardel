namespace Parcelly.Api.Domain;

public static class ParcelStatuses
{
    public const string Created = "created";
    public const string Assigned = "assigned";
    public const string OutForDelivery = "out_for_delivery";
    public const string Delivered = "delivered";
    public const string Failed = "failed";
    public const string Returned = "returned";
    public const string CustomerUnlocated = "customer_unlocated";
    public const string PendingVerification = "pending_verification";
    /// <summary>Statuses that still need work from a courier.</summary>
    public static readonly string[] Open = [Created, Assigned, OutForDelivery];
}

public static class ServiceLevels
{
    public const string Standard = "standard";
    public const string Express = "express";
    public const string SameDay = "same_day";

    public static readonly string[] All = [Standard, Express, SameDay];
}
