using Dashboard.Application.Hubs;
using Dashboard.Application.Notifications;
using Dashboard.Application.Shared;
using Dashboard.Application.Shared.Notifications;
using Dashboard.Infrastructure;
using Dashboard.Infrastructure.Db;
using FastEndpoints;
using Serilog;

var builder = WebApplication.CreateBuilder(args);

var postgresConnectionString = builder.Configuration["ConnectionStrings:Postgres"];
var redisConnectionString = builder.Configuration["ConnectionStrings:Redis"]
    ?? throw new InvalidOperationException("ConnectionStrings__Redis not configured");

builder.Host.UseSerilog((context, services, configuration) => configuration
    .ReadFrom.Configuration(context.Configuration)
    .Enrich.FromLogContext()
    .WriteTo.Console());

builder.Services.AddFastEndpoints();
builder.Services.AddMemoryCache();
builder.Services.AddDashboardSharedServices();
builder.Services.AddRedis(redisConnectionString);

builder.Services.AddSignalR().AddStackExchangeRedis(redisConnectionString);
builder.Services.AddSingleton<IWorkflowRunBroadcaster, SignalRWorkflowRunBroadcaster>();

builder.Services.AddCors(options => options.AddDefaultPolicy(policy => policy
    .WithOrigins(builder.Configuration["FRONTEND_ORIGIN"] ?? "http://localhost:5173")
    .AllowAnyHeader()
    .AllowAnyMethod()
    .AllowCredentials()));

var healthChecks = builder.Services.AddHealthChecks().AddRedis(redisConnectionString, name: "redis");
if (postgresConnectionString is not null)
    healthChecks.AddNpgSql(postgresConnectionString, name: "postgres");

// No Jwt section configured yet (GitHub OAuth login, SPEC section 10, isn't wired up) — register the
// bare services so DI doesn't fail; every endpoint currently calls AllowAnonymous().
builder.Services.AddAuthentication();
builder.Services.AddAuthorization();

if (postgresConnectionString is not null)
    builder.Services.AddDbContextService(postgresConnectionString);

var app = builder.Build();

if (postgresConnectionString is not null)
    await MigrationRunner.ApplyAsync(postgresConnectionString);

app.UseCors();
app.UseAuthentication();
app.UseAuthorization();
app.UseFastEndpoints(c =>
{
    c.Endpoints.RoutePrefix = "api";
    c.Errors.UseProblemDetails();
});
app.MapHub<StatusHub>("/hub/status");

app.MapHealthChecks("/healthz", new()
{
    Predicate = _ => false, // liveness: process is up, no dependency checks
});
app.MapHealthChecks("/readyz"); // readiness: runs all registered checks (Postgres + Redis)

await app.RunAsync();
