using System.Net;
using System.Net.Http.Json;
using Microsoft.AspNetCore.WebUtilities;
using Microsoft.EntityFrameworkCore;
using Sso.Api.Auth;
using Sso.Api.Data.Entities;

namespace Sso.Api.Tests;

public class SignInTests(ApiFactory api) : IDisposable
{
    private const string FailedUrl = ApiFactory.Frontend + "/login?error=signin_failed";
    private readonly HttpClient _browser = api.CreateBrowser();

    public void Dispose()
    {
        api.Clock.Offset = TimeSpan.Zero;
        _browser.Dispose();
    }

    private static Task<CurrentUser?> Me(HttpClient browser) => browser.GetFromJsonAsync<CurrentUser>("/auth/me");

    [Theory]
    [InlineData("google", "accounts.google.com", "google-id")]
    [InlineData("microsoft", "login.microsoftonline.com", "microsoft-id")]
    public async Task Login_redirects_to_the_provider(string provider, string host, string clientId)
    {
        var response = await _browser.GetAsync($"/auth/login/{provider}");

        var location = response.Headers.Location!;
        var query = QueryHelpers.ParseQuery(location.Query);
        Assert.Equal(host, location.Host);
        Assert.Equal(clientId, query["client_id"]);
        Assert.Equal($"https://localhost/signin-{provider}", query["redirect_uri"]);
        Assert.Equal("S256", query["code_challenge_method"]);
        if (provider == "microsoft")
            Assert.StartsWith("/common/", location.AbsolutePath);
    }

    [Theory]
    [InlineData("google")]
    [InlineData("microsoft")]
    public async Task First_sign_in_creates_a_user_and_starts_a_session(string provider)
    {
        var profile = ProviderProfile.New();

        var response = await api.SignIn(_browser, provider, profile, "/dashboard?tab=1");

        Assert.Equal(ApiFactory.Frontend + "/dashboard?tab=1", response.Headers.Location!.ToString());
        var me = await Me(_browser);
        Assert.Equal((profile.Email, profile.Name, provider), (me!.Email, me.Name, me.Provider));
        await api.WithDb(async db =>
        {
            var login = await db.UserLogins.Include(l => l.User).SingleAsync(l => l.ProviderKey == profile.Id);
            Assert.Equal((provider, me.Id), (login.Provider, login.UserId));
            Assert.NotNull(login.LastLoginAt);
            Assert.NotNull(login.User.LastLoginAt);
            Assert.False(await db.TenantMembers.AnyAsync(m => m.UserId == me.Id));
        });
    }

    [Fact]
    public async Task Later_sign_in_reuses_the_user_and_updates_the_profile()
    {
        var profile = ProviderProfile.New();
        await api.SignIn(_browser, "google", profile);
        var first = await Me(_browser);

        using var otherBrowser = api.CreateBrowser();
        await api.SignIn(otherBrowser, "google", profile with { Name = "New Name" });
        var second = await Me(otherBrowser);

        Assert.Equal(first!.Id, second!.Id);
        Assert.Equal("New Name", second.Name);
    }

    [Fact]
    public async Task Same_email_from_another_provider_is_a_separate_user()
    {
        await api.SignIn(_browser, "google", ProviderProfile.New("same@example.com"));
        using var otherBrowser = api.CreateBrowser();
        await api.SignIn(otherBrowser, "microsoft", ProviderProfile.New("same@example.com"));

        Assert.NotEqual((await Me(_browser))!.Id, (await Me(otherBrowser))!.Id);
    }

    [Fact]
    public async Task Simultaneous_first_sign_ins_create_one_user()
    {
        var profile = ProviderProfile.New();
        api.Provider.Profile = profile;
        var browsers = Enumerable.Range(0, 5).Select(_ => api.CreateBrowser()).ToList();

        var responses = await Task.WhenAll(browsers.Select(b => api.SignIn(b, "google", profile)));

        Assert.All(responses, r => Assert.Equal(ApiFactory.Frontend + "/dashboard", r.Headers.Location!.ToString()));
        var ids = await Task.WhenAll(browsers.Select(async b => (await Me(b))!.Id));
        Assert.Single(ids.Distinct());
    }

