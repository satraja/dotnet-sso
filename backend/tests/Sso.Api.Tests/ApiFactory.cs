using System.Net;
using System.Net.Http.Json;
using Microsoft.AspNetCore.Authentication.Google;
using Microsoft.AspNetCore.Authentication.MicrosoftAccount;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.AspNetCore.WebUtilities;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Npgsql;
using Sso.Api.Data;
using Sso.Api.Tests;

[assembly: AssemblyFixture(typeof(ApiFactory))]
[assembly: Xunit.v3.Parallelization(Mode = Xunit.Sdk.ParallelMode.None)]

namespace Sso.Api.Tests;

/// <summary>
/// Runs the real API against a separate test database. Only the servers of Google and Microsoft are faked.
/// Set TEST_DB_CONNECTION to use another server; the database name must end in "_test".
/// </summary>
public class ApiFactory : WebApplicationFactory<Program>, IAsyncLifetime
{
    public const string Frontend = "http://localhost:3000";

    private static readonly string Connection =
        Environment.GetEnvironmentVariable("TEST_DB_CONNECTION")
        ?? "Host=localhost;Port=5432;Database=sso_test;Username=postgres";

    public FakeProvider Provider { get; } = new();
    public TestClock Clock { get; } = new();

    public async ValueTask InitializeAsync()
    {
        // The database is deleted and rebuilt, so refuse anything that is not clearly for tests.
        if (new NpgsqlConnectionStringBuilder(Connection).Database?.EndsWith("_test") != true)
            throw new InvalidOperationException("The test database name must end in \"_test\".");

        await WithDb(async db =>
        {
            await db.Database.EnsureDeletedAsync();
            await db.Database.MigrateAsync();
        });
    }

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        // Not "Development", so that user secrets and backend/.env are never read.
        builder.UseEnvironment("Testing");
        builder.UseSetting("Logging:LogLevel:Default", "Warning");
        builder.UseSetting("ConnectionStrings:Sso", Connection);
        builder.UseSetting("Frontend:BaseUrl", Frontend);
        builder.UseSetting("Authentication:Google:ClientId", "google-id");
        builder.UseSetting("Authentication:Google:ClientSecret", "google-secret");
        builder.UseSetting("Authentication:Microsoft:ClientId", "microsoft-id");
        builder.UseSetting("Authentication:Microsoft:ClientSecret", "microsoft-secret");

        builder.ConfigureTestServices(services =>
        {
            services.AddSingleton<TimeProvider>(Clock);
            services.Configure<GoogleOptions>("google", o => o.BackchannelHttpHandler = Provider);
            services.Configure<MicrosoftAccountOptions>("microsoft", o => o.BackchannelHttpHandler = Provider);
        });
    }

    /// <summary>A browser: keeps cookies, but shows redirects instead of following them.</summary>
    public HttpClient CreateBrowser() => CreateClient(new WebApplicationFactoryClientOptions
    {
        BaseAddress = new Uri("https://localhost"),
        AllowAutoRedirect = false,
    });

    /// <summary>Goes through the whole sign-in and returns the final response.</summary>
    public async Task<HttpResponseMessage> SignIn(
        HttpClient browser, string provider, ProviderProfile profile, string returnUrl = "/dashboard")
    {
        Provider.Profile = profile;
        var state = await StartSignIn(browser, provider, returnUrl);
        return await browser.GetAsync($"/signin-{provider}?code=abc&state={Uri.EscapeDataString(state)}");
    }

    public static async Task<string> StartSignIn(HttpClient browser, string provider, string returnUrl = "/dashboard")
    {
        var response = await browser.GetAsync($"/auth/login/{provider}?returnUrl={Uri.EscapeDataString(returnUrl)}");
        Assert.Equal(HttpStatusCode.Redirect, response.StatusCode);
        return QueryHelpers.ParseQuery(response.Headers.Location!.Query)["state"].ToString();
    }

    public async Task WithDb(Func<SsoDbContext, Task> action)
    {
        await using var scope = Services.CreateAsyncScope();
        await action(scope.ServiceProvider.GetRequiredService<SsoDbContext>());
    }
}

public record ProviderProfile(string Id, string Email, string Name)
{
    public static ProviderProfile New(string email = "person@example.com") =>
        new(Guid.NewGuid().ToString("N"), email, "Example Person");
}

/// <summary>Answers the API's token and profile requests in place of Google and Microsoft.</summary>
public class FakeProvider : HttpMessageHandler
{
    public ProviderProfile Profile { get; set; } = ProviderProfile.New();

    protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken ct)
    {
        object body = request.Method == HttpMethod.Post
            ? new { access_token = "token", token_type = "Bearer", expires_in = 3600 }
            : request.RequestUri!.Host == "graph.microsoft.com"
                ? new { id = Profile.Id, displayName = Profile.Name, mail = Profile.Email }
                : new { id = Profile.Id, sub = Profile.Id, name = Profile.Name, email = Profile.Email };
        return Task.FromResult(new HttpResponseMessage { Content = JsonContent.Create(body) });
    }
}

public class TestClock : TimeProvider
{
    public TimeSpan Offset { get; set; }
    public override DateTimeOffset GetUtcNow() => base.GetUtcNow() + Offset;
}
