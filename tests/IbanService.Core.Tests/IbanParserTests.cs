using IbanService.Core;

namespace IbanService.Core.Tests;

public class IbanParserTests
{
    [Fact]
    public void TryParse_accepts_valid_iban_and_normalizes()
    {
        Assert.True(Iban.TryParse("de89 3704 0044 0532 0130 00", out var iban, out _));
        Assert.Equal("DE89370400440532013000", iban.Value);
        Assert.Equal("DE", iban.CountryCode);
        Assert.Equal("89", iban.CheckDigits);
        Assert.Equal("370400440532013000", iban.Bban);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("D")]
    [InlineData("1289370400440532013000")]
    public void TryParse_rejects_missing_or_numeric_country_code(string? input)
    {
        Assert.False(Iban.TryParse(input, out _, out var error));
        Assert.Equal("Invalid country code.", error);
    }

    [Theory]
    [InlineData("DEXX370400440532013000")]
    [InlineData("DE8")]
    public void TryParse_rejects_non_numeric_check_digits(string input)
    {
        Assert.False(Iban.TryParse(input, out _, out var error));
        Assert.Equal("Invalid / no check digits found.", error);
    }

    [Fact]
    public void TryParse_rejects_wrong_length_for_known_country()
    {
        // from the Go test suite: a too-short Italian IBAN
        Assert.False(Iban.TryParse("IT96R0123456789", out _, out var error));
        Assert.Equal("IBAN length invalid. Expected length for IT is 27.", error);
    }

    [Fact]
    public void TryParse_rejects_invalid_bban_characters()
    {
        Assert.False(Iban.TryParse("DE893704004405320130_0", out _, out var error));
        Assert.Equal("Invalid characters in BBAN: _", error);
    }

    [Fact]
    public void TryParse_allows_unknown_country_with_plausible_structure()
    {
        // Go parity: countries without a registered length are parsed leniently
        Assert.True(Iban.TryParse("XK051212012345678906", out var iban, out _));
        Assert.Equal("XK", iban.CountryCode);
    }

    [Fact]
    public void Validate_returns_valid_for_correct_checksum()
    {
        Assert.True(Iban.TryParse("DE89370400440532013000", out var iban, out _));
        Assert.True(iban.HasValidCheckDigits());
    }

    [Fact]
    public void Validate_fails_for_wrong_checksum()
    {
        Assert.True(Iban.TryParse("DE89370400440532013001", out var iban, out _));
        Assert.False(iban.HasValidCheckDigits());
    }
}
