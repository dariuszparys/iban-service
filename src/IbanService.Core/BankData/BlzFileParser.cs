using System.Text;

namespace IbanService.Core.BankData;

/// <summary>
/// Parses the fixed-width Bundesbank Bankleitzahlendatei (ISO-8859-1, CRLF).
/// Supports both the 168-char public format and the 174-char extended format
/// that carries field 14 (IBAN rule). Records flagged as deleted (field 11 = "D")
/// are skipped.
/// </summary>
public static class BlzFileParser
{
    public static IEnumerable<BankRecord> Parse(Stream stream)
    {
        using var reader = new StreamReader(stream, Encoding.Latin1);
        while (reader.ReadLine() is { } line)
        {
            if (ParseLine(line) is { } record)
            {
                yield return record;
            }
        }
    }

    public static BankRecord? ParseLine(string line)
    {
        if (line.Length < 168)
        {
            return null;
        }

        var changeFlag = line[158];
        if (changeFlag == 'D')
        {
            return null;
        }

        var successor = line.Substring(160, 8);
        var ibanRule = line.Length >= 174 ? line.Substring(168, 6) : null;

        return new BankRecord(
            Blz: line[..8],
            IsPaymentProvider: line[8] == '1',
            Name: line.Substring(9, 58).TrimEnd(),
            PostalCode: line.Substring(67, 5),
            City: line.Substring(72, 35).TrimEnd(),
            ShortName: line.Substring(107, 27).TrimEnd(),
            Bic: line.Substring(139, 11).TrimEnd(),
            CheckDigitMethod: line.Substring(150, 2),
            IsMarkedForDeletion: line[159] == '1',
            SuccessorBlz: successor == "00000000" ? null : successor,
            IbanRule: string.IsNullOrWhiteSpace(ibanRule) ? null : ibanRule);
    }
}
