using IbanService.Core.BankData;

namespace IbanService.Core.Tests;

public class BlzFileParserTests
{
    private static string FixturePath =>
        Path.Combine(AppContext.BaseDirectory, "TestData", "blz_fixture.txt");

    private static List<BankRecord> ParseFixture()
    {
        using var stream = File.OpenRead(FixturePath);
        return [.. BlzFileParser.Parse(stream)];
    }

    [Fact]
    public void Parses_all_fields_of_a_standard_record()
    {
        var record = ParseFixture().Single(r => r.Blz == "10000000");

        Assert.Equal("Bundesbank", record.Name);
        Assert.Equal("BBk Berlin", record.ShortName);
        Assert.Equal("10591", record.PostalCode);
        Assert.Equal("Berlin", record.City);
        Assert.Equal("MARKDEF1100", record.Bic);
        Assert.Equal("09", record.CheckDigitMethod);
        Assert.True(record.IsPaymentProvider);
        Assert.False(record.IsMarkedForDeletion);
        Assert.Null(record.SuccessorBlz);
        Assert.Null(record.IbanRule);
    }

    [Fact]
    public void Parses_deletion_announcement_and_successor_blz()
    {
        var record = ParseFixture().Single(r => r.Blz == "10060198");

        Assert.True(record.IsMarkedForDeletion);
        Assert.Equal("37060193", record.SuccessorBlz);
    }

    [Fact]
    public void Parses_iban_rule_from_extended_174_char_records()
    {
        var records = ParseFixture();

        Assert.Equal("000100", records.Single(r => r.Blz == "11111111").IbanRule);
        Assert.Equal("001300", records.Single(r => r.Blz == "22222222").IbanRule);
        Assert.Equal("000000", records.Single(r => r.Blz == "33333333").IbanRule);
    }

    [Fact]
    public void Flags_non_payment_providers()
    {
        Assert.False(ParseFixture().Single(r => r.Blz == "44444444").IsPaymentProvider);
    }

    [Fact]
    public void Skips_records_with_change_flag_D()
    {
        Assert.DoesNotContain(ParseFixture(), r => r.Blz == "55555555");
    }

    [Fact]
    public void Reads_latin1_umlauts()
    {
        var record = ParseFixture().Single(r => r.Blz == "20220800");

        Assert.Equal("München", record.City);
    }

    [Fact]
    public void Parses_the_full_bundesbank_file_without_errors()
    {
        // smoke test against the real embedded data set used by the API
        using var stream = File.OpenRead(Path.Combine(AppContext.BaseDirectory, "TestData", "blz.txt"));
        var records = BlzFileParser.Parse(stream).ToList();

        Assert.True(records.Count > 10_000, $"only {records.Count} records parsed");
        Assert.All(records, r => Assert.Equal(8, r.Blz.Length));
    }
}
