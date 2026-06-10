using System.Globalization;

using IbanService.Core.BankData;

namespace IbanService.Core.Calculation;

public enum IbanRuleHandling
{
    /// <summary>Calculate with the standard algorithm and flag institution-specific rules.</summary>
    Lenient,

    /// <summary>Refuse calculation when a Bundesbank IBAN rule ≥ 0002 applies.</summary>
    Strict,
}

public sealed record CalculationResult
{
    public required bool Valid { get; init; }
    public string? Iban { get; init; }
    public string? Message { get; init; }

    /// <summary>Bundesbank IBAN rule token (field 14) of the bank code, when known.</summary>
    public string? IbanRule { get; init; }

    /// <summary>
    /// True when the bank code carries a Bundesbank IBAN rule ≥ 0002: the returned
    /// IBAN was computed with the standard algorithm, but the institution defines
    /// its own mapping, so the result may differ from the bank's official IBAN.
    /// </summary>
    public bool RequiresInstitutionSpecificRule { get; init; }
}

/// <summary>
/// Computes IBANs from country code, bank code, and account number, applying the
/// Bundesbank IBAN rules (field 14 of the Bankleitzahlendatei) for German bank codes
/// when bank data is available: rule 0000 = standard algorithm, rule 0001 = calculation
/// forbidden, rules ≥ 0002 = institution-specific (flagged or refused per <see cref="IbanRuleHandling"/>).
/// </summary>
public sealed class IbanCalculator(
    IBankDataRepository? bankData = null,
    IbanRuleHandling ruleHandling = IbanRuleHandling.Lenient)
{
    public CalculationResult Calculate(string countryCode, string bankCode, string accountNumber)
    {
        var cc = countryCode.ToUpperInvariant();
        if (cc.Length != 2 || !char.IsAsciiLetterUpper(cc[0]) || !char.IsAsciiLetterUpper(cc[1]))
        {
            return new CalculationResult { Valid = false, Message = "Invalid country code." };
        }

        CountryRegistry.TryGet(cc, out var spec);

        bankCode = Pad(bankCode, spec?.BankCodeLength ?? 0).ToUpperInvariant();
        accountNumber = Pad(accountNumber, (spec?.IbanLength ?? 0) - 4 - bankCode.Length).ToUpperInvariant();

        var ruleToken = cc == "DE" ? bankData?.Find("DE", bankCode)?.IbanRule : null;
        if (ruleToken is not null && TryRefuseByRule(bankCode, ruleToken, out var refusal))
        {
            return refusal;
        }

        var requiresInstitutionSpecificRule = ruleToken is not null && RuleNumber(ruleToken) >= 2;

        var bban = bankCode + accountNumber;
        if (spec is not null && bban.Length + 4 != spec.IbanLength)
        {
            return new CalculationResult
            {
                Valid = false,
                Message = "Invalid IBAN length. Check your country, bank code and account number for additional digits.",
                IbanRule = ruleToken,
            };
        }

        string checkDigits;
        try
        {
            checkDigits = Mod97.ComputeCheckDigits(cc, bban);
        }
        catch (ArgumentException)
        {
            return new CalculationResult
            {
                Valid = false,
                Message = "Could not generate check digits.",
                IbanRule = ruleToken,
            };
        }

        var candidate = $"{cc}{checkDigits}{bban}";
        if (!Iban.TryParse(candidate, out var iban, out var error))
        {
            return new CalculationResult { Valid = false, Message = error, IbanRule = ruleToken };
        }

        return new CalculationResult
        {
            Valid = true,
            Iban = iban.Value,
            IbanRule = ruleToken,
            RequiresInstitutionSpecificRule = requiresInstitutionSpecificRule,
        };
    }

    private bool TryRefuseByRule(string bankCode, string ruleToken, out CalculationResult refusal)
    {
        refusal = null!;
        var ruleNumber = RuleNumber(ruleToken);

        if (ruleNumber == 1)
        {
            refusal = new CalculationResult
            {
                Valid = false,
                Message = string.Create(
                    CultureInfo.InvariantCulture,
                    $"IBAN calculation is not allowed for bank code {bankCode} (Bundesbank IBAN rule 0001)."),
                IbanRule = ruleToken,
            };
            return true;
        }

        if (ruleNumber >= 2 && ruleHandling == IbanRuleHandling.Strict)
        {
            refusal = new CalculationResult
            {
                Valid = false,
                Message = string.Create(
                    CultureInfo.InvariantCulture,
                    $"Bank code {bankCode} uses Bundesbank IBAN rule {ruleToken[..4]}, which requires an institution-specific calculation."),
                IbanRule = ruleToken,
                RequiresInstitutionSpecificRule = true,
            };
            return true;
        }

        return false;
    }

    private static int RuleNumber(string ruleToken) =>
        int.TryParse(ruleToken.AsSpan(0, 4), NumberStyles.None, CultureInfo.InvariantCulture, out var n) ? n : -1;

    private static string Pad(string value, int targetLength) =>
        targetLength > value.Length ? value.PadLeft(targetLength, '0') : value;
}
