using System.Text.RegularExpressions;
using DotDapper.Api.Bookings;

namespace DotDapper.Api.Tests.Bookings;

public sealed class BookingCodesTests
{
    [Fact]
    public void Public_codes_are_short_and_avoid_lookalike_characters()
    {
        var codes = Enumerable.Range(0, 500).Select(_ => BookingCodes.NewPublicCode()).ToList();

        Assert.All(codes, c => Assert.Matches(new Regex("^DD-[2-9A-HJKMNP-Z]{5}$"), c));
        Assert.True(codes.Distinct().Count() > 490);
    }

    [Fact]
    public void Tokens_verify_against_their_hash_only()
    {
        var token = BookingCodes.NewManageToken();
        var hash = BookingCodes.Hash(token);

        Assert.True(BookingCodes.Verify(token, hash));
        Assert.False(BookingCodes.Verify(BookingCodes.NewManageToken(), hash));
        Assert.False(BookingCodes.Verify(null, hash));
        Assert.DoesNotContain(token, hash);
        Assert.True(token.Length >= 43); // 256 bits, base64url
    }
}
