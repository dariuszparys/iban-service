namespace IbanService.Core.BankData;

public interface IBankDataRepository
{
    BankRecord? Find(string countryCode, string bankCode);

    /// <summary>True when the repository holds a bank registry for the country.</summary>
    bool HasDataFor(string countryCode);
}