    [Fact]
    public async Task Session_cookie_is_protected_and_ends_with_the_browser()
    {
        var response = await api.SignIn(_browser, "google", ProviderProfile.New());

        var cookie = Assert.Single(response.Headers.GetValues("Set-Cookie"),
            c => c.StartsWith(AuthSetup.SessionCookie + "=")).ToLowerInvariant();
        Assert.Contains("httponly", cookie);
        Assert.Contains("secure", cookie);
        Assert.Contains("samesite=lax", cookie);
        Assert.DoesNotContain("expires", cookie);
        Assert.DoesNotContain("max-age", cookie);
    }

    [Fact]
    public async Task Session_ends_after_8_hours_without_activity()
    {
        await api.SignIn(_browser, "google", ProviderProfile.New());

        api.Clock.Offset = TimeSpan.FromHours(7);
        Assert.Equal(HttpStatusCode.OK, (await _browser.GetAsync("/auth/me")).StatusCode);
        api.Clock.Offset = TimeSpan.FromHours(14); // 7 hours after the last request, which renewed the session
        Assert.Equal(HttpStatusCode.OK, (await _browser.GetAsync("/auth/me")).StatusCode);
        api.Clock.Offset = TimeSpan.FromHours(23);
        Assert.Equal(HttpStatusCode.Unauthorized, (await _browser.GetAsync("/auth/me")).StatusCode);
    }

    [Fact]
    public async Task Me_returns_401_when_signed_out()
    {
        Assert.Equal(HttpStatusCode.Unauthorized, (await _browser.GetAsync("/auth/me")).StatusCode);
    }

    [Fact]
    public async Task Logout_ends_the_session()
    {
        await api.SignIn(_browser, "google", ProviderProfile.New());

        Assert.Equal(HttpStatusCode.NoContent, (await _browser.PostAsync("/auth/logout", null)).StatusCode);

        Assert.Equal(HttpStatusCode.Unauthorized, (await _browser.GetAsync("/auth/me")).StatusCode);
    }

    [Fact]
    public async Task Disabling_a_user_ends_the_session_and_refuses_sign_in()
    {
        var profile = ProviderProfile.New();
        await api.SignIn(_browser, "google", profile);
        var id = (await Me(_browser))!.Id;
        await api.WithDb(db => db.Users.Where(u => u.Id == id)
            .ExecuteUpdateAsync(u => u.SetProperty(x => x.Status, UserStatus.Disabled)));

        Assert.Equal(HttpStatusCode.Unauthorized, (await _browser.GetAsync("/auth/me")).StatusCode);

        var response = await api.SignIn(_browser, "google", profile);
        Assert.Equal(FailedUrl, response.Headers.Location!.ToString());
        Assert.Equal(HttpStatusCode.Unauthorized, (await _browser.GetAsync("/auth/me")).StatusCode);
    }

