using Microsoft.EntityFrameworkCore;
using Sso.Api.Auth;
using Sso.Api.Data;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddDbContext<SsoDbContext>(options => options.UseNpgsql(
    builder.GetSsoConnectionString(),
    npgsql => npgsql.MigrationsHistoryTable(SsoDbContext.MigrationsHistoryTable, SsoDbContext.Schema)));
builder.AddSsoAuthentication();
builder.Services.AddOpenApi();

var app = builder.Build();

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();

    // Elsewhere, apply Data/Scripts/001_identity.sql after review.
    using var scope = app.Services.CreateScope();
    scope.ServiceProvider.GetRequiredService<SsoDbContext>().Database.Migrate();
}

app.UseCors();
app.UseAuthentication();
app.UseAuthorization();
app.MapAuthEndpoints();

app.Run();
