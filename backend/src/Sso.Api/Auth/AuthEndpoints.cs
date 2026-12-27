using System.Security.Claims;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;

namespace Sso.Api.Auth;

/// <summary>The signed-in user, as returned by <c>GET /auth/me</c>.</summary>
public record CurrentUser(Guid Id, string? Email, string? Name, string Provider);

/// <summary>The contract is described in design/application/README.md.</summary>
public static class AuthEndpoints
{
    private const string DefaultReturnUrl = "/dashboard";

    public static void MapAuthEndpoints(this IEndpointRouteBuilder app)
    {
        var auth = app.MapGroup("/auth");

        auth.MapGet("/providers", (ConfiguredProviders providers) => providers.Names);

        auth.MapGet("/login/{provider}", IResult (
            string provider, string? returnUrl, ConfiguredProviders providers, FrontendUrl frontend) =>
        {
            if (!providers.Names.Contains(provider))
                return Results.NotFound();

            var path = IsLocalPath(returnUrl) ? returnUrl : DefaultReturnUrl;
            return Results.Challenge(
                new AuthenticationProperties { RedirectUri = frontend.Value + path }, [provider]);
        });

        auth.MapGet("/me", (ClaimsPrincipal user) => new CurrentUser(
            Guid.Parse(user.FindFirstValue(ClaimTypes.NameIdentifier)!),
            user.FindFirstValue(ClaimTypes.Email),
            user.FindFirstValue(ClaimTypes.Name),
            user.FindFirstValue(AuthSetup.ProviderClaim)!)).RequireAuthorization();

        auth.MapPost("/logout", async (HttpContext http) =>
        {
            await http.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
            return Results.NoContent();
        });
    }

    /// <summary>Accepts paths such as "/dashboard", but not "//other.site" or "/\other.site".</summary>
    private static bool IsLocalPath(string? url) =>
        url is ['/', ..] && url is not ['/', '/' or '\\', ..] && !url.Any(char.IsControl);
}
