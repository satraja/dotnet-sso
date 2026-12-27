using System.Security.Claims;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authentication.OAuth;
using Sso.Api.Data.Entities;

namespace Sso.Api.Auth;

/// <summary>Names of the providers that have credentials, in display order.</summary>
public record ConfiguredProviders(IReadOnlyList<string> Names);

/// <summary>Address of the UI, without a trailing slash.</summary>
public record FrontendUrl(string Value);

public static class AuthSetup
{
    public const string SessionCookie = "sso_session";
    public const string ProviderClaim = "provider";
    public const string Google = "google";
    public const string Microsoft = "microsoft";

    public static void AddSsoAuthentication(this WebApplicationBuilder builder)
    {
        var config = builder.Configuration;
        var frontend = new FrontendUrl((config["Frontend:BaseUrl"]
            ?? throw new InvalidOperationException("Frontend:BaseUrl is not configured.")).TrimEnd('/'));

        // Plain HTTP is allowed only for local development.
        var securePolicy = builder.Environment.IsDevelopment()
            ? CookieSecurePolicy.SameAsRequest
            : CookieSecurePolicy.Always;

        var auth = builder.Services
            .AddAuthentication(CookieAuthenticationDefaults.AuthenticationScheme)
            .AddCookie(options =>
            {
                options.Cookie.Name = SessionCookie;
                options.Cookie.HttpOnly = true;
                options.Cookie.SameSite = SameSiteMode.Lax;
                options.Cookie.SecurePolicy = securePolicy;
                options.Cookie.Domain = config["Session:CookieDomain"];
                // The browser drops the cookie when it closes. This limit covers browsers that restore it.
                options.ExpireTimeSpan = TimeSpan.FromHours(config.GetValue("Session:IdleHours", 8.0));
                options.SlidingExpiration = true;
                options.Events.OnRedirectToLogin = context => Status(context.Response, StatusCodes.Status401Unauthorized);
                options.Events.OnRedirectToAccessDenied = context => Status(context.Response, StatusCodes.Status403Forbidden);
                options.Events.OnValidatePrincipal = EndSessionOfInactiveUser;
            });

        // A provider without credentials is left out, because its handler would fail every request.
        var providers = new List<string>();
        if (GetCredentials(config, "Google") is { } google)
        {
            auth.AddGoogle(Google, options => Configure(options, google));
            providers.Add(Google);
        }
        if (GetCredentials(config, "Microsoft") is { } microsoft)
        {
            // The handler's default endpoints accept both work and personal accounts.
            auth.AddMicrosoftAccount(Microsoft, options => Configure(options, microsoft));
            providers.Add(Microsoft);
        }

        builder.Services.AddSingleton(new ConfiguredProviders(providers));
        builder.Services.AddSingleton(frontend);
        builder.Services.AddScoped<UserService>();
        builder.Services.AddAuthorization();
        builder.Services.AddCors(cors => cors.AddDefaultPolicy(policy => policy
            .WithOrigins(frontend.Value)
            .WithMethods("GET", "POST")
            .AllowCredentials()));

        void Configure(OAuthOptions options, (string Id, string Secret) credentials)
        {
            options.ClientId = credentials.Id;
            options.ClientSecret = credentials.Secret;
            options.UsePkce = true;
            options.CorrelationCookie.SameSite = SameSiteMode.Lax;
            options.CorrelationCookie.SecurePolicy = securePolicy;
            options.Events.OnTicketReceived = context => StartSession(context, frontend);
            options.Events.OnRemoteFailure = context =>
            {
                GetLogger(context.HttpContext).LogWarning(
                    "Sign-in with {Provider} failed: {Reason}", context.Scheme.Name, context.Failure?.Message);
                context.Response.Redirect(SignInFailedUrl(frontend));
                context.HandleResponse();
                return Task.CompletedTask;
            };
        }
    }

    /// <summary>Saves the user, then replaces the provider's claims with our own.</summary>
    private static async Task StartSession(TicketReceivedContext context, FrontendUrl frontend)
    {
        var provider = context.Scheme.Name;
        var external = context.Principal!;
        var providerKey = external.FindFirstValue(ClaimTypes.NameIdentifier);

        var user = string.IsNullOrEmpty(providerKey)
            ? null
            : await context.HttpContext.RequestServices.GetRequiredService<UserService>().SignInAsync(
                provider,
                providerKey,
                external.FindFirstValue(ClaimTypes.Email),
                external.FindFirstValue(ClaimTypes.Name),
                context.HttpContext.RequestAborted);

        if (user is null)
        {
            GetLogger(context.HttpContext).LogWarning(
                "Sign-in with {Provider} refused: no provider id, or the user is not active", provider);
            context.Response.Redirect(SignInFailedUrl(frontend));
            context.HandleResponse();
            return;
        }

        context.Principal = CreatePrincipal(user, provider);
    }

    private static ClaimsPrincipal CreatePrincipal(User user, string provider)
    {
        var claims = new List<Claim>
        {
            new(ClaimTypes.NameIdentifier, user.Id.ToString()),
            new(ProviderClaim, provider),
        };
        if (user.Email is not null)
            claims.Add(new Claim(ClaimTypes.Email, user.Email));
        if (user.DisplayName is not null)
            claims.Add(new Claim(ClaimTypes.Name, user.DisplayName));

        return new ClaimsPrincipal(new ClaimsIdentity(claims, CookieAuthenticationDefaults.AuthenticationScheme));
    }

    private static async Task EndSessionOfInactiveUser(CookieValidatePrincipalContext context)
    {
        var users = context.HttpContext.RequestServices.GetRequiredService<UserService>();
        if (Guid.TryParse(context.Principal?.FindFirstValue(ClaimTypes.NameIdentifier), out var id)
            && await users.IsActiveAsync(id, context.HttpContext.RequestAborted))
            return;

        context.RejectPrincipal();
        await context.HttpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
    }

    private static (string Id, string Secret)? GetCredentials(IConfiguration config, string provider)
    {
        var id = config[$"Authentication:{provider}:ClientId"];
        var secret = config[$"Authentication:{provider}:ClientSecret"];
        return string.IsNullOrWhiteSpace(id) || string.IsNullOrWhiteSpace(secret) ? null : (id, secret);
    }

    private static string SignInFailedUrl(FrontendUrl frontend) => $"{frontend.Value}/login?error=signin_failed";

    private static ILogger GetLogger(HttpContext http) =>
        http.RequestServices.GetRequiredService<ILoggerFactory>().CreateLogger("Sso.Api.Auth");

    private static Task Status(HttpResponse response, int status)
    {
        response.StatusCode = status;
        return Task.CompletedTask;
    }
}
