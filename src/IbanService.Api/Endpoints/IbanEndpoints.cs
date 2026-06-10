using IbanService.Api.Contracts;
using IbanService.Core;
using IbanService.Core.Calculation;
using IbanService.Core.Validation;

namespace IbanService.Api.Endpoints;

internal static class IbanEndpoints
{
    public static void MapIbanEndpoints(this WebApplication app)
    {
        app.MapGet("/healthz", () => Results.Ok());

        app.MapGet("/validate/{iban}", (string iban, HttpRequest request, IbanValidationService validator) =>
        {
            var outcome = validator.Validate(
                iban,
                validateBankCode: IsEnabled(request, "validateBankCode", defaultValue: false),
                getBic: IsEnabled(request, "getBIC", defaultValue: false));

            return Results.Json(ToResponse(outcome), ApiJsonContextIndented.Default.ValidationResponse);
        });

        app.MapGet("/calculate/{countryCode}/{bankCode}/{accountNumber}", (
            string countryCode, string bankCode, string accountNumber, IbanCalculator calculator) =>
        {
            var result = calculator.Calculate(countryCode, bankCode, accountNumber);
            return Results.Json(ToResponse(result), ApiJsonContext.Default.CalculationResponse);
        });

        app.MapGet("/v2/calculate/{countryCode}/{bankCode}/{accountNumber}", (
            string countryCode, string bankCode, string accountNumber, HttpRequest request,
            IbanCalculator calculator, IbanValidationService validator) =>
        {
            var result = calculator.Calculate(countryCode, bankCode, accountNumber);
            if (!result.Valid || result.Iban is null)
            {
                return Results.Json(ToResponse(result), ApiJsonContext.Default.CalculationResponse);
            }

            // Go parity: v2 enriches by default; explicit query flags still win
            var outcome = validator.Validate(
                result.Iban,
                validateBankCode: IsEnabled(request, "validateBankCode", defaultValue: true),
                getBic: IsEnabled(request, "getBIC", defaultValue: true));

            return Results.Json(
                ToResponse(outcome) with
                {
                    IbanRule = result.IbanRule,
                    RequiresInstitutionSpecificRule = result.RequiresInstitutionSpecificRule ? true : null,
                },
                ApiJsonContextIndented.Default.ValidationResponse);
        });

        app.MapGet("/countries", () =>
            Results.Json(CountryRegistry.CountryNameToCode, ApiJsonContext.Default.IReadOnlyDictionaryStringString));
    }

    private static bool IsEnabled(HttpRequest request, string parameter, bool defaultValue) =>
        request.Query.TryGetValue(parameter, out var value)
            ? value == "true" || value == "1"
            : defaultValue;

    private static ValidationResponse ToResponse(ValidationOutcome outcome) => new()
    {
        Valid = outcome.Valid,
        Messages = outcome.Messages,
        Iban = outcome.Iban,
        BankData = outcome.BankData is { } bank
            ? new BankDataDto
            {
                BankCode = bank.BankCode,
                Name = bank.Name,
                Zip = NullIfEmpty(bank.Zip),
                City = NullIfEmpty(bank.City),
                Bic = NullIfEmpty(bank.Bic),
            }
            : new BankDataDto { BankCode = "", Name = "" },
        CheckResults = outcome.CheckResults,
    };

    private static CalculationResponse ToResponse(CalculationResult result) => new()
    {
        Valid = result.Valid,
        Iban = result.Iban,
        Message = result.Message,
        IbanRule = result.IbanRule,
        RequiresInstitutionSpecificRule = result.RequiresInstitutionSpecificRule ? true : null,
    };

    private static string? NullIfEmpty(string? value) => string.IsNullOrEmpty(value) ? null : value;
}
