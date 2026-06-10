using System.Text.Json.Serialization;

namespace IbanService.Api.Contracts;

/// <summary>
/// Response shapes are drop-in compatible with the Go goiban-service JSON contract.
/// The IBAN-rule fields are additive and omitted unless Bundesbank rule data is present.
/// </summary>
public sealed record ValidationResponse
{
    public required bool Valid { get; init; }
    public required IReadOnlyList<string> Messages { get; init; }
    public required string Iban { get; init; }
    public required BankDataDto BankData { get; init; }
    public required IReadOnlyDictionary<string, bool> CheckResults { get; init; }
    public string? IbanRule { get; init; }
    public bool? RequiresInstitutionSpecificRule { get; init; }
}

public sealed record BankDataDto
{
    public required string BankCode { get; init; }
    public required string Name { get; init; }
    public string? Zip { get; init; }
    public string? City { get; init; }
    public string? Bic { get; init; }
}

public sealed record CalculationResponse
{
    public required bool Valid { get; init; }
    public string? Iban { get; init; }
    public string? Message { get; init; }
    public string? IbanRule { get; init; }
    public bool? RequiresInstitutionSpecificRule { get; init; }
}

[JsonSourceGenerationOptions(
    PropertyNamingPolicy = JsonKnownNamingPolicy.CamelCase,
    DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull)]
[JsonSerializable(typeof(ValidationResponse))]
[JsonSerializable(typeof(CalculationResponse))]
[JsonSerializable(typeof(IReadOnlyDictionary<string, string>))]
public sealed partial class ApiJsonContext : JsonSerializerContext;

/// <summary>
/// Validation responses are pretty-printed for parity with the Go service,
/// which serializes them via json.MarshalIndent(..., "  ").
/// </summary>
[JsonSourceGenerationOptions(
    PropertyNamingPolicy = JsonKnownNamingPolicy.CamelCase,
    DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull,
    WriteIndented = true,
    NewLine = "\n")]
[JsonSerializable(typeof(ValidationResponse))]
public sealed partial class ApiJsonContextIndented : JsonSerializerContext;
