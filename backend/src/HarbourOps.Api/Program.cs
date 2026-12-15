using System.Text.Json.Serialization;
using System.Threading.RateLimiting;
using HarbourOps.Api.Auth;
using HarbourOps.Api.Controllers;
using HarbourOps.Api.Data;
using HarbourOps.Api.Services;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.HttpOverrides;
using Microsoft.EntityFrameworkCore;

// Helper command: `dotnet HarbourOps.Api.dll hash-password` reads a password from stdin and
// prints the hash to put in ADMIN_PASSWORD_HASH. The password itself is never stored anywhere.
if (args is ["hash-password", ..])
{
    Console.Error.Write("Password: ");
    // TrimEnd('\r') so a password pasted from Windows doesn't silently end with a hidden character.
    var password = (Console.ReadLine() ?? "").TrimEnd('\r');
    if (password.Length < 12)
    {
        Console.Error.WriteLine("Use at least 12 characters.");
        return 1;
    }
    Console.WriteLine(AdminAuthenticator.HashPassword(password));
    return 0;
}

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddControllers()
    .AddJsonOptions(o => o.JsonSerializerOptions.Converters.Add(new JsonStringEnumConverter()));
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();
builder.Services.AddProblemDetails();
builder.Services.AddHealthChecks();

builder.Services.AddDbContext<HarbourDbContext>(o =>
    o.UseNpgsql(builder.Configuration.GetConnectionString("Default")));
builder.Services.AddSingleton(TimeProvider.System);
builder.Services.AddScoped<IMaintenanceService, MaintenanceService>();

builder.Services.AddCors(o => o.AddDefaultPolicy(p =>
    p.WithOrigins(builder.Configuration.GetSection("Cors:Origins").Get<string[]>() ?? ["http://localhost:5173"])
     .AllowAnyHeader().AllowAnyMethod()));

// --- Security ---------------------------------------------------------------

// The API sits behind Caddy (and, on a server that already runs nginx, nginx in front of Caddy).
// Trust X-Forwarded-* headers from those proxies so the app sees the real visitor IP (for rate
// limiting and logs) and knows the request was HTTPS (for Secure cookies). Only private and
// loopback addresses count as proxies: the header is read from right to left and stops at the
// first public address, which is the visitor. Anything a visitor writes into the header
// themselves sits further left and is ignored.
builder.Services.Configure<ForwardedHeadersOptions>(o =>
{
    o.ForwardedHeaders = ForwardedHeaders.XForwardedFor | ForwardedHeaders.XForwardedProto;
    o.ForwardLimit = null;
    o.KnownNetworks.Clear();
    o.KnownProxies.Clear();
    foreach (var cidr in new[] { "10.0.0.0/8", "172.16.0.0/12", "192.168.0.0/16", "127.0.0.0/8", "::1/128", "fc00::/7" })
    {
        var parts = cidr.Split('/');
        o.KnownNetworks.Add(new Microsoft.AspNetCore.HttpOverrides.IPNetwork(System.Net.IPAddress.Parse(parts[0]), int.Parse(parts[1])));
    }
});

// Login state lives in an encrypted cookie that JavaScript cannot read (HttpOnly), that is
// only sent over HTTPS when the site uses HTTPS, and that the browser never sends from other
// sites (SameSite=Strict), which blocks cross-site request forgery.
builder.Services.Configure<AdminOptions>(builder.Configuration.GetSection("Admin"));
builder.Services.AddSingleton<IAdminAuthenticator, AdminAuthenticator>();
builder.Services.AddAuthentication(CookieAuthenticationDefaults.AuthenticationScheme)
    .AddCookie(o =>
    {
        o.Cookie.Name = "harbour_auth";
        o.Cookie.HttpOnly = true;
        o.Cookie.SameSite = SameSiteMode.Strict;
        o.Cookie.SecurePolicy = CookieSecurePolicy.SameAsRequest;
        o.ExpireTimeSpan = TimeSpan.FromHours(8);
        o.SlidingExpiration = true;
        // An API answers 401/403 instead of redirecting to a login page.
        o.Events.OnRedirectToLogin = ctx => { ctx.Response.StatusCode = StatusCodes.Status401Unauthorized; return Task.CompletedTask; };
        o.Events.OnRedirectToAccessDenied = ctx => { ctx.Response.StatusCode = StatusCodes.Status403Forbidden; return Task.CompletedTask; };
    });

