using System.Net;
using System.Text.Json;

using Microsoft.AspNetCore.Mvc.Testing;

namespace IbanService.Api.Tests;

public class ApiContractTests : IClassFixture<WebApplicationFactory<Program>>
{
    private readonly HttpClient _client;

    public ApiContractTests(WebApplicationFactory<Program> factory) =>
        _client = factory.CreateClient();

    [Fact]
    public async Task Validate_returns_go_compatible_json_for_valid_iban()
    {
        var response = await _client.GetAsync("/validate/DE89370400440532013000");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal("application/json; charset=utf-8", response.Content.Headers.ContentType?.ToString());
        Assert.Equal(
            """{"valid":true,"messages":[],"iban":"DE89370400440532013000","bankData":{"bankCode":"","name":""},"checkResults":{}}""",
            await response.Content.ReadAsStringAsync());
    }

    [Fact]
    public async Task Validate_reports_failed_checksum()
    {
        var body = await GetJson("/validate/DE89370400440532013001");

        Assert.False(body.GetProperty("valid").GetBoolean());
        Assert.Equal("Validation failed.", body.GetProperty("messages")[0].GetString());
    }

    [Fact]
    public async Task Validate_reports_unparseable_iban()
    {
        var body = await GetJson("/validate/IT96R0123456789");

        Assert.False(body.GetProperty("valid").GetBoolean());
        Assert.Equal(
            "Cannot parse as IBAN: IBAN length invalid. Expected length for IT is 27.",
            body.GetProperty("messages")[0].GetString());
    }

    [Fact]
    public async Task Validate_with_bic_lookup_returns_bank_data_from_bundesbank_file()
    {
        var calculated = await GetJson("/calculate/DE/10010010/987654321");
        var iban = calculated.GetProperty("iban").GetString();

        var body = await GetJson($"/validate/{iban}?getBIC=true&validateBankCode=1");

        Assert.True(body.GetProperty("valid").GetBoolean());
        Assert.True(body.GetProperty("checkResults").GetProperty("bankCode").GetBoolean());
        var bankData = body.GetProperty("bankData");
        Assert.Equal("10010010", bankData.GetProperty("bankCode").GetString());
        Assert.Equal("PBNKDEFFXXX", bankData.GetProperty("bic").GetString());
        Assert.Contains("Bank code valid: 10010010", body.GetProperty("messages").EnumerateArray().Select(m => m.GetString()));
    }

    [Fact]
    public async Task Calculate_returns_exact_go_success_shape()
    {
        var response = await _client.GetAsync("/calculate/DE/37040044/532013000");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal(
            """{"valid":true,"iban":"DE89370400440532013000"}""",
            await response.Content.ReadAsStringAsync());
    }

    [Fact]
    public async Task Calculate_is_case_insensitive_for_country_codes()
    {
        var body = await GetJson("/calculate/be/539/007547034");

        Assert.True(body.GetProperty("valid").GetBoolean());
        Assert.Equal("BE68539007547034", body.GetProperty("iban").GetString());
    }

    [Fact]
    public async Task Calculate_returns_exact_go_error_shape()
    {
        var response = await _client.GetAsync("/calculate/12/37040044/532013000");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal(
            """{"valid":false,"message":"Invalid country code."}""",
            await response.Content.ReadAsStringAsync());
    }

    [Fact]
    public async Task CalculateV2_validates_and_enriches_the_calculated_iban()
    {
        var body = await GetJson("/v2/calculate/DE/10010010/987654321?getBIC=true");

        Assert.True(body.GetProperty("valid").GetBoolean());
        Assert.Equal("PBNKDEFFXXX", body.GetProperty("bankData").GetProperty("bic").GetString());
        Assert.StartsWith("DE", body.GetProperty("iban").GetString(), StringComparison.Ordinal);
    }

    [Fact]
    public async Task Countries_returns_name_to_code_map()
    {
        var body = await GetJson("/countries");

        Assert.Equal("DE", body.GetProperty("Germany").GetString());
        Assert.True(body.EnumerateObject().Count() > 50);
    }

    [Fact]
    public async Task Cors_allows_any_origin()
    {
        var request = new HttpRequestMessage(HttpMethod.Get, "/validate/DE89370400440532013000");
        request.Headers.Add("Origin", "https://example.com");

        var response = await _client.SendAsync(request);

        Assert.Equal("*", response.Headers.GetValues("Access-Control-Allow-Origin").Single());
    }

    [Fact]
    public async Task OpenApi_document_is_served()
    {
        var response = await _client.GetAsync("/openapi/v1.json");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }

    private async Task<JsonElement> GetJson(string url)
    {
        var response = await _client.GetAsync(url);
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        using var doc = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        return doc.RootElement.Clone();
    }
}
