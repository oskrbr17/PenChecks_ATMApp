using Atm.Api;
using Atm.Api.Endpoints;
using Atm.Application;
using Atm.Infrastructure;

var builder = WebApplication.CreateBuilder(args);

// Storage provider and seed accounts are configuration, not code (see appsettings.json, section Atm:Storage).
var storage = builder.Configuration.GetSection("Atm:Storage").Get<StorageOptions>() ?? new StorageOptions();

builder.Services.AddSingleton(TimeProvider.System);
builder.Services.AddAtmInfrastructure(storage);
builder.Services.AddSingleton<OperationGate>();
builder.Services.AddScoped<IAtmService, AtmService>();

builder.Services.AddProblemDetails();
builder.Services.AddExceptionHandler<ApiExceptionHandler>();
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();
builder.Services.AddHealthChecks();

var app = builder.Build();

await app.Services.InitializeAtmStorageAsync();

app.UseExceptionHandler();

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

app.UseDefaultFiles();
app.UseStaticFiles();

app.MapHealthChecks("/health");
app.MapAtmEndpoints();

app.Run();

// Exposed so WebApplicationFactory<Program> can host the app in integration tests.
public partial class Program;
