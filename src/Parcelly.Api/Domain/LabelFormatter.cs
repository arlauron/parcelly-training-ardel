using Parcelly.Api.Data.Entities;

namespace Parcelly.Api.Domain;

/// <summary>Builds the text printed on a shipping label.</summary>
public static class LabelFormatter
{
    public static string Format(Parcel parcel, Customer customer)
    {
        // Couriers call the recipient before delivery; the label shows only the last 4 digits.
        var maskedPhone = "***-" + customer.Phone!.Substring(customer.Phone.Length - 4);
        return string.Join('\n',
            parcel.TrackingCode,
            customer.Name,
            customer.City,
            $"Phone: {maskedPhone}",
            $"Service: {parcel.ServiceLevel.ToUpperInvariant()}");
    }
}
