using IbanService.Core;

namespace IbanService.Core.Tests;

public class Mod97Tests
{
    [Theory]
    [InlineData("DE89370400440532013000")]
    [InlineData("GB29NWBK60161331926819")]
    [InlineData("BE68539007547034")]
    public void HasValidCheckDigits_accepts_known_good_ibans(string iban) =>
        Assert.True(Mod97.HasValidCheckDigits(iban));

    [Theory]
    [InlineData("DE88370400440532013000")] // off-by-one check digit
    [InlineData("DE89370400440532013001")] // mutated BBAN digit
    public void HasValidCheckDigits_rejects_wrong_checksums(string iban) =>
        Assert.False(Mod97.HasValidCheckDigits(iban));

    [Fact]
    public void HasValidCheckDigits_rejects_non_alphanumeric() =>
        Assert.False(Mod97.HasValidCheckDigits("DE89-7040-440532013000"));

    [Fact]
    public void HasValidCheckDigits_rejects_too_short_input() =>
        Assert.False(Mod97.HasValidCheckDigits("DE89"));

    [Theory]
    [InlineData("DE", "370400440532013000", "89")]
    [InlineData("GB", "NWBK60161331926819", "29")]
    [InlineData("BE", "539007547034", "68")]
    public void ComputeCheckDigits_matches_known_ibans(string countryCode, string bban, string expected) =>
        Assert.Equal(expected, Mod97.ComputeCheckDigits(countryCode, bban));

    [Fact]
    public void ComputeCheckDigits_round_trips_through_validation()
    {
        var checkDigits = Mod97.ComputeCheckDigits("DE", "10000000123456789");
        Assert.True(Mod97.HasValidCheckDigits($"DE{checkDigits}10000000123456789"));
    }

    [Fact]
    public void ComputeCheckDigits_pads_single_digit_results_with_zero()
    {
        // every computed check digit pair must be two characters, 02..98
        for (var account = 0; account < 50; account++)
        {
            var bban = $"37040044{account:D10}";
            var checkDigits = Mod97.ComputeCheckDigits("DE", bban);
            Assert.Equal(2, checkDigits.Length);
            Assert.True(Mod97.HasValidCheckDigits($"DE{checkDigits}{bban}"));
        }
    }

    [Fact]
    public void ComputeCheckDigits_throws_on_invalid_bban_characters() =>
        Assert.Throws<ArgumentException>(() => Mod97.ComputeCheckDigits("DE", "37040Ö44"));
}
