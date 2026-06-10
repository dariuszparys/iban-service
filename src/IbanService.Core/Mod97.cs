using System.Globalization;

namespace IbanService.Core;

/// <summary>
/// ISO 7064 mod-97-10 check digit scheme as used by ISO 13616 (IBAN).
/// Streams the remainder digit-by-digit, so no big-integer allocation is needed.
/// </summary>
public static class Mod97
{
    /// <summary>
    /// Validates the check digits of a normalized (uppercase, no spaces) IBAN by
    /// rearranging it (BBAN + country code + check digits) and testing remainder == 1.
    /// </summary>
    public static bool HasValidCheckDigits(ReadOnlySpan<char> iban)
    {
        if (iban.Length < 5)
        {
            return false;
        }

        var remainder = 0;
        return TryAccumulate(iban[4..], ref remainder)
            && TryAccumulate(iban[..4], ref remainder)
            && remainder == 1;
    }

    /// <summary>
    /// Computes the two check digits for a country code + BBAN pair
    /// (remainder of BBAN + country code + "00", subtracted from 98).
    /// </summary>
    public static string ComputeCheckDigits(ReadOnlySpan<char> countryCode, ReadOnlySpan<char> bban)
    {
        var remainder = 0;
        if (!TryAccumulate(bban, ref remainder)
            || !TryAccumulate(countryCode, ref remainder)
            || !TryAccumulate("00", ref remainder))
        {
            throw new ArgumentException("Input contains characters outside A-Z and 0-9.");
        }

        return (98 - remainder).ToString("D2", CultureInfo.InvariantCulture);
    }

    private static bool TryAccumulate(ReadOnlySpan<char> chars, ref int remainder)
    {
        foreach (var ch in chars)
        {
            if (char.IsAsciiDigit(ch))
            {
                remainder = (remainder * 10 + (ch - '0')) % 97;
            }
            else if (char.IsAsciiLetterUpper(ch))
            {
                // letters expand to two digits: A=10 .. Z=35
                remainder = (remainder * 100 + (ch - 'A' + 10)) % 97;
            }
            else
            {
                return false;
            }
        }

        return true;
    }
}
