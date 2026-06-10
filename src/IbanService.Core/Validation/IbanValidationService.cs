using System.Globalization;

using IbanService.Core.BankData;

namespace IbanService.Core.Validation;

public sealed record BankInfo(string BankCode, string Name, string? Zip, string? City, string? Bic);

public sealed record ValidationOutcome
{
    public required bool Valid { get; init; }
    public required List<string> Messages { get; init; }
    public required string Iban { get; init; }
    public BankInfo? BankData { get; init; }
    public Dictionary<string, bool> CheckResults { get; init; } = [];
}

/// <summary>
/// Full validation pipeline: parse → mod-97 checksum → optional bank-code
/// validation and BIC lookup. Message texts mirror the Go goiban library.
/// </summary>
public sealed class IbanValidationService(IBankDataRepository? bankData = null)
{
    public ValidationOutcome Validate(string input, bool validateBankCode = false, bool getBic = false)
    {
        if (!Iban.TryParse(input, out var iban, out var parseError))
        {
            return new ValidationOutcome
            {
                Valid = false,
                Messages = [$"Cannot parse as IBAN: {parseError}"],
                Iban = input,
            };
        }

        var valid = iban.HasValidCheckDigits();
        var messages = new List<string>();
        if (!valid)
        {
            messages.Add("Validation failed.");
        }

        var checkResults = new Dictionary<string, bool>();
        BankInfo? bankInfo = null;

        if (validateBankCode)
        {
            valid = ValidateBankCode(iban, messages, checkResults, valid);
        }

        if (getBic)
        {
            bankInfo = LookUpBic(iban, messages);
        }

        return new ValidationOutcome
        {
            Valid = valid,
            Messages = messages,
            Iban = iban.Value,
            BankData = bankInfo,
            CheckResults = checkResults,
        };
    }

    private bool ValidateBankCode(Iban iban, List<string> messages, Dictionary<string, bool> checkResults, bool valid)
    {
        if (!TryGetBankCode(iban, out var bankCode))
        {
            checkResults["bankCode"] = false;
            messages.Add("Cannot validate bank code length. No information available.");
            return valid;
        }

        if (bankCode.Length == 0)
        {
            checkResults["bankCode"] = false;
            messages.Add(string.Create(
                CultureInfo.InvariantCulture,
                $"Bank code validation impossible; Invalid bank code length for country '{iban.CountryCode}'"));
            return false;
        }

        if (bankData?.Find(iban.CountryCode, bankCode) is null)
        {
            checkResults["bankCode"] = false;
            messages.Add($"Invalid bank code: {bankCode}");
            return false;
        }

        checkResults["bankCode"] = true;
        messages.Add($"Bank code valid: {bankCode}");
        return valid;
    }

    private BankInfo? LookUpBic(Iban iban, List<string> messages)
    {
        if (!TryGetBankCode(iban, out var bankCode))
        {
            messages.Add("Cannot get BIC. No information available.");
            return null;
        }

        if (bankCode.Length == 0)
        {
            messages.Add($"Cannot get BIC for BBAN {iban.Bban}");
            return null;
        }

        if (bankData?.Find(iban.CountryCode, bankCode) is not { } record)
        {
            messages.Add($"No BIC found for bank code: {bankCode}");
            return null;
        }

        // Bundesbank IBAN rule 0013: Commerzbank bank codes (xxx400xx) use the
        // SEPA head-office BIC instead of the per-branch BIC from the BLZ file
        var bic = iban.CountryCode == "DE" && bankCode.AsSpan(3, 3) is "400"
            ? "COBADEFFXXX"
            : record.Bic;

        return new BankInfo(
            BankCode: record.Blz,
            Name: record.Name,
            Zip: record.PostalCode,
            City: record.City,
            Bic: bic);
    }

    /// <summary>
    /// Resolves the bank code prefix of the BBAN. False when the service has no
    /// bank-code information for the country (unknown length or no data set);
    /// empty string when the BBAN is shorter than the expected bank code.
    /// </summary>
    private bool TryGetBankCode(Iban iban, out string bankCode)
    {
        bankCode = "";

        if (!CountryRegistry.TryGet(iban.CountryCode, out var spec)
            || spec.BankCodeLength == 0
            || bankData?.HasDataFor(iban.CountryCode) is not true)
        {
            return false;
        }

        if (iban.Bban.Length >= spec.BankCodeLength)
        {
            bankCode = iban.Bban[..spec.BankCodeLength];
        }

        return true;
    }
}
