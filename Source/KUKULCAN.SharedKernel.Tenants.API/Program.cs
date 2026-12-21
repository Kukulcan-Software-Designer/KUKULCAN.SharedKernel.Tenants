var builder = WebApplication.CreateBuilder(args);

builder.Services.AddOpenApi();

var app = builder.Build();

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
}

app.MapGet("/health/live", () => Results.Ok(new
{
    service = "KUKULCAN.SharedKernel.Tenants",
    status = "Healthy"
}));

await app.RunAsync();

/// <summary>
/// Exposes the entry point to integration-test hosts.
/// </summary>
public partial class Program;
