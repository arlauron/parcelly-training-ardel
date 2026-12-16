using Parcelly.Api.Domain;

namespace Parcelly.UnitTests.Domain;

public class TrackingCodeTests
{
    [Fact]
    public void For_pads_the_id_and_adds_a_check_digit()
    {
        Assert.Equal("PCL-000123-6", TrackingCode.For(123));
    }

    [Theory]
    [InlineData("PCL-000123-6", true)]
    [InlineData("PCL-000123-5", false)]
    [InlineData("XYZ-000123-6", false)]
    [InlineData("", false)]
    [InlineData(null, false)]
    public void IsValid_checks_prefix_digits_and_check_digit(string? code, bool expected)
    {
        Assert.Equal(expected, TrackingCode.IsValid(code));
    }

    [Fact]
    public void For_rejects_ids_below_one()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => TrackingCode.For(0));
    }
}
