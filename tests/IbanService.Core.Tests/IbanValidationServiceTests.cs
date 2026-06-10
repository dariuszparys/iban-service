using IbanService.Core.BankData;
using IbanService.Core.Validation;

namespace IbanService.Core.Tests;

public class IbanValidationServiceTests
{
    private static IbanValidationService Service()
    {
        using var stream = File.OpenRead(Path.Combine(AppContext.BaseDirectory, "TestData", "blz_fixture.txt"));
        return new IbanValidationService(InMemoryBankDataRepository.LoadGermanData(stream));
    }

    private static string PostbankIban()
    {
        var checkDigits = Mod97.ComputeCheckDigits("DE", "100100100987654321");
        return $"DE{checkDigits}100100100987654321";
    }

    [Fact]
    public void Valid_iban_yields_no_messages()
    {
        var outcome = Service().Validate("DE89370400440532013000");

        Assert.True(outcome.Valid);
        Assert.Empty(outcome.Messages);
        Assert.Equal("DE89370400440532013000", outcome.Iban);
    }

    [Fact]
    public void Wrong_checksum_yields_validation_failed()
    {
        var outcome = Service().Validate("DE89370400440532013001");

        Assert.False(outcome.Valid);
        Assert.Equal(["Validation failed."], outcome.Messages);
    }

    [Fact]
    public void Unparseable_input_yields_cannot_parse_message()
    {
        var outcome = Service().Validate("X");

        Assert.False(outcome.Valid);
        Assert.Equal(["Cannot parse as IBAN: Invalid country code."], outcome.Messages);
        Assert.Equal("X", outcome.Iban);
    }

    [Fact]
    public void Bank_code_validation_confirms_known_blz()
    {
        var outcome = Service().Validate(PostbankIban(), validateBankCode: true);

        Assert.True(outcome.Valid);
        Assert.Contains("Bank code valid: 10010010", outcome.Messages);
        Assert.True(outcome.CheckResults["bankCode"]);
    }

    [Fact]
    public void Bank_code_validation_rejects_unknown_blz()
    {
        var checkDigits = Mod97.ComputeCheckDigits("DE", "999999990987654321");
        var outcome = Service().Validate($"DE{checkDigits}999999990987654321", validateBankCode: true);

        Assert.False(outcome.Valid);
        Assert.Contains("Invalid bank code: 99999999", outcome.Messages);
        Assert.False(outcome.CheckResults["bankCode"]);
    }

    [Fact]
    public void Bank_code_validation_without_data_for_country_is_inconclusive()
    {
        // BE has a known bank code length but the service ships no Belgian registry
        var outcome = Service().Validate("BE68539007547034", validateBankCode: true);

        Assert.True(outcome.Valid);
        Assert.Contains("Cannot validate bank code length. No information available.", outcome.Messages);
        Assert.False(outcome.CheckResults["bankCode"]);
    }

    [Fact]
    public void Bic_lookup_fills_bank_data()
    {
        var outcome = Service().Validate(PostbankIban(), getBic: true);

        Assert.True(outcome.Valid);
        Assert.NotNull(outcome.BankData);
        Assert.Equal("10010010", outcome.BankData.BankCode);
        Assert.Equal("PBNKDEFFXXX", outcome.BankData.Bic);
        Assert.Equal("Postbank Ndl der Deutsche Bank", outcome.BankData.Name);
        Assert.Equal("Berlin", outcome.BankData.City);
    }

    [Fact]
    public void Bic_lookup_reports_unknown_bank_code()
    {
        var checkDigits = Mod97.ComputeCheckDigits("DE", "999999990987654321");
        var outcome = Service().Validate($"DE{checkDigits}999999990987654321", getBic: true);

        Assert.Contains("No BIC found for bank code: 99999999", outcome.Messages);
        Assert.Null(outcome.BankData);
    }

    [Fact]
    public void Bic_lookup_applies_commerzbank_sepa_bic_for_rule_0013_bank_codes()
    {
        // Bundesbank IBAN rule 0013: German bank codes matching xxx400xx are
        // Commerzbank and resolve to COBADEFFXXX regardless of the file BIC
        // (the 66640077 fixture record carries TESTDEFF123)
        var checkDigits = Mod97.ComputeCheckDigits("DE", "666400770987654321");
        var outcome = Service().Validate($"DE{checkDigits}666400770987654321", getBic: true);

        Assert.NotNull(outcome.BankData);
        Assert.Equal("COBADEFFXXX", outcome.BankData.Bic);
    }

    [Fact]
    public void Bic_lookup_without_country_data_is_inconclusive()
    {
        var outcome = Service().Validate("GB29NWBK60161331926819", getBic: true);

        Assert.True(outcome.Valid);
        Assert.Contains("Cannot get BIC. No information available.", outcome.Messages);
    }
}
