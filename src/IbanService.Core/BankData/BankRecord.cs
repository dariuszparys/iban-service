namespace IbanService.Core.BankData;

/// <summary>
/// One record of the Bundesbank Bankleitzahlendatei (Merkblatt, Stand 2022-12-20).
/// </summary>
/// <param name="IsPaymentProvider">Field 2: "1" = institution owns the bank code.</param>
/// <param name="CheckDigitMethod">Field 9: account-number check digit method (00–E4).</param>
/// <param name="IsMarkedForDeletion">Field 12: deletion announced for the next file.</param>
/// <param name="SuccessorBlz">Field 13: successor bank code, null when none.</param>
/// <param name="IbanRule">
/// Field 14 (extended file only): 6-char token, 4-digit rule + 2-digit version.
/// Null when the data set does not carry the field (the public download).
/// </param>
public sealed record BankRecord(
    string Blz,
    bool IsPaymentProvider,
    string Name,
    string PostalCode,
    string City,
    string ShortName,
    string Bic,
    string CheckDigitMethod,
    bool IsMarkedForDeletion,
    string? SuccessorBlz,
    string? IbanRule);
