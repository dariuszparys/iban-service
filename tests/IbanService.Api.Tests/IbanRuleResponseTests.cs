using System.Net;
using System.Text.Json;

using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.Configuration;

namespace IbanService.Api.Tests;

/// <summary>
/// Runs the API against the extended-format BLZ fixture (with field 14) to verify
/// the Bundesbank IBAN rule handling surfaces in calculate responses.
/// </summary>
public class IbanRuleResponseTests : IClassFixture<WebApplicationFactory<Program>>
{
    private readonly HttpClient _client;

    public IbanRuleResponseTests(WebApplicationFactory<Program> factory)
    {
        var fixturePath = Path.Combine(AppContext.BaseDirectory, "TestData", "blz_fixture.txt");
        _client = factory.WithWebHostBuilder(builder => builder.UseSetting("BankData:BlzFilePath", fixturePath))
            .CreateClient();
    }

    [Fact]
    public async Task Calculate_refuses_rule_0001_bank_codes()
    {
        var body = await GetJson("/calculate/DE/11111111/123456");

        Assert.False(body.GetProperty("valid").GetBoolean());
        Assert.Equal(
            "IBAN calculation is not allowed for bank code 11111111 (Bundesbank IBAN rule 0001).",
            body.GetProperty("message").GetString());
        Assert.Equal("000100", body.GetProperty("ibanRule").GetString());
    }

    [Fact]
    public async Task Calculate_flags_institution_specific_rules()
    {
        var body = await GetJson("/calculate/DE/22222222/123456");

        Assert.True(body.GetProperty("valid").GetBoolean());
        Assert.Equal("001300", body.GetProperty("ibanRule").GetString());
        Assert.True(body.GetProperty("requiresInstitutionSpecificRule").GetBoolean());
    }

    [Fact]
    public async Task Calculate_with_standard_rule_keeps_go_response_shape()
    {
        var response = await _client.GetAsync("/calculate/DE/33333333/123456");
        var raw = await response.Content.ReadAsStringAsync();

        // rule 0000 must not leak warning fields into the Go-compatible shape
        Assert.DoesNotContain("requiresInstitutionSpecificRule", raw, StringComparison.Ordinal);
    }

    private async Task<JsonElement> GetJson(string url)
    {
        var response = await _client.GetAsync(url);
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        using var doc = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        return doc.RootElement.Clone();
    }
}
