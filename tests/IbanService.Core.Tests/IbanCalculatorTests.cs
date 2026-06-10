using IbanService.Core.BankData;
using IbanService.Core.Calculation;

namespace IbanService.Core.Tests;

public class IbanCalculatorTests
{
    private static InMemoryBankDataRepository FixtureRepository()
    {
        using var stream = File.OpenRead(Path.Combine(AppContext.BaseDirectory, "TestData", "blz_fixture.txt"));
        return InMemoryBankDataRepository.LoadGermanData(stream);
    }

    private static IbanCalculator Calculator(IbanRuleHandling handling = IbanRuleHandling.Lenient) =>
        new(FixtureRepository(), handling);

    [Fact]
    public void Calculates_german_iban_with_account_padding()
    {
        var result = Calculator().Calculate("DE", "37040044", "532013000");

        Assert.True(result.Valid);
        Assert.Equal("DE89370400440532013000", result.Iban);
    }

    [Fact]
    public void Calculates_belgian_iban_with_bank_code_padding()
    {
        var result = Calculator().Calculate("BE", "539", "007547034");

        Assert.True(result.Valid);
        Assert.Equal("BE68539007547034", result.Iban);
    }

    [Fact]
    public void Country_code_is_case_insensitive()
    {
        var result = Calculator().Calculate("be", "539", "007547034");

        Assert.True(result.Valid);
        Assert.Equal("BE68539007547034", result.Iban);
    }

    [Fact]
    public void Rejects_invalid_country_code()
    {
        var result = Calculator().Calculate("12", "37040044", "532013000");

        Assert.False(result.Valid);
        Assert.Equal("Invalid country code.", result.Message);
    }

    [Fact]
    public void Rejects_oversized_input()
    {
        var result = Calculator().Calculate("DE", "37040044", "12345678901");

        Assert.False(result.Valid);
        Assert.Equal(
            "Invalid IBAN length. Check your country, bank code and account number for additional digits.",
            result.Message);
    }

    [Fact]
    public void Rejects_input_with_invalid_characters()
    {
        var result = Calculator().Calculate("DE", "37040044", "53201!000");

        Assert.False(result.Valid);
        Assert.Equal("Could not generate check digits.", result.Message);
    }

    [Fact]
    public void Refuses_calculation_for_iban_rule_0001()
    {
        var result = Calculator().Calculate("DE", "11111111", "123456");

        Assert.False(result.Valid);
        Assert.Equal("000100", result.IbanRule);
        Assert.Equal(
            "IBAN calculation is not allowed for bank code 11111111 (Bundesbank IBAN rule 0001).",
            result.Message);
    }

    [Fact]
    public void Flags_institution_specific_rules_in_lenient_mode()
    {
        var result = Calculator().Calculate("DE", "22222222", "123456");

        Assert.True(result.Valid);
        Assert.Equal("001300", result.IbanRule);
        Assert.True(result.RequiresInstitutionSpecificRule);
        // standard calculation result is still returned
        Assert.NotNull(result.Iban);
        Assert.StartsWith("DE", result.Iban, StringComparison.Ordinal);
    }

    [Fact]
    public void Refuses_institution_specific_rules_in_strict_mode()
    {
        var result = Calculator(IbanRuleHandling.Strict).Calculate("DE", "22222222", "123456");

        Assert.False(result.Valid);
        Assert.Equal("001300", result.IbanRule);
        Assert.True(result.RequiresInstitutionSpecificRule);
        Assert.Equal(
            "Bank code 22222222 uses Bundesbank IBAN rule 0013, which requires an institution-specific calculation.",
            result.Message);
    }

    [Fact]
    public void Standard_rule_0000_calculates_without_warnings()
    {
        var result = Calculator(IbanRuleHandling.Strict).Calculate("DE", "33333333", "123456");

        Assert.True(result.Valid);
        Assert.Equal("000000", result.IbanRule);
        Assert.False(result.RequiresInstitutionSpecificRule);
    }

    [Fact]
    public void Calculated_ibans_have_valid_checksums()
    {
        var result = Calculator().Calculate("DE", "10010010", "987654321");

        Assert.True(result.Valid);
        Assert.True(Iban.TryParse(result.Iban, out var iban, out _));
        Assert.True(iban.HasValidCheckDigits());
    }

    [Fact]
    public void Works_without_a_bank_data_repository()
    {
        var calculator = new IbanCalculator(bankData: null);
        var result = calculator.Calculate("DE", "37040044", "532013000");

        Assert.True(result.Valid);
        Assert.Equal("DE89370400440532013000", result.Iban);
        Assert.Null(result.IbanRule);
    }
}
