using System.Net;

using Microsoft.AspNetCore.Mvc.Testing;

namespace IbanService.Api.Tests;

public class ScalarUiTests : IClassFixture<WebApplicationFactory<Program>>
{
    private readonly WebApplicationFactory<Program> _factory;

    public ScalarUiTests(WebApplicationFactory<Program> factory) => _factory = factory;

    [Fact]
    public async Task Scalar_ui_is_served_in_development()
    {
        // WebApplicationFactory hosts the app in the Development environment
        var response = await _factory.CreateClient().GetAsync("/scalar");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Contains("text/html", response.Content.Headers.ContentType?.ToString());
    }

    [Fact]
    public async Task Scalar_ui_is_not_mapped_in_production()
    {
        using var production = _factory.WithWebHostBuilder(builder => builder.UseSetting("environment", "Production"));

        var response = await production.CreateClient().GetAsync("/scalar");

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Fact]
    public async Task OpenApi_document_stays_available_in_production()
    {
        using var production = _factory.WithWebHostBuilder(builder => builder.UseSetting("environment", "Production"));

        var response = await production.CreateClient().GetAsync("/openapi/v1.json");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }
}
