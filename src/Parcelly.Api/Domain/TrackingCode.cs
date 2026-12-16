namespace Parcelly.Api.Domain;

/// <summary>Tracking codes look like PCL-000123-7: prefix, zero-padded id, check digit.</summary>
public static class TrackingCode
{
    public static string For(long parcelId)
    {
        if (parcelId <= 0) throw new ArgumentOutOfRangeException(nameof(parcelId));
        var digits = parcelId.ToString("D6");
        return $"PCL-{digits}-{CheckDigit(digits)}";
    }

    public static bool IsValid(string? code)
    {
        if (string.IsNullOrWhiteSpace(code)) return false;
        var parts = code.Split('-');
        if (parts.Length != 3 || parts[0] != "PCL" || parts[1].Length < 6 || !parts[1].All(char.IsDigit)) return false;
        return parts[2] == CheckDigit(parts[1]).ToString();
    }

    private static int CheckDigit(string digits) => digits.Sum(c => c - '0') % 10;
}
