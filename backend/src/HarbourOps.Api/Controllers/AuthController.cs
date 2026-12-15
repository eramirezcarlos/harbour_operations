using System.Security.Claims;
using HarbourOps.Api.Auth;
using HarbourOps.Api.Dtos;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;

namespace HarbourOps.Api.Controllers;

[ApiController]
[Route("api/auth")]
public class AuthController(IAdminAuthenticator admin, ILogger<AuthController> log) : ControllerBase
{
    public const string AdminRole = "Admin";

    [HttpPost("login")]
    [AllowAnonymous]
    [EnableRateLimiting("login")] // slows down password guessing
    public async Task<ActionResult<CurrentUserDto>> Login(LoginRequest req)
    {
        if (!admin.IsConfigured)
        {
            log.LogWarning("Login attempt, but no admin is configured: ADMIN_PASSWORD_HASH is empty in .env");
            return Problem(title: "Login unavailable", detail: "Login isn't set up on this server yet.", statusCode: StatusCodes.Status503ServiceUnavailable);
        }

        if (!admin.Validate(req.Username, req.Password))
        {
            // Log failures (without the password) so brute-force attempts are visible in the logs.
            log.LogWarning("Failed login for {Username} from {Ip}", req.Username, HttpContext.Connection.RemoteIpAddress);
            // Same message for a wrong username or wrong password: don't confirm which accounts exist.
            return Problem(title: "Login failed", detail: "Wrong username or password.", statusCode: StatusCodes.Status401Unauthorized);
        }

        var identity = new ClaimsIdentity(
            [new Claim(ClaimTypes.Name, req.Username), new Claim(ClaimTypes.Role, AdminRole)],
            CookieAuthenticationDefaults.AuthenticationScheme);
        await HttpContext.SignInAsync(CookieAuthenticationDefaults.AuthenticationScheme, new ClaimsPrincipal(identity));
        log.LogInformation("Admin {Username} logged in from {Ip}", req.Username, HttpContext.Connection.RemoteIpAddress);
        return new CurrentUserDto(req.Username);
    }

    [HttpPost("logout")]
    [AllowAnonymous]
    public async Task<IActionResult> Logout()
    {
        await HttpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
        return NoContent();
    }

    /// <summary>Who is logged in. Username is null for visitors.</summary>
    [HttpGet("me")]
    [AllowAnonymous]
    public CurrentUserDto Me() =>
        new(User.Identity?.IsAuthenticated == true ? User.Identity.Name : null);
}
