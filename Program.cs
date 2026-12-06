using System.Text.Json.Serialization;
using Microsoft.EntityFrameworkCore;
using NarrpratyApi.Common;
using NarrpratyApi.Data;
using NarrpratyApi.Middleware;
using NarrpratyApi.Modules.Auth;
using NarrpratyApi.Modules.Finance;
using NarrpratyApi.Modules.Maintenance;
using NarrpratyApi.Modules.Notifications;
using NarrpratyApi.Modules.Property;
using NarrpratyApi.Modules.User;
using Scalar.AspNetCore;

var builder = WebApplication.CreateBuilder(args);

// Structured logging with scopes (CorrelationId, TraceId, ClientIp, Method, Path)
builder.Logging.ClearProviders();
if (builder.Environment.IsDevelopment())
{
    builder.Logging.AddSimpleConsole(options =>
    {
        options.IncludeScopes = true;
        options.TimestampFormat = "yyyy-MM-dd HH:mm:ss.fff zzz ";
        options.SingleLine = false;
    });
}
else
{
    builder.Logging.AddJsonConsole(options =>
    {
        options.IncludeScopes = true;
        options.TimestampFormat = "O";
    });
}

builder.Services.ConfigureHttpJsonOptions(options =>
{
    options.SerializerOptions.Converters.Add(new JsonStringEnumConverter());
});

builder.Services.AddOpenApi();
builder.Services.AddProblemDetails();
builder.Services.AddAppRateLimiting();

var connectionString = builder.Configuration.GetConnectionString("DefaultConnection")
    ?? "Host=localhost;Port=5432;Database=narrpraty;Username=postgres;Password=postgres";

builder.Services.AddDbContext<AppDbContext>(options =>
    options.UseNpgsql(connectionString));

builder.Services.AddAuthModule(builder.Configuration);
builder.Services.AddUserModule();
builder.Services.AddPropertyModule();
builder.Services.AddFinanceModule();
builder.Services.AddNotificationModule();
builder.Services.AddMaintenanceModule();

var app = builder.Build();

app.UseMiddleware<CorrelationIdMiddleware>();
app.UseExceptionHandler();

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
    app.MapScalarApiReference();
}

app.UseHttpsRedirection();
app.UseRateLimiter();
app.UseAuthentication();
app.UseAuthorization();

app.MapAuthModule();
app.MapUserModule();
app.MapPropertyModule();
app.MapFinanceModule();
app.MapNotificationModule();
app.MapMaintenanceModule();

app.Run();