    [Fact]
    public async Task Signing_in_after_deletion_creates_a_new_user_without_tenants()
    {
        var profile = ProviderProfile.New();
        await api.SignIn(_browser, "google", profile);
        var oldId = (await Me(_browser))!.Id;
        await api.WithDb(async db =>
        {
            var tenant = new Tenant { Slug = Guid.NewGuid().ToString("N"), Name = "T" };
            db.TenantMembers.Add(new TenantMember { Tenant = tenant, UserId = oldId });
            await db.SaveChangesAsync();
        });

        // The steps from "Deleting a user" in design/database/README.md.
        await api.WithDb(async db =>
        {
            await using var transaction = await db.Database.BeginTransactionAsync();
            await db.Users.Where(u => u.Id == oldId).ExecuteUpdateAsync(u => u
                .SetProperty(x => x.Email, (string?)null)
                .SetProperty(x => x.DisplayName, (string?)null)
                .SetProperty(x => x.Status, UserStatus.Deleted)
                .SetProperty(x => x.DeletedAt, DateTimeOffset.UtcNow));
            await db.UserLogins.Where(l => l.UserId == oldId).ExecuteDeleteAsync();
            await db.TenantMembers.Where(m => m.UserId == oldId).ExecuteDeleteAsync();
            await transaction.CommitAsync();
        });
        Assert.Equal(HttpStatusCode.Unauthorized, (await _browser.GetAsync("/auth/me")).StatusCode);

        await api.SignIn(_browser, "google", profile);

        var newId = (await Me(_browser))!.Id;
        Assert.NotEqual(oldId, newId);
        await api.WithDb(async db =>
        {
            Assert.False(await db.TenantMembers.AnyAsync(m => m.UserId == newId));
            var old = await db.Users.SingleAsync(u => u.Id == oldId);
            Assert.Equal((null, null, UserStatus.Deleted), (old.Email, old.DisplayName, old.Status));
        });
    }

    [Fact]
    public async Task Cancelled_sign_in_returns_to_the_login_page()
    {
        var state = await ApiFactory.StartSignIn(_browser, "google");

        var response = await _browser.GetAsync($"/signin-google?error=access_denied&state={Uri.EscapeDataString(state)}");

        Assert.Equal(FailedUrl, response.Headers.Location!.ToString());
    }

    [Fact]
    public async Task Callback_from_another_browser_is_refused()
    {
        var state = await ApiFactory.StartSignIn(_browser, "google");
        using var otherBrowser = api.CreateBrowser();

        var response = await otherBrowser.GetAsync($"/signin-google?code=abc&state={Uri.EscapeDataString(state)}");

        Assert.Equal(FailedUrl, response.Headers.Location!.ToString());
    }

    [Theory]
    [InlineData("https://evil.example")]
    [InlineData("//evil.example")]
    [InlineData("/\\evil.example")]
    [InlineData("@evil.example")]
    [InlineData(".evil.example")]
    [InlineData("")]
    public async Task Unsafe_return_url_is_replaced(string returnUrl)
    {
        var response = await api.SignIn(_browser, "google", ProviderProfile.New(), returnUrl);

        Assert.Equal(ApiFactory.Frontend + "/dashboard", response.Headers.Location!.ToString());
    }

    [Fact]
    public async Task Providers_lists_configured_providers_and_unknown_ones_return_404()
    {
        Assert.Equal(["google", "microsoft"], await _browser.GetFromJsonAsync<string[]>("/auth/providers") ?? []);
        Assert.Equal(HttpStatusCode.NotFound, (await _browser.GetAsync("/auth/login/github")).StatusCode);
    }

    [Fact]
    public async Task Provider_without_credentials_is_left_out()
    {
        await using var limited = api.WithWebHostBuilder(b => b.UseSetting("Authentication:Microsoft:ClientSecret", ""));
        using var client = limited.CreateClient();

        Assert.Equal(["google"], await client.GetFromJsonAsync<string[]>("/auth/providers") ?? []);
        Assert.Equal(HttpStatusCode.NotFound, (await client.GetAsync("/auth/login/microsoft")).StatusCode);
    }

    [Theory]
    [InlineData(ApiFactory.Frontend, true)]
    [InlineData("http://evil.example", false)]
    public async Task Only_the_frontend_may_call_from_a_browser(string origin, bool allowed)
    {
        var request = new HttpRequestMessage(HttpMethod.Get, "/auth/providers") { Headers = { { "Origin", origin } } };

        var response = await _browser.SendAsync(request);

        Assert.Equal(allowed, response.Headers.Contains("Access-Control-Allow-Origin"));
    }
}
