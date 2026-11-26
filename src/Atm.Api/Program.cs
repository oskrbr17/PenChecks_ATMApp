using Atm.Api;
using Atm.Api.Endpoints;
using Atm.Application;
using Atm.Domain;
using Atm.Infrastructure;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddSingleton(TimeProvider.System);
builder.Services.AddSingleton<IAccountRepository>(_ => new InMemoryAccountRepository(
[
    new Account("checking", "Checking", openingBalance: 1000m),
    new Account("savings", "Savings", openingBalance: 2500m)
]));
builder.Services.AddSingleton<IAtmService, AtmService>();

builder.Services.AddProblemDetails();
builder.Services.AddExceptionHandler<ApiExceptionHandler>();

var app = builder.Build();

app.UseExceptionHandler();
app.UseDefaultFiles();
app.UseStaticFiles();

app.MapAtmEndpoints();

app.Run();

// Exposed so WebApplicationFactory<Program> can host the app in integration tests.
public partial class Program;
