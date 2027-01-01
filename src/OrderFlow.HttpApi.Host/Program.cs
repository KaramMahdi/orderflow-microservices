using Catalog.Infrastructure;
using Hangfire.Server;
using Identity.Infrastructure;
using OrderFlow.Application;
using OrderFlow.EntityFrameworkCore;
using OrderFlow.HttpApi.Controllers;
using OrderFlow.HttpApi.Host.BackgroundJobs;
using OrderFlow.HttpApi.Host.HealthChecks;
using Payments.Infrastructure;
using Shared.AspNetCore.Authentication;
using Shared.AspNetCore.BackgroundJobs;
using Shared.AspNetCore.Constants;
using Shared.AspNetCore.Context;
using Shared.AspNetCore.Cors;
using Shared.AspNetCore.ErrorHandling;
using Shared.AspNetCore.Logging;
using Shared.AspNetCore.OpenApi;
using Shared.AspNetCore.RateLimiting;
using Shared.Infrastructure;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddSharedLogging(builder.Configuration);
builder.Services.AddRequestContext();
builder.Services.AddSharedErrorHandling(builder.Configuration);
builder.Services.AddSharedCors(builder.Configuration);
builder.Services.AddOrderFlowAuthentication(builder.Configuration);
builder.Services.AddSharedRateLimiting(builder.Configuration);
builder.Services.AddSharedSwagger(builder.Configuration);
builder.Services.AddOpenApi(options => options.AddSharedTransformers());
builder.Services.AddSharedBackgroundJobs(builder.Configuration);
builder.Services.AddSingleton<IBackgroundProcess, RecurringJobSchedule>();

builder.Services.AddOrderFlowApplicationOptions(builder.Configuration);
builder.Services.AddOrderFlowApplicationServices();
builder.Services.AddOrderFlowEntityFrameworkCore();
builder.Services.AddCatalogInfrastructure(builder.Configuration);
builder.Services.AddIdentityInfrastructure(builder.Configuration);
builder.Services.AddPaymentsInfrastructure(builder.Configuration);
builder.Services.AddSharedFileStorage(builder.Configuration);

// The actions keep their Async suffix, so nameof finds them when an action builds the address of a new record.
builder.Services.AddControllers(options => options.SuppressAsyncSuffixInActionNames = false)
    .AddApplicationPart(typeof(OrdersController).Assembly);
builder.Services.AddHealthChecks().AddCheck<SqlServerHealthCheck>(SqlServerHealthCheck.Name);

var app = builder.Build();

// The port of the Hangfire dashboard has the dashboard and nothing else (ADR-0009).
app.UseSharedJobDashboard();

// The order matters: the context names the language and the correlation id of an error, the request log sees the status
// after the error handling, the website can read an error too, a preflight needs no token, and the limiter counts per user.
app.UseRequestContext();
app.UseSharedRequestLogging();
app.UseSharedCors();
app.UseSharedErrorHandling();
app.UseSharedSwagger();
app.UseAuthentication();
app.UseAuthorization();
app.UseRateLimiter();

app.MapHealthChecks(EndpointPaths.Health).AllowAnonymous();
app.MapControllers();

await app.RunAsync();
