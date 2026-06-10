using System.Collections.Frozen;

namespace IbanService.Core.BankData;

public sealed class InMemoryBankDataRepository : IBankDataRepository
{
    private readonly FrozenDictionary<string, BankRecord> _germanBanks;

    private InMemoryBankDataRepository(FrozenDictionary<string, BankRecord> germanBanks) =>
        _germanBanks = germanBanks;

    public static InMemoryBankDataRepository LoadGermanData(Stream blzFile)
    {
        var byBlz = new Dictionary<string, BankRecord>();
        foreach (var record in BlzFileParser.Parse(blzFile))
        {
            // several branch records can share a BLZ; the bank-code-owning
            // record (field 2 = "1") wins
            if (!byBlz.TryGetValue(record.Blz, out var existing) || (!existing.IsPaymentProvider && record.IsPaymentProvider))
            {
                byBlz[record.Blz] = record;
            }
        }

        return new InMemoryBankDataRepository(byBlz.ToFrozenDictionary());
    }

    public BankRecord? Find(string countryCode, string bankCode) =>
        countryCode == "DE" && _germanBanks.TryGetValue(bankCode, out var record) ? record : null;

    public bool HasDataFor(string countryCode) => countryCode == "DE";
}
