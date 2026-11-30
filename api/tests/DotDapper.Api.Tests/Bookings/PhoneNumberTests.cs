using DotDapper.Api.Bookings;

namespace DotDapper.Api.Tests.Bookings;

public sealed class PhoneNumberTests
{
    [Theory]
    [InlineData("070-123 45 67", "+46701234567")]
    [InlineData("0701234567", "+46701234567")]
    [InlineData("+46 70 123 45 67", "+46701234567")]
    [InlineData("0046701234567", "+46701234567")]
    [InlineData("040-12 34 56", "+4640123456")]      // Malmö landline
    [InlineData("+44 (20) 7946 0958", "+442079460958")]
    public void Normalizes_to_E164(string input, string expected)
    {
        Assert.True(PhoneNumber.TryNormalize(input, out var normalized));
        Assert.Equal(expected, normalized);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("hello")]
    [InlineData("123")]
    [InlineData("+46 70 123 45 67 89 01 23")]
    public void Rejects_garbage(string? input)
    {
        Assert.False(PhoneNumber.TryNormalize(input, out _));
    }
}
