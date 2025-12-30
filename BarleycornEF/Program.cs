using System.Security.Claims;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Barleycorn;
using Barleycorn.Data;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Barleycorn.Spotify;
using Microsoft.EntityFrameworkCore;

var builder = WebApplication.CreateBuilder(args);

builder.Services
    .AddDbContextFactory<DbBarleycorn>(optionsBuilder
        => optionsBuilder
            .UseNpgsql(builder.Configuration["ConnectionStrings:Postgres"]
                       ?? throw new InvalidOperationException("A connection string for PostgreSQL is required."))
            .EnableSensitiveDataLogging());

builder.Services 
    .AddSingleton<ISpotify, Spotify>()
    .AddSingleton<ISpotifyImporter, SpotifyImporter>()
    .AddHttpClient()
    .AddRazorPages(options =>
    {
        options.Conventions.AllowAnonymousToPage("/Login");
        options.Conventions.AllowAnonymousToPage("/Error");
        options.Conventions.AllowAnonymousToPage("/Index");
    });

builder.Services
    .AddAuthentication(options => options.DefaultScheme = CookieAuthenticationDefaults.AuthenticationScheme)
    .AddCookie(builder.ConfigureCookies)
    .AddCookie("SpotifyCookie")
    .AddGoogle("Google", options => { builder.ConfigureGoogleAuth(options); })
    .AddGitHub("GitHub", options => { builder.ConfigureGitHubAuth(options); })
    .AddMicrosoftAccount("Microsoft", options => { builder.ConfigureMicrosoftAuth(options); })
    .AddOAuth("Spotify", options => { builder.ConfigureSpotifyAuth(options); });

builder.Services.AddAuthorization(options 
    => options.FallbackPolicy = new AuthorizationPolicyBuilder().RequireAuthenticatedUser().Build());

var app = builder.Build();

if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Error");
    app.UseHsts();
}

app.UseHttpsRedirection();
app.UseStaticFiles();
app.UseRouting();
app.UseAuthentication();
app.UseAuthorization();
app.MapStaticAssets().AllowAnonymous();
app.MapRazorPages().WithStaticAssets();

app.MapGet("/account/login", (string? returnUrl)
    => Results.Redirect(returnUrl ?? "/")).AllowAnonymous();

app.MapGet("/Login", () => Results.Redirect("/")).AllowAnonymous();

app.MapPost("/Login", (HttpContext http, [FromForm] string provider, [FromForm] string? returnUrl)
        =>
    {
        var scheme = provider switch
        {
            "Google" => "Google",
            "GitHub" => "GitHub",
            "Microsoft" => "Microsoft",
            _ => null
        };

        if (scheme is null)
        {
            return Results.BadRequest();
        }

        var redirect = !string.IsNullOrWhiteSpace(returnUrl) && Uri.IsWellFormedUriString(returnUrl, UriKind.Relative)
            ? returnUrl!
            : "/";

        var props = new AuthenticationProperties { RedirectUri = redirect };
        return Results.Challenge(props, new[] { scheme });
    })
    .DisableAntiforgery()
    .AllowAnonymous();

app.MapGet("/Logout", async (HttpContext http)
    =>
{
    await http.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
    return Results.Redirect("/");
});

app.Run();
