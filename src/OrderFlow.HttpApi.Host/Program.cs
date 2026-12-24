using OrderFlow.Application;
using OrderFlow.HttpApi.Host.HealthChecks;
using Shared.AspNetCore.Constants;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddHealthChecks()
    .AddCheck<SqlServerHealthCheck>(SqlServerHealthCheck.Name);

// The options stop a wrong configuration at startup. The services of the layer are registered in Milestone 8,
// with the repositories and the request context they need.
builder.Services.AddOrderFlowApplicationOptions(builder.Configuration);

var app = builder.Build();

app.MapHealthChecks(EndpointPaths.Health);

await app.RunAsync();
