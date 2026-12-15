using System.Net;
using System.Net.Http.Json;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.Extensions.DependencyInjection;

namespace HarbourOps.Tests;

/// <summary>
/// Requests arrive through nginx and Caddy. The API must rate-limit by the real visitor IP,
/// and a visitor must not be able to pick their own IP by sending an X-Forwarded-For header.
/// </summary>
public class ForwardedHeadersTests
{
    // Pretend every request reaches the API from the Caddy container, as in Docker.
    private sealed class FromCaddyContainer : IStartupFilter
    {
        public Action<IApplicationBuilder> Configure(Action<IApplicationBuilder> next) => app =>
        {
            app.Use((ctx, nxt) => { ctx.Connection.RemoteIpAddress = IPAddress.Parse("172.18.0.3"); return nxt(); });
            next(app);
        };
    }

    private sealed class BehindProxies : ApiFactory
    {
        protected override void ConfigureWebHost(IWebHostBuilder builder)
        {
            base.ConfigureWebHost(builder);
            builder.ConfigureServices(s => s.AddTransient<IStartupFilter, FromCaddyContainer>());
        }
    }

    // X-Forwarded-For as Caddy passes it on: [whatever the visitor sent,] visitor, nginx (Docker gateway).
    private static async Task<HttpStatusCode> FailedLogin(HttpClient client, string forwardedFor)
    {
        var req = new HttpRequestMessage(HttpMethod.Post, "/api/auth/login")
        {
            Content = JsonContent.Create(new { username = "admin", password = "guess" })
        };
        req.Headers.Add("X-Forwarded-For", forwardedFor);
        return (await client.SendAsync(req)).StatusCode;
    }

    [Fact]
    public async Task Rate_limit_uses_the_real_visitor_ip_and_ignores_spoofed_values()
    {
        using var factory = new BehindProxies { LoginPerMinute = 1 };
        var client = factory.Client();

        Assert.Equal(HttpStatusCode.Unauthorized, await FailedLogin(client, "203.0.113.5, 172.18.0.1"));
        // A different visitor has their own allowance.
        Assert.Equal(HttpStatusCode.Unauthorized, await FailedLogin(client, "198.51.100.7, 172.18.0.1"));
        // The first visitor pretending to be someone else is still recognised and throttled.
        Assert.Equal(HttpStatusCode.TooManyRequests, await FailedLogin(client, "6.6.6.6, 203.0.113.5, 172.18.0.1"));
    }
}
