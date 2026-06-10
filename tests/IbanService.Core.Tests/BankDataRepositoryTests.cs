using IbanService.Core.BankData;

namespace IbanService.Core.Tests;

public class BankDataRepositoryTests
{
    private static InMemoryBankDataRepository LoadFixture()
    {
        using var stream = File.OpenRead(Path.Combine(AppContext.BaseDirectory, "TestData", "blz_fixture.txt"));
        return InMemoryBankDataRepository.LoadGermanData(stream);
    }

    [Fact]
    public void Finds_bank_by_blz()
    {
        var record = LoadFixture().Find("DE", "10010010");

        Assert.NotNull(record);
        Assert.Equal("PBNKDEFFXXX", record.Bic);
        Assert.Equal("Postbank Ndl der Deutsche Bank", record.Name);
    }

    [Fact]
    public void Returns_null_for_unknown_blz() =>
        Assert.Null(LoadFixture().Find("DE", "99999999"));

    [Fact]
    public void Returns_null_for_unsupported_country() =>
        Assert.Null(LoadFixture().Find("FR", "10010010"));

    [Fact]
    public void Deleted_records_are_not_loaded() =>
        Assert.Null(LoadFixture().Find("DE", "55555555"));
}
