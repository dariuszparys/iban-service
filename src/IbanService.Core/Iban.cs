using System.Diagnostics.CodeAnalysis;
using System.Globalization;

namespace IbanService.Core;

/// <summary>
/// A structurally valid IBAN, normalized to uppercase without spaces.
/// Structural validity does not imply a correct checksum; see <see cref="HasValidCheckDigits"/>.
/// </summary>
public readonly record struct Iban
{
    public required string Value { get; init; }
    public string CountryCode => Value[..2];
    public string CheckDigits => Value[2..4];
    public string Bban => Value[4..];

    /// <summary>
    /// Parses an IBAN string. Error messages mirror the Go goiban library so the
    /// HTTP API stays drop-in compatible. Countries without a registered length
    /// are accepted leniently (Go parity); known countries enforce exact length.
    /// </summary>
    public static bool TryParse(string? input, out Iban iban, [NotNullWhen(false)] out string? error)
    {
        iban = default;

        var normalized = input?.Replace(" ", "", StringComparison.Ordinal).ToUpperInvariant() ?? "";

        if (normalized.Length < 2 || !char.IsAsciiLetterUpper(normalized[0]) || !char.IsAsciiLetterUpper(normalized[1]))
        {
            error = "Invalid country code.";
            return false;
        }

        if (normalized.Length < 4 || !char.IsAsciiDigit(normalized[2]) || !char.IsAsciiDigit(normalized[3]))
        {
            error = "Invalid / no check digits found.";
            return false;
        }

        if (normalized.Length is < 5 or > 34)
        {
            error = "Invalid BBAN length.";
            return false;
        }

        var countryCode = normalized[..2];
        if (CountryRegistry.TryGet(countryCode, out var spec) && normalized.Length != spec.IbanLength)
        {
            error = string.Create(
                CultureInfo.InvariantCulture,
                $"IBAN length invalid. Expected length for {countryCode} is {spec.IbanLength}.");
            return false;
        }

        foreach (var ch in normalized.AsSpan(4))
        {
            if (!char.IsAsciiDigit(ch) && !char.IsAsciiLetterUpper(ch))
            {
                error = $"Invalid characters in BBAN: {ch}";
                return false;
            }
        }

        iban = new Iban { Value = normalized };
        error = null;
        return true;
    }

    public bool HasValidCheckDigits() => Mod97.HasValidCheckDigits(Value);
}
