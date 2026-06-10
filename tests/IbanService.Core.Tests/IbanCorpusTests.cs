using System.Globalization;

using IbanService.Core;

namespace IbanService.Core.Tests;

/// <summary>
/// Golden corpus migrated from goiban-service/test/iban_test.txt:
/// 279 valid IBANs across 56 country codes.
/// </summary>
public class IbanCorpusTests
{
    public static TheoryData<string> CorpusIbans()
    {
        var data = new TheoryData<string>();
        foreach (var line in File.ReadLines(Path.Combine(AppContext.BaseDirectory, "TestData", "iban_corpus.txt")))
        {
            if (!string.IsNullOrWhiteSpace(line))
            {
                data.Add(line.Trim());
            }
        }

        return data;
    }

    [Theory]
    [MemberData(nameof(CorpusIbans))]
    public void Every_corpus_iban_parses_and_validates(string ibanText)
    {
        Assert.True(Iban.TryParse(ibanText, out var iban, out var error), $"{ibanText}: {error}");
        Assert.True(iban.HasValidCheckDigits(), $"{ibanText}: checksum rejected");
    }

    [Theory]
    [MemberData(nameof(CorpusIbans))]
    public void Mutating_check_digits_invalidates_every_corpus_iban(string ibanText)
    {
        var checkDigits = int.Parse(ibanText.AsSpan(2, 2), CultureInfo.InvariantCulture);
        var mutated = $"{ibanText[..2]}{(checkDigits + 1) % 100:D2}{ibanText[4..]}";

        Assert.True(Iban.TryParse(mutated, out var iban, out _));
        Assert.False(iban.HasValidCheckDigits(), $"{mutated}: mutation not detected");
    }
}