// Deny by default: every endpoint requires the Admin role unless it is marked [AllowAnonymous].
// A new endpoint someone forgets to protect is locked, not open.
builder.Services.AddAuthorizationBuilder()
    .SetFallbackPolicy(new AuthorizationPolicyBuilder().RequireRole(AuthController.AdminRole).Build());

// Keys that encrypt the login cookie. Stored on a volume so logins survive container restarts.
var keysPath = builder.Configuration["DataProtection:KeysPath"];
if (!string.IsNullOrEmpty(keysPath))
    builder.Services.AddDataProtection().SetApplicationName("HarbourOps").PersistKeysToFileSystem(new DirectoryInfo(keysPath));

// Rate limits per client IP: a few login attempts per minute, and a generous cap on everything
// else so a single client can't flood the API.
var loginPerMinute = builder.Configuration.GetValue("RateLimits:LoginPerMinute", 5);
var requestsPerMinute = builder.Configuration.GetValue("RateLimits:RequestsPerMinute", 300);
static string ClientIp(HttpContext ctx) => ctx.Connection.RemoteIpAddress?.ToString() ?? "unknown";
builder.Services.AddRateLimiter(o =>
{
    o.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
    o.AddPolicy("login", ctx => RateLimitPartition.GetFixedWindowLimiter(ClientIp(ctx), _ =>
        new FixedWindowRateLimiterOptions { PermitLimit = loginPerMinute, Window = TimeSpan.FromMinutes(1) }));
    o.GlobalLimiter = PartitionedRateLimiter.Create<HttpContext, string>(ctx => RateLimitPartition.GetFixedWindowLimiter(ClientIp(ctx), _ =>
        new FixedWindowRateLimiterOptions { PermitLimit = requestsPerMinute, Window = TimeSpan.FromMinutes(1) }));
});

var app = builder.Build();

app.UseForwardedHeaders();

// Map domain errors to RFC 7807 problem responses. Unexpected errors never return details
// (stack traces, SQL) to the client; they are only logged.
app.UseExceptionHandler(errorApp => errorApp.Run(async ctx =>
{
    var ex = ctx.Features.Get<IExceptionHandlerFeature>()?.Error;
    var (status, title) = ex switch
    {
        DomainException => (StatusCodes.Status400BadRequest, "Validation failed"),
        NotFoundException => (StatusCodes.Status404NotFound, "Not found"),
        _ => (StatusCodes.Status500InternalServerError, "Unexpected error")
    };
    ctx.Response.StatusCode = status;
    await Results.Problem(title: title, detail: status == 500 ? null : ex?.Message, statusCode: status)
        .ExecuteAsync(ctx);
}));

// Swagger documents every endpoint, which helps attackers as much as developers:
// only serve it in Development.
if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

app.UseRouting();
app.UseRateLimiter();
app.UseCors();
app.UseAuthentication();
app.UseAuthorization();
app.MapControllers();
app.MapHealthChecks("/health").AllowAnonymous();

if (!app.Services.GetRequiredService<IAdminAuthenticator>().IsConfigured)
    app.Logger.LogWarning("No admin account configured (Admin:Username / Admin:PasswordHash). The app is read-only until one is set.");

using (var scope = app.Services.CreateScope())
{
    var db = scope.ServiceProvider.GetRequiredService<HarbourDbContext>();
    if (db.Database.IsRelational()) db.Database.Migrate();
    SeedData.Ensure(db);
}

app.Run();
return 0;

public partial class Program;
