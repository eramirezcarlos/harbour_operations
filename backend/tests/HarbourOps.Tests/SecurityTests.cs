using System.Net;
using System.Net.Http.Json;
using HarbourOps.Api.Auth;
using HarbourOps.Api.Data;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace HarbourOps.Tests;

/// <summary>Runs the real API in memory (Production settings, in-memory database).</summary>
public class ApiFactory : WebApplicationFactory<Program>
{
    public const string Password = "correct-horse-battery";
    private readonly string _db = Guid.NewGuid().ToString();
    private static readonly string Hash = AdminAuthenticator.HashPassword(Password);

    public int LoginPerMinute { get; init; } = 100;

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Production");
        builder.UseSetting("Admin:Username", "admin");
        builder.UseSetting("Admin:PasswordHash", Hash);
        builder.UseSetting("RateLimits:LoginPerMinute", LoginPerMinute.ToString());
        builder.ConfigureServices(services =>
        {
            services.Remove(services.Single(d => d.ServiceType == typeof(DbContextOptions<HarbourDbContext>)));
            services.AddDbContext<HarbourDbContext>(o => o.UseInMemoryDatabase(_db));
        });
    }

    public HttpClient Client() => CreateClient(new WebApplicationFactoryClientOptions { HandleCookies = true });
}

public class SecurityTests(ApiFactory factory) : IClassFixture<ApiFactory>
{
    private static readonly object NewVessel = new { name = "Tug Z", imoNumber = "9074729", type = "Tug", homePort = "Halifax" };

    [Fact]
    public async Task Visitors_can_read()
    {
        var res = await factory.Client().GetAsync("/api/vessels");
        Assert.Equal(HttpStatusCode.OK, res.StatusCode);
    }

    [Fact]
    public async Task Visitors_cannot_write()
    {
        var res = await factory.Client().PostAsJsonAsync("/api/vessels", NewVessel);
        Assert.Equal(HttpStatusCode.Unauthorized, res.StatusCode);
    }

    [Fact]
    public async Task Wrong_password_is_rejected()
    {
        var res = await factory.Client().PostAsJsonAsync("/api/auth/login", new { username = "admin", password = "guess" });
        Assert.Equal(HttpStatusCode.Unauthorized, res.StatusCode);
    }

    [Fact]
    public async Task Admin_can_log_in_write_and_log_out()
    {
        var client = factory.Client();
        var login = await client.PostAsJsonAsync("/api/auth/login", new { username = "admin", password = ApiFactory.Password });
        Assert.Equal(HttpStatusCode.OK, login.StatusCode);

        var cookie = Assert.Single(login.Headers.GetValues("Set-Cookie"));
        Assert.Contains("httponly", cookie, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("samesite=strict", cookie, StringComparison.OrdinalIgnoreCase);

        var create = await client.PostAsJsonAsync("/api/vessels", new { name = "Tug Y", imoNumber = "9310006", type = "Tug", homePort = "Halifax" });
        Assert.Equal(HttpStatusCode.Created, create.StatusCode);

        await client.PostAsync("/api/auth/logout", null);
        var after = await client.PostAsJsonAsync("/api/vessels", NewVessel);
        Assert.Equal(HttpStatusCode.Unauthorized, after.StatusCode);
    }

    [Fact]
    public async Task Username_is_not_case_sensitive()
    {
        var res = await factory.Client().PostAsJsonAsync("/api/auth/login", new { username = " Admin", password = ApiFactory.Password });
        Assert.Equal(HttpStatusCode.OK, res.StatusCode);
    }

    [Fact]
    public async Task Swagger_is_hidden_in_production()
    {
        var res = await factory.Client().GetAsync("/swagger/v1/swagger.json");
        Assert.NotEqual(HttpStatusCode.OK, res.StatusCode);
    }

    [Fact]
    public async Task Health_check_is_public()
    {
        var res = await factory.Client().GetAsync("/health");
        Assert.Equal(HttpStatusCode.OK, res.StatusCode);
    }
}

public class NoAdminConfiguredTests
{
    private sealed class NoAdmin : ApiFactory
    {
        protected override void ConfigureWebHost(Microsoft.AspNetCore.Hosting.IWebHostBuilder builder)
        {
            base.ConfigureWebHost(builder);
            builder.UseSetting("Admin:PasswordHash", "");
        }
    }

    [Fact]
    public async Task Login_says_it_is_not_set_up_when_the_hash_is_empty()
    {
        using var factory = new NoAdmin();
        var res = await factory.Client().PostAsJsonAsync("/api/auth/login", new { username = "admin", password = ApiFactory.Password });
        Assert.Equal(HttpStatusCode.ServiceUnavailable, res.StatusCode);
    }
}

public class LoginRateLimitTests
{
    [Fact]
    public async Task Repeated_failed_logins_are_throttled()
    {
        using var factory = new ApiFactory { LoginPerMinute = 3 };
        var client = factory.Client();
        var codes = new List<HttpStatusCode>();
        for (var i = 0; i < 5; i++)
            codes.Add((await client.PostAsJsonAsync("/api/auth/login", new { username = "admin", password = "guess" })).StatusCode);

        Assert.Equal([HttpStatusCode.Unauthorized, HttpStatusCode.Unauthorized, HttpStatusCode.Unauthorized,
                      HttpStatusCode.TooManyRequests, HttpStatusCode.TooManyRequests], codes);
    }
}
