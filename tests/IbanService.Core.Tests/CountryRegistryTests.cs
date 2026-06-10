using IbanService.Core;

namespace IbanService.Core.Tests;

public class CountryRegistryTests
{
    [Theory]
    [InlineData("DE", 22)]
    [InlineData("BE", 16)]
    [InlineData("IT", 27)]
    [InlineData("NO", 15)] // shortest
    [InlineData("MT", 31)] // longest
    [InlineData("PF", 27)] // French territory, FR format
    public void TryGet_returns_iban_length(string countryCode, int expectedLength)
    {
        Assert.True(CountryRegistry.TryGet(countryCode, out var spec));
        Assert.Equal(expectedLength, spec.IbanLength);
    }

    [Theory]
    [InlineData("DE", 8)]
    [InlineData("BE", 3)]
    [InlineData("NL", 4)]
    [InlineData("LU", 3)]
    [InlineData("CH", 5)]
    [InlineData("AT", 5)]
    [InlineData("LI", 5)]
    public void TryGet_returns_bank_code_length_for_supported_countries(string countryCode, int expected)
    {
        Assert.True(CountryRegistry.TryGet(countryCode, out var spec));
        Assert.Equal(expected, spec.BankCodeLength);
    }

    [Fact]
    public void TryGet_rejects_unknown_country() =>
        Assert.False(CountryRegistry.TryGet("XX", out _));

    [Fact]
    public void Country_name_map_contains_germany_and_is_populated()
    {
        Assert.Equal("DE", CountryRegistry.CountryNameToCode["Germany"]);
        Assert.True(CountryRegistry.CountryNameToCode.Count > 50);
    }
}
