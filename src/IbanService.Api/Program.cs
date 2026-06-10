using IbanService.Api.Endpoints;
using IbanService.Core.BankData;
using IbanService.Core.Calculation;
using IbanService.Core.Validation;

using Scalar.AspNetCore;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddCors();
builder.Services.AddOpenApi();

builder.Services.AddSingleton<IBankDataRepository>(_ =>
{
    var path = builder.Configuration["BankData:BlzFilePath"]
        ?? Path.Combine(AppContext.BaseDirectory, "data", "blz.txt");
    using var stream = File.OpenRead(path);
    return InMemoryBankDataRepository.LoadGermanData(stream);
});
builder.Services.AddSingleton(sp =>
    new IbanValidationService(sp.GetRequiredService<IBankDataRepository>()));
builder.Services.AddSingleton(sp =>
{
    var strict = string.Equals(builder.Configuration["IbanRules:Mode"], "Strict", StringComparison.OrdinalIgnoreCase);
    return new IbanCalculator(
        sp.GetRequiredService<IBankDataRepository>(),
        strict ? IbanRuleHandling.Strict : IbanRuleHandling.Lenient);
});

var app = builder.Build();

app.UseCors(policy => policy.AllowAnyOrigin().AllowAnyMethod().AllowAnyHeader());
app.MapOpenApi();

if (app.Environment.IsDevelopment())
{
    app.MapScalarApiReference(); // interactive API reference at /scalar
}

app.MapIbanEndpoints();

app.Run();

public partial class Program;
